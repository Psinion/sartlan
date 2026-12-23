using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Llm.Access;

// llama-server and LM Studio both answer on the OpenAI HTTP API ("/v1/models",
// "/v1/chat/completions"); the chat template of the model is applied by the server.
public class OpenAiCompatibleClient : ModelServerClient, ILLMClient
{
    // Only used when the server neither was given a model nor reports one of its own.
    private const string PlaceholderModelId = "default";

    public OpenAiCompatibleClient(HttpClient httpClient, LlmClientOptions options)
        : base(httpClient, options)
    {
    }

    public bool Supports(LlmProviderType type)
        => type is LlmProviderType.LlamaCpp or LlmProviderType.LmStudio;

    public async Task<OperationResult<LlmCompletion>> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        var root = ServerRoot.ToRoot(request.ApiUrl, string.Empty);

        if (string.IsNullOrWhiteSpace(root))
        {
            return OperationError.Failure("empty_url", "У провайдера не указан адрес сервера");
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = await ResolveModelIdAsync(request, root, cancellationToken),
            ["messages"] = request.Messages
                .Select(message => new Dictionary<string, string>
                {
                    ["role"] = message.Role,
                    ["content"] = message.Content
                })
                .ToList(),
            ["stream"] = false
        };

        var parameters = request.Parameters;

        // A parameter the Provider leaves empty is not sent at all, so the server keeps its
        // own default instead of a value Sartlan invented.
        AddIfSet(payload, "temperature", parameters.Temperature);

        if (request.Provider == LlmProviderType.LlamaCpp)
        {
            // llama-server reads these sampler fields on its OpenAI endpoint.
            AddIfSet(payload, "top_k", parameters.TopK);
            AddIfSet(payload, "top_p", parameters.TopP);
            AddIfSet(payload, "min_p", parameters.MinP);
            AddIfSet(payload, "repeat_penalty", parameters.RepeatPenalty);
            AddIfSet(payload, "max_tokens", parameters.MaxTokens);

            // The chat template of a reasoning model reads enable_thinking from the template
            // arguments, not from the request body. Off is sent explicitly: a template with no
            // thinking of its own has to stay off however the server was started.
            payload["chat_template_kwargs"] = new Dictionary<string, object>
            {
                ["enable_thinking"] = parameters.Thinking ?? false
            };
        }
        else
        {
            // LM Studio reads Top P and its own enable_thinking extension; max_tokens stays
            // away because LM Studio truncates translations when it is set.
            AddIfSet(payload, "top_p", parameters.TopP);
            payload["enable_thinking"] = parameters.Thinking ?? false;
        }

        var answer = await SendAsync(HttpMethod.Post, $"{root}/v1/chat/completions", payload, cancellationToken);

        if (!answer.IsSuccess)
        {
            return new OperationResult<LlmCompletion>(answer.Error);
        }

        return ReadCompletion(answer.Value);
    }

    public async Task<OperationResult<IReadOnlyList<string>>> ListModelsAsync(
        LlmModelsRequest request,
        CancellationToken cancellationToken = default)
    {
        var root = ServerRoot.ToRoot(request.ApiUrl, string.Empty);

        if (string.IsNullOrWhiteSpace(root))
        {
            return OperationError.Failure("empty_url", "У провайдера не указан адрес сервера");
        }

        // A live server answers the model list at once, so this request gets its own short
        // budget instead of the whole completion one.
        var answer = await SendAsync(
            HttpMethod.Get,
            $"{root}/v1/models",
            null,
            cancellationToken,
            Options.ModelsTimeout);

        if (!answer.IsSuccess)
        {
            return new OperationResult<IReadOnlyList<string>>(answer.Error);
        }

        IReadOnlyList<string> modelIds = ReadModelIds(answer.Value);

        return new OperationResult<IReadOnlyList<string>>(modelIds);
    }

    private static void AddIfSet(Dictionary<string, object?> payload, string name, object? value)
    {
        if (value != null)
        {
            payload[name] = value;
        }
    }

    private OperationResult<LlmCompletion> ReadCompletion(JsonElement answer)
    {
        if (answer.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
        {
            return OperationError.Failure("model_server_error", error.GetString() ?? "Модельный сервер отказал");
        }

        if (!answer.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
        {
            return OperationError.Failure(CompletionFailure.Empty, "Модельный сервер не вернул вариантов ответа");
        }

        var choice = choices[0];

        var message = choice.TryGetProperty("message", out var messageElement)
            ? messageElement
            : default;

        var text = message.ValueKind == JsonValueKind.Object
                   && message.TryGetProperty("content", out var content)
            ? content.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return OperationError.Failure(CompletionFailure.Empty, "Модельный сервер вернул пустой перевод");
        }

        // "length" means the answer was cut off at the token ceiling, so the translation is only
        // half a sentence; the caller decides what to do with a half sentence.
        var finishReason = choice.TryGetProperty("finish_reason", out var finish)
                          && finish.ValueKind == JsonValueKind.String
            ? finish.GetString()
            : null;

        var model = answer.TryGetProperty("model", out var modelElement) ? modelElement.GetString() : null;

        return new LlmCompletion(text, model, finishReason, ReadThoughts(message));
    }

    // A thinking model asked to keep its chain of thought apart answers in a separate field; it is
    // worth showing to the reader but never belongs to the Translation.
    private static string? ReadThoughts(JsonElement message)
    {
        if (message.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var name in new[] { "reasoning_content", "reasoning" })
        {
            if (message.TryGetProperty(name, out var thoughts) && thoughts.ValueKind == JsonValueKind.String)
            {
                var value = thoughts.GetString();

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<string> ReadModelIds(JsonElement answer)
    {
        var modelIds = new List<string>();

        if (!answer.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            return modelIds;
        }

        foreach (var entry in data.EnumerateArray())
        {
            if (entry.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
            {
                var value = id.GetString();

                if (!string.IsNullOrWhiteSpace(value))
                {
                    modelIds.Add(value);
                }
            }
        }

        return modelIds;
    }

    // An empty model setting means "whichever model the server has loaded", so the id is
    // taken from the server itself.
    private async Task<string> ResolveModelIdAsync(
        LlmCompletionRequest request,
        string root,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Model))
        {
            return request.Model;
        }

        var models = await ListModelsAsync(new LlmModelsRequest(request.Provider, root), cancellationToken);

        return models.IsSuccess && models.Value is { Count: > 0 }
            ? models.Value[0]
            : PlaceholderModelId;
    }
}

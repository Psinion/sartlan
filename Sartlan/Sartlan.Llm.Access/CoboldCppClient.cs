using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Llm.Access;

// CoboldCpp answers on its native "/api/v1/generate" endpoint, so the prompt template has
// to be built here instead of leaving it to the server. The turn markers below were copied
// from the frontend implementation and fit the Gemma family of models.
public class CoboldCppClient : ModelServerClient, ILLMClient
{
    private const string SystemStart = "<|turn>system\n";
    private const string SystemEnd = "<turn|>";
    private const string UserStart = "<|turn>user\n";
    private const string UserEnd = "<turn|>";

    public CoboldCppClient(HttpClient httpClient, LlmClientOptions options)
        : base(httpClient, options)
    {
    }

    public bool Supports(LlmProviderType type)
        => type == LlmProviderType.CoboldCpp;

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
            ["prompt"] = FormatMessages(request.Messages),
            ["max_context_length"] = request.MaxContextLength ?? 2048,
            ["max_length"] = request.MaxTokens ?? 500,
            ["temperature"] = request.Temperature,

            // Repetition control, critical for translations.
            ["rep_pen"] = 1.1,
            ["rep_pen_range"] = 256,
            ["rep_pen_slope"] = 1,

            // Sampling.
            ["top_k"] = 100,
            ["top_p"] = 0.95,
            ["typical"] = 1,
            ["tfs"] = 1,
            ["top_a"] = 0,

            ["quiet"] = false,
            ["stop_sequence"] = new[] { "\nUser:", "\n\nUser:" },
            ["trim_stop"] = true,
            ["prevent_eos"] = false
        };

        var answer = await SendAsync(HttpMethod.Post, $"{root}/api/v1/generate", payload, cancellationToken);

        if (!answer.IsSuccess)
        {
            return new OperationResult<LlmCompletion>(answer.Error);
        }

        return ReadGeneration(answer.Value);
    }

    public Task<OperationResult<IReadOnlyList<string>>> ListModelsAsync(
        LlmModelsRequest request,
        CancellationToken cancellationToken = default)
    {
        // CoboldCpp serves the model it was started with and does not report a list.
        return Task.FromResult<OperationResult<IReadOnlyList<string>>>(
            OperationError.Failure("no_model_list", "CoboldCpp не отдаёт список моделей"));
    }

    private static OperationResult<LlmCompletion> ReadGeneration(JsonElement answer)
    {
        if (!answer.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
        {
            return OperationError.Failure("empty_completion", "Модельный сервер не вернул вариантов ответа");
        }

        var text = results[0].TryGetProperty("text", out var value) ? value.GetString() : null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return OperationError.Failure("empty_completion", "Модельный сервер вернул пустой перевод");
        }

        return new LlmCompletion(text, null);
    }

    private static string FormatMessages(IReadOnlyList<LlmMessage> messages)
    {
        var prompt = new System.Text.StringBuilder();

        foreach (var message in messages)
        {
            switch (message.Role)
            {
                case "system":
                    prompt.Append(SystemStart).Append(message.Content).Append(SystemEnd);
                    break;
                case "user":
                    prompt.Append(UserStart).Append(message.Content).Append(UserEnd);
                    break;
                case "assistant":
                    prompt.Append("Assistant: ").Append(message.Content).Append("\n\n");
                    break;
            }
        }

        return prompt.ToString();
    }
}

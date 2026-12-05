using System.Text;
using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Llm.Access;

// Sends JSON requests to a locally running model server and turns transport problems into
// operation errors, so handlers never see exceptions.
public abstract class ModelServerClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    protected readonly HttpClient HttpClient;
    protected readonly LlmClientOptions Options;

    protected ModelServerClient(HttpClient httpClient, LlmClientOptions options)
    {
        HttpClient = httpClient;
        Options = options;
    }

    protected async Task<OperationResult<JsonElement>> SendAsync(
        HttpMethod method,
        string url,
        object? payload,
        CancellationToken cancellationToken)
    {
        using var requestMessage = new HttpRequestMessage(method, url);

        if (payload != null)
        {
            requestMessage.Content = new StringContent(
                JsonSerializer.Serialize(payload, SerializerOptions),
                Encoding.UTF8,
                "application/json");
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Options.RequestTimeout);

        try
        {
            using var response = await HttpClient.SendAsync(requestMessage, timeout.Token);
            var body = await response.Content.ReadAsStringAsync(timeout.Token);

            if (!response.IsSuccessStatusCode)
            {
                return OperationError.Failure(
                    "model_server_error",
                    $"{(int)response.StatusCode} {response.ReasonPhrase}: {Truncate(body)}");
            }

            using var document = JsonDocument.Parse(body);

            return document.RootElement.Clone();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The reader stopped the run: the server did nothing wrong, and the request must not be
            // repeated.
            return OperationError.Failure(CompletionFailure.Cancelled, "Перевод прерван");
        }
        catch (OperationCanceledException)
        {
            return OperationError.Failure(
                CompletionFailure.Timeout,
                $"Модельный сервер не ответил за {Options.RequestTimeout:hh\\:mm\\:ss}");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return OperationError.Failure(CompletionFailure.Unreachable, exception.Message);
        }
    }

    protected static string Truncate(string value, int length = 300)
        => value.Length <= length ? value : value[..length] + "…";
}

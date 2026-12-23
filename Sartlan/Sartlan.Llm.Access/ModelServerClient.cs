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

    // The timeout is a parameter because asking a server for its model list is not worth the
    // budget a generation gets.
    protected async Task<OperationResult<JsonElement>> SendAsync(
        HttpMethod method,
        string url,
        object? payload,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null)
    {
        using var requestMessage = new HttpRequestMessage(method, url);

        if (payload != null)
        {
            requestMessage.Content = new StringContent(
                JsonSerializer.Serialize(payload, SerializerOptions),
                Encoding.UTF8,
                "application/json");
        }

        var requestTimeout = timeout ?? Options.RequestTimeout;

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(requestTimeout);
        var timeoutToken = timeoutCts.Token;

        try
        {
            using var response = await HttpClient.SendAsync(requestMessage, timeoutToken);
            var body = await response.Content.ReadAsStringAsync(timeoutToken);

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
        // The TCP connect gave up on its own budget: the server never accepted the connection,
        // which is a different news for the reader than a slow answer.
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested
                                                           && !timeoutToken.IsCancellationRequested)
        {
            return OperationError.Failure(
                CompletionFailure.Unreachable,
                $"Модельный сервер не принял соединение за {Options.ConnectTimeout:hh\\:mm\\:ss}");
        }
        catch (OperationCanceledException)
        {
            return OperationError.Failure(
                CompletionFailure.Timeout,
                $"Модельный сервер не ответил за {requestTimeout:hh\\:mm\\:ss}");
        }
        catch (HttpRequestException exception)
        {
            return OperationError.Failure(CompletionFailure.Unreachable, exception.Message);
        }
        catch (JsonException exception)
        {
            return OperationError.Failure(CompletionFailure.Unreachable, exception.Message);
        }
    }

    protected static string Truncate(string value, int length = 300)
        => value.Length <= length ? value : value[..length] + "…";
}

namespace Sartlan.Application.Data.Providers;

// The failure codes a model-server client answers with when a request never produced a Translation.
// They are the contract between the client that saw the failure and the handler that decides whether
// to ask again.
public static class CompletionFailure
{
    // The server could not be reached at all.
    public const string Unreachable = "model_server_unreachable";

    // The server did not answer within Llm:RequestTimeout.
    public const string Timeout = "model_server_timeout";

    // The server answered with an empty or missing completion.
    public const string Empty = "empty_completion";

    // The reader stopped the run.
    public const string Cancelled = "cancelled";

    // Repeating an identical request helps only when the server never answered it — was not there,
    // was too slow, answered with nothing. A server that answered with an error refuses the same
    // request the same way, and one such attempt already costs minutes.
    public static bool IsRetryable(string code)
        => code is Unreachable or Timeout or Empty;
}

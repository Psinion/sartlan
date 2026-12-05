namespace Sartlan.Llm.Access;

// Tuning of the model server clients. Bound from the "Llm" section of appsettings.json.
public class LlmClientOptions
{
    // A local model needs minutes for one chain link, so the default HttpClient timeout
    // of hundred seconds is far too short.
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(10);
}

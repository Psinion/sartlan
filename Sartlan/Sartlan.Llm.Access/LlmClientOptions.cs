namespace Sartlan.Llm.Access;

// Tuning of the model server clients. Bound from the "Llm" section of appsettings.json.
public class LlmClientOptions
{
    // A local model needs minutes for one chain link, so the default HttpClient timeout
    // of hundred seconds is far too short.
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(10);

    // How long a server is given to accept the connection at all. A server that is not
    // there must not make a dialog or a Run wait out the whole RequestTimeout, so the
    // connect phase gets its own short budget.
    public TimeSpan ConnectTimeout { get; set; } = TimeSpan.FromSeconds(10);

    // Which models the server holds is a question a live server answers at once, so the
    // model list gets a budget far shorter than a completion gets.
    public TimeSpan ModelsTimeout { get; set; } = TimeSpan.FromSeconds(15);
}

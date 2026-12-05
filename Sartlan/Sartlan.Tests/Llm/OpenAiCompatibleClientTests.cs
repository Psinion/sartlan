using System.Net;
using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Domain.Enums;
using Sartlan.Llm.Access;

namespace Sartlan.Tests.Llm;

public class OpenAiCompatibleClientTests
{
    private const string ChatAnswer = """
                                     { "model": "phi-3-mini", "choices": [ { "message": { "content": "переведённый текст" } } ] }
                                     """;

    private static OpenAiCompatibleClient CreateClient(
        StubHttpMessageHandler handler,
        TimeSpan? timeout = null)
    {
        var options = new LlmClientOptions { RequestTimeout = timeout ?? TimeSpan.FromSeconds(5) };

        return new OpenAiCompatibleClient(new HttpClient(handler) { Timeout = options.RequestTimeout }, options);
    }

    private static LlmCompletionRequest Request(
        LlmProviderType provider,
        string apiUrl,
        string? model)
    {
        return new LlmCompletionRequest(
            provider,
            apiUrl,
            model,
            [new LlmMessage("user", "оригинал")],
            2048,
            12288,
            0.7);
    }

    [Fact]
    public async Task Generates_through_the_chat_endpoint_of_the_server_root()
    {
        var handler = new StubHttpMessageHandler(ChatAnswer);
        var client = CreateClient(handler);

        var result = await client.CompleteAsync(
            Request(LlmProviderType.LlamaCpp, "http://localhost:8080/", "qwen-instruct"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("переведённый текст", result.Value!.Text);
        Assert.Equal("http://localhost:8080/v1/chat/completions", handler.Requests[0].Url);

        using var payload = JsonDocument.Parse(handler.Requests[0].Body);

        Assert.Equal("qwen-instruct", payload.RootElement.GetProperty("model").GetString());
        Assert.Equal(2048, payload.RootElement.GetProperty("max_tokens").GetInt32());
        Assert.Equal(1.1, payload.RootElement.GetProperty("repeat_penalty").GetDouble());
    }

    [Fact]
    public async Task Accepts_saved_addresses_that_already_carry_the_openai_prefix()
    {
        var handler = new StubHttpMessageHandler(ChatAnswer);
        var client = CreateClient(handler);

        var result = await client.CompleteAsync(
            Request(LlmProviderType.LmStudio, "http://localhost:1234/v1", "gemma"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("http://localhost:1234/v1/chat/completions", handler.Requests[0].Url);
    }

    [Fact]
    public async Task Uses_the_model_the_server_reports_when_none_is_chosen()
    {
        var handler = new StubHttpMessageHandler(path => path switch
        {
            "/v1/models" => (HttpStatusCode.OK, """{ "data": [ { "id": "phi-3-mini" } ] }"""),
            _ => (HttpStatusCode.OK, ChatAnswer)
        });
        var client = CreateClient(handler);

        var result = await client.CompleteAsync(
            Request(LlmProviderType.LlamaCpp, "http://localhost:8080", null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);

        using var payload = JsonDocument.Parse(handler.Requests[^1].Body);

        Assert.Equal("phi-3-mini", payload.RootElement.GetProperty("model").GetString());
    }

    [Fact]
    public async Task Reads_the_model_list_of_a_server()
    {
        var handler = new StubHttpMessageHandler("""{ "data": [ { "id": "model-a" }, { "id": "model-b" } ] }""");
        var client = CreateClient(handler);

        var result = await client.ListModelsAsync(
            new LlmModelsRequest(LlmProviderType.LlamaCpp, "http://localhost:9090"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["model-a", "model-b"], result.Value!.ToArray());
        Assert.Equal("http://localhost:9090/v1/models", handler.Requests[0].Url);
    }

    [Fact]
    public async Task Reports_the_answer_of_a_failing_server_as_an_error()
    {
        var handler = new StubHttpMessageHandler(_ => (
            HttpStatusCode.BadRequest,
            """{ "error": { "message": "model not loaded" } }"""));
        var client = CreateClient(handler);

        var result = await client.CompleteAsync(
            Request(LlmProviderType.LlamaCpp, "http://localhost:8080", "qwen-instruct"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("400", result.Error.Description);
    }
}

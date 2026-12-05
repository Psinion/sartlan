using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Domain.Enums;
using Sartlan.Llm.Access;

namespace Sartlan.Tests.Llm;

public class CoboldCppClientTests
{
    private const string GenerationAnswer = """{ "results": [ { "text": " перевод " } ] }""";

    private static CoboldCppClient CreateClient(StubHttpMessageHandler handler)
    {
        var options = new LlmClientOptions { RequestTimeout = TimeSpan.FromSeconds(5) };

        return new CoboldCppClient(new HttpClient(handler) { Timeout = options.RequestTimeout }, options);
    }

    [Fact]
    public async Task Formats_the_prompt_itself_and_posts_to_the_native_endpoint()
    {
        var handler = new StubHttpMessageHandler(GenerationAnswer);
        var client = CreateClient(handler);

        var request = new LlmCompletionRequest(
            LlmProviderType.CoboldCpp,
            "http://localhost:8000",
            null,
            [
                new LlmMessage("system", "Ты переводчик."),
                new LlmMessage("user", "оригинал")
            ],
            2048,
            12288,
            0.7);

        var result = await client.CompleteAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        // CoboldCpp output is stored as the server returned it.
        Assert.Equal(" перевод ", result.Value!.Text);
        Assert.Equal("http://localhost:8000/api/v1/generate", handler.Requests[0].Url);

        using var payload = JsonDocument.Parse(handler.Requests[0].Body);

        Assert.Equal("<|turn>system\nТы переводчик.<turn|><|turn>user\nоригинал<turn|>",
            payload.RootElement.GetProperty("prompt").GetString());
        Assert.Equal(12288, payload.RootElement.GetProperty("max_context_length").GetInt32());
        Assert.Equal(2048, payload.RootElement.GetProperty("max_length").GetInt32());
    }

    [Fact]
    public async Task Has_no_model_list_to_offer()
    {
        var handler = new StubHttpMessageHandler("""{ "data": [] }""");
        var client = CreateClient(handler);

        var result = await client.ListModelsAsync(
            new LlmModelsRequest(LlmProviderType.CoboldCpp, "http://localhost:8000"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Empty(handler.Requests);
    }
}

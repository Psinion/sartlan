using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Domain.Entities.Providers;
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
        string? model,
        ModelParameters? parameters = null)
    {
        return new LlmCompletionRequest(
            provider,
            apiUrl,
            model,
            [new LlmMessage("user", "оригинал")],
            parameters ?? ModelParameters.Default);
    }

    private static JsonDocument PayloadOf(StubHttpMessageHandler handler, int index = 0)
        => JsonDocument.Parse(handler.Requests[index].Body);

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

        using var body = PayloadOf(handler);
        var payload = body.RootElement;

        Assert.Equal("qwen-instruct", payload.GetProperty("model").GetString());
        Assert.Equal(0.6, payload.GetProperty("temperature").GetDouble());
        Assert.Equal(64, payload.GetProperty("top_k").GetInt32());
        Assert.Equal(0.9, payload.GetProperty("top_p").GetDouble());
        Assert.Equal(0.05, payload.GetProperty("min_p").GetDouble());
        Assert.Equal(1.1, payload.GetProperty("repeat_penalty").GetDouble());
        Assert.Equal(3072, payload.GetProperty("max_tokens").GetInt32());
    }

    [Fact]
    public async Task Sends_nothing_the_provider_left_empty_letting_the_server_decide()
    {
        var handler = new StubHttpMessageHandler(ChatAnswer);
        var client = CreateClient(handler);

        var request = Request(
            LlmProviderType.LlamaCpp,
            "http://localhost:8080",
            "qwen-instruct",
            new ModelParameters(null, null, null, null, null, null, null));

        await client.CompleteAsync(request, CancellationToken.None);

        using var body = PayloadOf(handler);
        var payload = body.RootElement;

        foreach (var name in new[] { "temperature", "top_k", "top_p", "min_p", "repeat_penalty", "max_tokens" })
        {
            Assert.False(payload.TryGetProperty(name, out _));
        }
    }

    [Fact]
    public async Task Tells_llama_cpp_to_think_through_the_chat_template_arguments()
    {
        var handler = new StubHttpMessageHandler(ChatAnswer);
        var client = CreateClient(handler);

        var request = Request(LlmProviderType.LlamaCpp, "http://localhost:8080", "gemma", ModelParameters.Default with
        {
            Thinking = true
        });

        await client.CompleteAsync(request, CancellationToken.None);

        using var body = PayloadOf(handler);
        var payload = body.RootElement;

        Assert.True(payload.GetProperty("chat_template_kwargs").GetProperty("enable_thinking").GetBoolean());
        Assert.False(payload.TryGetProperty("enable_thinking", out _));
    }

    [Fact]
    public async Task Keeps_an_unset_thinking_flag_off_instead_of_leaving_it_to_the_template()
    {
        var handler = new StubHttpMessageHandler(ChatAnswer);
        var client = CreateClient(handler);

        var request = Request(
            LlmProviderType.LlamaCpp,
            "http://localhost:8080",
            "gemma",
            new ModelParameters(null, null, null, null, null, null, null));

        await client.CompleteAsync(request, CancellationToken.None);

        using var body = PayloadOf(handler);
        var payload = body.RootElement;

        Assert.False(payload.GetProperty("chat_template_kwargs").GetProperty("enable_thinking").GetBoolean());
    }

    [Fact]
    public async Task Keeps_llama_cpp_only_parameters_away_from_lm_studio()
    {
        var handler = new StubHttpMessageHandler(ChatAnswer);
        var client = CreateClient(handler);

        var request = Request(LlmProviderType.LmStudio, "http://localhost:1234", "gemma", ModelParameters.Default with
        {
            Thinking = true
        });

        await client.CompleteAsync(request, CancellationToken.None);

        using var body = PayloadOf(handler);
        var payload = body.RootElement;

        // max_tokens truncates translations on LM Studio, so it is never sent there.
        Assert.False(payload.TryGetProperty("max_tokens", out _));
        Assert.False(payload.TryGetProperty("top_k", out _));
        Assert.False(payload.TryGetProperty("min_p", out _));
        Assert.False(payload.TryGetProperty("repeat_penalty", out _));
        Assert.Equal(0.9, payload.GetProperty("top_p").GetDouble());
        Assert.True(payload.GetProperty("enable_thinking").GetBoolean());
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

        using var body = PayloadOf(handler, handler.Requests.Count - 1);
        var payload = body.RootElement;

        Assert.Equal("phi-3-mini", payload.GetProperty("model").GetString());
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
    public async Task Gives_up_on_a_silent_model_list_far_earlier_than_on_a_completion()
    {
        // A server that accepts nothing and answers nothing must not make the model dialog
        // wait out the completion budget: the list has its own short one.
        var handler = new HangingHttpMessageHandler();
        var options = new LlmClientOptions
        {
            RequestTimeout = TimeSpan.FromMinutes(10),
            ModelsTimeout = TimeSpan.FromMilliseconds(200)
        };
        var client = new OpenAiCompatibleClient(
            new HttpClient(handler) { Timeout = options.RequestTimeout },
            options);

        var stopwatch = Stopwatch.StartNew();

        var result = await client.ListModelsAsync(
            new LlmModelsRequest(LlmProviderType.LlamaCpp, "http://localhost:9090"),
            CancellationToken.None);

        stopwatch.Stop();

        Assert.False(result.IsSuccess);
        Assert.Equal(CompletionFailure.Timeout, result.Error.Code);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), "the model list waited for a completion");
    }

    // Answers nothing at all, the way a server behind a silently dropping firewall does.
    private sealed class HangingHttpMessageHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);

            throw new InvalidOperationException("the handler is only meant to hang");
        }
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

    [Fact]
    public async Task Keeps_the_reason_the_answer_ended_so_a_cut_translation_is_visible()
    {
        var handler = new StubHttpMessageHandler(
            """{ "choices": [ { "message": { "content": "обрезанный перевод" }, "finish_reason": "length" } ] }""");
        var client = CreateClient(handler);

        var result = await client.CompleteAsync(
            Request(LlmProviderType.LlamaCpp, "http://localhost:8080", "qwen-instruct"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("length", result.Value!.FinishReason);
    }

    [Fact]
    public async Task Reads_the_chain_of_thought_a_server_keeps_apart_from_the_answer()
    {
        var handler = new StubHttpMessageHandler(
            """{ "choices": [ { "message": { "content": "перевод", "reasoning_content": "размышление сервера" } } ] }""");
        var client = CreateClient(handler);

        var result = await client.CompleteAsync(
            Request(LlmProviderType.LlamaCpp, "http://localhost:8080", "qwen-instruct"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("размышление сервера", result.Value!.Thoughts);
        Assert.Null(result.Value!.FinishReason);
    }
}

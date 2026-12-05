using Sartlan.Application.Data.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;
using Sartlan.Llm.Access;

namespace Sartlan.Tests.Llm;

public class LlmClientFactoryTests
{
    // Only the dialect marker matters for the factory.
    private sealed class FakeClient(LlmProviderType supported) : ILLMClient
    {
        public bool Supports(LlmProviderType type) => type == supported;

        public Task<OperationResult<LlmCompletion>> CompleteAsync(
            LlmCompletionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult<OperationResult<LlmCompletion>>(new LlmCompletion(string.Empty, null));

        public Task<OperationResult<IReadOnlyList<string>>> ListModelsAsync(
            LlmModelsRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult<OperationResult<IReadOnlyList<string>>>(Array.Empty<string>());
    }

    [Fact]
    public void Picks_the_client_that_speaks_the_provider()
    {
        var factory = new LlmClientFactory([
            new FakeClient(LlmProviderType.CoboldCpp),
            new FakeClient(LlmProviderType.LlamaCpp)
        ]);

        var client = factory.GetClient(LlmProviderType.LlamaCpp);

        Assert.True(client.IsSuccess);
        Assert.True(client.Value!.Supports(LlmProviderType.LlamaCpp));
    }

    [Fact]
    public void Fails_for_a_provider_nothing_speaks()
    {
        var factory = new LlmClientFactory([new FakeClient(LlmProviderType.LmStudio)]);

        var client = factory.GetClient(LlmProviderType.CoboldCpp);

        Assert.False(client.IsSuccess);
        Assert.Equal("unsupported_provider", client.Error.Code);
    }

    [Theory]
    [InlineData("http://localhost:8080/", "http://localhost:8080")]
    [InlineData("http://localhost:1234/v1", "http://localhost:1234")]
    [InlineData("http://localhost:8080/v1/", "http://localhost:8080")]
    [InlineData("  http://localhost:8000 ", "http://localhost:8000")]
    public void Server_root_survives_saved_addresses_that_are_not_roots(string saved, string expected)
    {
        Assert.Equal(expected, ServerRoot.ToRoot(saved, string.Empty));
    }
}

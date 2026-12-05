using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Providers;

public partial class ProviderDto
{
    public long Id { get; set; }

    public LlmProviderType Type { get; set; }

    public string ApiUrl { get; set; } = string.Empty;

    public string? Model { get; set; }

    public bool IsCurrent { get; set; }
}

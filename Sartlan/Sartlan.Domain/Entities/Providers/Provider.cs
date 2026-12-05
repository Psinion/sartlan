using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Providers;

// A model server the app translates with. Exactly one provider is current at a time.
public class Provider : Entity<long>
{
    [Required]
    public LlmProviderType Type { get; set; }

    // Root of the server without a trailing slash and without the "/v1" suffix.
    [Required]
    public string ApiUrl { get; set; } = string.Empty;

    // Empty means "whichever model the server has loaded".
    public string? Model { get; set; }

    [Required]
    public bool IsCurrent { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public void MakeCurrent()
    {
        IsCurrent = true;
    }

    public void StepAside()
    {
        IsCurrent = false;
    }

    public void Reconfigure(string apiUrl, string? model)
    {
        ApiUrl = apiUrl;
        Model = model;
        UpdatedAt = DateTime.UtcNow;
    }
}

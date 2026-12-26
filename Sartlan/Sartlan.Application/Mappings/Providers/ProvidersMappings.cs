using Sartlan.Application.DTOs.Providers;
using Sartlan.Domain.Entities.Providers;

namespace Sartlan.Application.Mappings.Providers;

public static class ProvidersMappings
{
    public static ProviderDto ToDto(this Provider entity)
    {
        return new ProviderDto()
        {
            Id = entity.Id,
            Type = entity.Type,
            ApiUrl = entity.ApiUrl,
            Model = entity.Model,
            Temperature = entity.Temperature,
            TopK = entity.TopK,
            TopP = entity.TopP,
            MinP = entity.MinP,
            RepeatPenalty = entity.RepeatPenalty,
            MaxTokens = entity.MaxTokens,
            Thinking = entity.Thinking,
            ContextTailBudgetChars = entity.ContextTailBudgetChars,
            GlossaryScanBatchSize = entity.GlossaryScanBatchSize,
            IsCurrent = entity.IsCurrent,
        };
    }
}

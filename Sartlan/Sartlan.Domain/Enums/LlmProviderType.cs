namespace Sartlan.Domain.Enums;

// Travels over the wire as an int: keep the order in sync with the TypeScript mirror
// in SartlanVue/src/shared/types/providers.ts.
public enum LlmProviderType
{
    LlamaCpp,
    LmStudio,
    CoboldCpp
}

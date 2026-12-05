// Mirrors Sartlan.Domain.Enums.LlmProviderType — the C# order and values must stay equal,
// the enum crosses the wire as an int.
export enum LlmProviderType {
  LlamaCpp = 0,
  LmStudio = 1,
  CoboldCpp = 2
}

export interface IProvider {
  id: number;
  type: LlmProviderType;
  // Root of the model server, no trailing slash and no "/v1" suffix.
  apiUrl: string;
  // Empty means "whichever model the server has loaded".
  model: string | null;
  isCurrent: boolean;
}

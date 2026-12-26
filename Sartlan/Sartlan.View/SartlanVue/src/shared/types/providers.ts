// Mirrors Sartlan.Domain.Enums.LlmProviderType — the C# order and values must stay equal,
// the enum crosses the wire as an int.
export enum LlmProviderType {
  LlamaCpp = 0,
  LmStudio = 1
}

// What a Provider stores about the model behind it: how it samples an answer and how much of
// the Context Tail a request carries. The samplers mirror ModelParameters in Sartlan.Domain.
export interface IProviderModelSettings {
  // An empty field is sent as empty, which means "ask the model server nothing".
  temperature: number | null;
  topK: number | null;
  topP: number | null;
  minP: number | null;
  repeatPenalty: number | null;
  maxTokens: number | null;
  // Unlike the samplers, thinking is always answered explicitly: a chat template reads a
  // missing flag as off.
  thinking: boolean | null;
  // Characters of the previous ChainLink carried into a request.
  contextTailBudgetChars: number;
  // How many ChainLinks one Glossary scan request covers — a bigger batch is fewer model calls.
  glossaryScanBatchSize: number;
}

// Mirrors ModelParameters.Default and Provider.DefaultContextTailBudgetChars in Sartlan.Domain;
// a Provider that has never been saved starts here.
export const DEFAULT_MODEL_SETTINGS: IProviderModelSettings = {
  temperature: 0.6,
  topK: 64,
  topP: 0.9,
  minP: 0.05,
  repeatPenalty: 1.1,
  maxTokens: 3072,
  thinking: false,
  contextTailBudgetChars: 4000,
  glossaryScanBatchSize: 4
};

export interface IProvider extends IProviderModelSettings {
  id: number;
  type: LlmProviderType;
  // Root of the model server, no trailing slash and no "/v1" suffix.
  apiUrl: string;
  // Empty means "whichever model the server has loaded".
  model: string | null;
  isCurrent: boolean;
}

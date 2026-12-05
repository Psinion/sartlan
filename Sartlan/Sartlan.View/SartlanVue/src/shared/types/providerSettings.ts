export interface CoboldCppSettings {
  apiUrl: string;
}

export interface LMStudioSettings {
  // Root of the server, no trailing slash and no "/v1" suffix.
  apiUrl: string;
  // Empty means "whichever model the server has loaded".
  model?: string;
}

export interface LlamaCppSettings {
  // Root of the server, no trailing slash and no "/v1" suffix.
  apiUrl: string;
  // Empty means "whichever model the server has loaded".
  model?: string;
}

export interface ProviderSettingsMap {
  coboldcpp: CoboldCppSettings;
  lmstudio: LMStudioSettings;
  llamacpp: LlamaCppSettings;
}

export type ProviderType = keyof ProviderSettingsMap;

export interface CoboldCppSettings {
  apiUrl: string;
}

export interface LMStudioSettings {
  apiUrl: string;
  model?: string;
}

export interface ProviderSettingsMap {
  coboldcpp: CoboldCppSettings;
  lmstudio: LMStudioSettings;
}

export type ProviderType = keyof ProviderSettingsMap;

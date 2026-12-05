import type { IProviderModelSettings } from "@/shared/types/providers.ts";

// Settings of one model server, sent to PUT api/providers/{type}.
export interface IProviderUpdateRequest extends IProviderModelSettings {
  apiUrl: string;
  model?: string | null;
}

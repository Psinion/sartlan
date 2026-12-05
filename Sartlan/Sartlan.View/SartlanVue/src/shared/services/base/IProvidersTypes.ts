// Settings of one model server, sent to PUT api/providers/{type}.
export interface IProviderUpdateRequest {
  apiUrl: string;
  model?: string | null;
}

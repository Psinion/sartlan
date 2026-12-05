export interface IProjectCreateRequest {
  title: string;
}

export interface IProjectUpdateRequest {
  title: string;
  systemPrompt: string;
  glossary: string;
}

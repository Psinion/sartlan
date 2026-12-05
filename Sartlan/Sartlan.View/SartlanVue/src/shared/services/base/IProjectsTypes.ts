export interface IProjectCreateRequest {
  title: string;
}

export interface IProjectUpdateRequest {
  title: string;
  systemPrompt: string;
  glossary: string;
  // The Translation Checks to switch off for this Project, by their code.
  switchedOffChecks: string[];
}

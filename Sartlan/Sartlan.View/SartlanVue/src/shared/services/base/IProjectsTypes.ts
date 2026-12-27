export interface IProjectCreateRequest {
  title: string;
}

export interface IProjectUpdateRequest {
  title: string;
  systemPrompt: string;
  glossary: string;
  // The Translation Checks to switch off for this Project, by their code.
  switchedOffChecks: string[];
  // Whether every finished Translation of this Project gets a blind Editing Pass.
  usesEditingPass: boolean;
  // The card about the story; the Synopsis Pass rewrites it wholesale, a person edits it by hand.
  synopsis: string;
  // The instruction for the Synopsis Pass; empty selects the built-in template.
  synopsisPrompt: string;
}

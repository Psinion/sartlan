import type { ProjectKind } from "@/shared/types/projects.ts";

export interface IProjectCreateRequest {
  title: string;
  // Chosen at creation and never changed: a Chain of prose links or a table of game lines.
  kind: ProjectKind;
  // Языки для игрового проекта; пустой исходный язык значит "en".
  sourceLanguage?: string;
  referenceLanguage?: string | null;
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
  // Языки проекта игровых строк — задавать до первого импорта (дубли по ним ключуются).
  sourceLanguage: string;
  referenceLanguage: string | null;
}

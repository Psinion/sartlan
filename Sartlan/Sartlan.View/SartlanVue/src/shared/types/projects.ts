export interface IProjectBase {
  id: number;
  title: string;
}

export interface IProject extends IProjectBase {
  systemPrompt: string;
  glossary: string;
  // The Translation Checks this Project switches off, by their code.
  switchedOffChecks: string[];
  // Whether every finished Translation gets a blind Editing Pass.
  usesEditingPass: boolean;
  createdAt: Date;
  updatedAt: Date;
}

export enum ChainLinkStatus
{
  Pending = 0,
  Translating = 1,
  Completed = 2
}

export enum TranslationCheckSeverity
{
  Warning = 0,
  Violation = 1
}

// One finding of a ChainLink's Verdict. The code is stable: it is how a Project switches a check
// off and how the UI names the finding.
export interface ITranslationFinding
{
  code: string;
  message: string;
  severity: TranslationCheckSeverity;
}

export interface IProjectChainLink {
  id: number;
  projectId: string;
  original: string;
  translate: string;
  orderIndex: number;
  status: ChainLinkStatus;
  duration: number | null | undefined;
  verdict: ITranslationFinding[];
  isReviewed: boolean;
  // The Translation came out of a Repair Pass, so the link belongs in Review.
  reattempted: boolean;
  createdAt: Date;
  updatedAt: Date;

  // VM fields
  isLoading: boolean;
}

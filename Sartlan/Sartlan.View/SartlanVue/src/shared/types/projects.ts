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
  // The card about the story, composed by the Synopsis Pass; a person may edit it by hand.
  synopsis: string | null;
  // The instruction the Synopsis Pass follows; empty means the built-in template.
  synopsisPrompt: string | null;
  createdAt: Date;
  updatedAt: Date;
}

export enum ChainLinkStatus
{
  Pending = 0,
  Translating = 1,
  Completed = 2
}

// A Translation Run belongs to the server: the page starts it, stops it and watches it. Closing
// the tab stops nothing.
export enum TranslationRunStatus
{
  Running = 0,
  Stopped = 1,
  Completed = 2
}

export interface ITranslationRun
{
  id: number;
  projectId: number;
  status: TranslationRunStatus;
  // Why the Run waits before retrying the same link; empty while nothing failed since the last
  // translated link.
  lastError: string | null;
  createdAt: Date;
  updatedAt: Date | null;
}

// How far a running Glossary Map pass has got; the settings UI polls it while the pass runs elsewhere.
// scanned and total count ChainLinks, not model requests.
export interface IGlossaryScanProgress
{
  scanned: number;
  total: number;
  running: boolean;
}

// How far a running Synopsis Pass has got; the settings UI polls it while the pass runs elsewhere.
// scanned and total count ChainLinks, not model requests.
export interface ISynopsisProgress
{
  scanned: number;
  total: number;
  running: boolean;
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
  // Куда смотреть в переводе: куски, дословно из него взятые. Пусто, когда находка про всё звено
  // или про то, чего в переводе нет.
  excerpts: string[];
}

// Что отвечает переделка выделенного куска перевода: сам фрагмент и то, что проверки сказали бы о
// звене, если его принять. Нигде не сохраняется — вариант становится переводом только в руках
// человека.
export interface IRewriteResult
{
  fragment: string;
  verdict: ITranslationFinding[];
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

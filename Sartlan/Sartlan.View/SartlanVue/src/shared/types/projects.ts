export interface IProjectBase {
  id: number;
  title: string;
}

export interface IProject extends IProjectBase {
  // What the Project carries: a Chain of prose links or a table of game lines. Chosen at creation,
  // never changed afterwards.
  kind: ProjectKind;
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
  // Языки проекта игровых строк: исходный и язык оригинала (ADR 0017). Задаются до импорта —
  // схлопывание дублей ключуется по ним и потом не переключует.
  sourceLanguage: string;
  referenceLanguage: string | null;
  createdAt: Date;
  updatedAt: Date;
}

export enum ChainLinkStatus
{
  Pending = 0,
  Translating = 1,
  Completed = 2
}

// What kind of material a Project translates. The two never mix inside one Project (ADR 0017).
export enum ProjectKind
{
  Prose = 0,
  GameText = 1
}

export enum TextEntryStatus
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

// Что делает Run: переводит строки или перепроверяет готовые по оригиналу (ADR 0019).
export enum TranslationRunKind
{
  Translate = 0,
  Recheck = 1
}

export interface ITranslationRun
{
  id: number;
  projectId: number;
  status: TranslationRunStatus;
  kind: TranslationRunKind;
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

// One line of a Game Text Project, as the table view sees it (ADR 0017).
export interface ITextEntry {
  id: number;
  projectId: number;
  // The game's own key; Export writes back by it.
  externalId: string;
  // Adapter-supplied labels; null when the format had nothing to say.
  groupLabel: string | null;
  speaker: string | null;
  orderIndex: number;
  // The source texts by language, as a plain map.
  sources: Record<string, string>;
  translation: string | null;
  status: TextEntryStatus;
  duration: number | null;
  verdict: ITranslationFinding[];
  isReviewed: boolean;
  reattempted: boolean;
  // Set when this entry repeats another's Source Text and was filled from it; a hand edit clears it.
  duplicateOfId: number | null;
  createdAt: Date;
  updatedAt: Date | null;

  // VM fields
  isLoading: boolean;
}

// One page of a Game Text table, with the whole count for paging.
export interface ITextEntryPage {
  items: ITextEntry[];
  total: number;
}

// The whole Game Text table counted: the page sees five hundred rows, the progress line must see all.
export interface IGametextSummary {
  total: number;
  translated: number;
  untranslated: number;
  needsReview: number;
  recheckPending: number;
}

// What one Game Text import did to the Project's table.
export interface IGametextImportResult {
  added: number;
  updated: number;
  // Entries collapsed onto another entry's Source Text; they wait for the representative's fill.
  duplicates: number;
  // Completed entries whose Source Text changed at re-extract: their Translation now stands over
  // different words and should be looked at again.
  stale: number;
}

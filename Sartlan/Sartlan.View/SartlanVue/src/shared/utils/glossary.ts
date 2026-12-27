// The Glossary of a Project is one text column. It holds either JSON entries — what this file writes —
// or the plain `термин = вариант | вариант # оговорка` lines a person pastes, so rows written before
// entries existed keep working. Reading accepts both; the shape a person edits is always the line one.
export interface IGlossaryEntry {
  term: string;
  renderings: string[];
  // A term a human vouched for. Only approved entries reach the model and the Translation Checks;
  // a proposed one waits for a person.
  approved: boolean;
  // Что нельзя сказать парой «термин = вариант»: род, склоняется ли имя. Оговорка обязательна только
  // для модели — ни одна проверка её не читает.
  note?: string;
  // Форма термина на Reference Language проекта — китайское «Gein» за латинской записью. Её тоже
  // читает только модель: она помогает найти имя в китайской справке, но ничего не проверяет.
  referenceForm?: string;
}

export interface IGlossaryParsing {
  entries: IGlossaryEntry[];
  // Lines that are neither empty nor a term. Saving refuses while any of them is left.
  unparsable: string[];
}

const LINE_BREAKS = /[\r\n]+/;

// Строка оканчивается оговоркой после вариантов — там, где человек уже закончил с терминами.
const NOTE_LIMIT = 200;

// Форма на языке оригинала — имя, а не предложение; она едет сразу за термином, после «@».
const REFERENCE_LIMIT = 100;

export function parseGlossary(text: string | null | undefined): IGlossaryParsing {
  const stored = (text ?? "").trim();

  if (stored.startsWith("[")) {
    return fromJson(stored);
  }

  const entries: IGlossaryEntry[] = [];
  const unparsable: string[] = [];

  for (const line of stored.split(LINE_BREAKS)) {
    const value = line.trim();

    if (value.length === 0) {
      continue;
    }

    const separator = value.indexOf("=");
    const termPart = separator > 0 ? value.slice(0, separator) : "";

    // Форму оригинала ищем только до «=»: в варианте знак «@» возможен — та же сделка, что и с «#».
    const referenceAt = termPart.indexOf("@");
    const term = referenceAt < 0 ? termPart.trim() : termPart.slice(0, referenceAt).trim();
    const referenceForm = referenceAt < 0 ? undefined : cleanReference(termPart.slice(referenceAt + 1));
    const rest = separator > 0 ? value.slice(separator + 1) : "";

    // Оговорку ищем только после термина: в самом термине знак решётки возможен.
    const noteAt = rest.indexOf("#");
    const renderings = separator > 0 ? clean((noteAt < 0 ? rest : rest.slice(0, noteAt)).split("|")) : [];

    if (term.length === 0 || renderings.length === 0) {
      unparsable.push(value);
      continue;
    }

    merge(entries, {
      term,
      renderings,
      approved: true,
      note: noteAt < 0 ? undefined : cleanNote(rest.slice(noteAt + 1)),
      referenceForm
    });
  }

  return { entries, unparsable };
}

// Что уходит в колонку. Пустой глоссарий остаётся пустой колонкой, а не "[]".
export function glossaryToJson(entries: IGlossaryEntry[]): string {
  if (entries.length === 0) {
    return "";
  }

  return JSON.stringify(entries.map(entry => ({
    term: entry.term,
    renderings: entry.renderings,
    approved: entry.approved,
    ...(entry.note ? { note: entry.note } : {}),
    ...(entry.referenceForm ? { referenceForm: entry.referenceForm } : {})
  })));
}

// The text the textarea shows. Plain text comes back untouched, so nothing a person wrote vanishes
// from the screen; a JSON column is unfolded into the lines it stands for. A proposal a person has not
// confirmed is left out: the line a term reads in here is a line they agreed to, and the list of
// proposals is where an unconfirmed one is answered.
export function glossaryToText(stored: string | null | undefined): string {
  const value = (stored ?? "").trim();

  if (!value.startsWith("[")) {
    return stored ?? "";
  }

  try {
    const parsed: unknown = JSON.parse(value);

    if (!Array.isArray(parsed)) {
      return stored ?? "";
    }

    return parsed
      .filter(isEntry)
      .filter(entry => entry.approved !== false)
      .map(glossaryEntryToLine)
      .join("\n");
  }
  catch {
    return stored ?? "";
  }
}

// Одна запись той самой строкой, в которой её правят: «термин @форма = вариант | вариант # оговорка».
// Её же разворачивает glossaryToText, и той же строкой подтверждённое предложение попадает в поле
// ввода - иначе оговорка, которую нашёл скан (род, склонение), терялась бы в момент подтверждения.
export function glossaryEntryToLine(entry: {
  term: string;
  renderings: readonly unknown[];
  approved?: boolean;
  note?: unknown;
  referenceForm?: unknown;
}): string {
  const reference = cleanReference(entry.referenceForm);
  const line = `${entry.term.trim()}${reference ? ` @${reference}` : ""} = ${clean(entry.renderings.map(String)).join(" | ")}`;
  const note = cleanNote(entry.note);

  // Оговорка остаётся на той же строке, что и термин: рвать её на вторую строку значило бы
  // сделать из одной записи две.
  return note ? `${line} # ${note}` : line;
}

function fromJson(stored: string): IGlossaryParsing {
  try {
    const parsed: unknown = JSON.parse(stored);

    if (!Array.isArray(parsed)) {
      throw new Error("the glossary is not a list");
    }

    const entries: IGlossaryEntry[] = [];

    for (const candidate of parsed) {
      if (!isEntry(candidate)) {
        continue;
      }

      merge(entries, {
        term: candidate.term.trim(),
        renderings: clean(candidate.renderings.map(String)),
        approved: candidate.approved !== false,
        note: cleanNote(candidate.note),
        referenceForm: cleanReference(candidate.referenceForm)
      });
    }

    return { entries, unparsable: [] };
  }
  catch {
    // A column that stopped being readable is shown as it is and read as nothing.
    return { entries: [], unparsable: [] };
  }
}

function isEntry(candidate: unknown): candidate is {
  term: string;
  renderings: unknown[];
  approved?: boolean;
  note?: unknown;
  referenceForm?: unknown;
} {
  if (!candidate || typeof candidate !== "object") {
    return false;
  }

  const entry = candidate as { term?: unknown; renderings?: unknown };

  return typeof entry.term === "string"
    && entry.term.trim().length > 0
    && Array.isArray(entry.renderings);
}

// Оговорка — одна строка совета длиной в предложение.
function cleanNote(value: unknown): string | undefined {
  if (typeof value !== "string") {
    return undefined;
  }

  const note = value.replace(/[\r\n]+/g, " ").trim();

  return note.length === 0 ? undefined : note.slice(0, NOTE_LIMIT);
}

// Форма оригинала — одно имя в одну строку.
function cleanReference(value: unknown): string | undefined {
  if (typeof value !== "string") {
    return undefined;
  }

  const reference = value.split(/\s+/).filter(Boolean).join(" ");

  return reference.length === 0 ? undefined : reference.slice(0, REFERENCE_LIMIT);
}

function clean(values: string[]): string[] {
  const seen = new Set<string>();
  const kept: string[] = [];

  for (const value of values.map(candidate => candidate.trim())) {
    if (value.length === 0) {
      continue;
    }

    const key = value.toLowerCase();

    if (seen.has(key)) {
      continue;
    }

    seen.add(key);
    kept.push(value);
  }

  return kept;
}

// The same term written twice adds its renderings instead of becoming a second entry. Its first
// оговорка stays: the note is a decision, not a list to grow.
function merge(entries: IGlossaryEntry[], entry: IGlossaryEntry): void {
  const existing = entries.find(stored => stored.term.toLowerCase() === entry.term.toLowerCase());

  if (!existing) {
    entries.push(entry);
    return;
  }

  existing.renderings = clean([...existing.renderings, ...entry.renderings]);
  existing.note = existing.note ?? entry.note;
  existing.referenceForm = existing.referenceForm ?? entry.referenceForm;
}

# Game Text — design spec (ADR 0017)

A second kind of Project whose material is a keyed table of lines rather than a prose Chain.
Everything a line needs to survive a round trip into the game and back: its id, its speaker, its
source texts, its translation, its verdict. This spec is the contract; the slices at the end say
what gets built in what order.

## Terms (see GLOSSARY.md)

Game Text, Text Entry, Entry Batch, Speaker, Source Language, Reference Language, Reference Text.

## Shape of the data

`Project` gains:

- `Kind` — `ProjectKind { Prose = 0, GameText = 1 }`, as an int over the wire (+ TS mirror).
  A Prose project keeps Chain/ChainLinks untouched; a GameText project has TextEntries and no Chain.
- `SourceLanguage` — code of the language being translated from (`"en"`). Default `"en"`.
  The Glossary, the deduplication and every Translation Check read only this text.
- `ReferenceLanguage` — optional code of the original language (`"zh"`). Null means no reference.

`TextEntry` (new entity, one per game line):

| field | meaning |
| --- | --- |
| `ProjectId`, `OrderIndex` | position in the game's reading order, fixed at import |
| `ExternalId` | the game's own key (`bundle\|CAB\|4036\|storyText`), unique per Project |
| `Speaker` | display name of the voice, may be empty |
| `Sources` | JSON object `{ "en": "…", "zh": "…" }`; the `SourceLanguage` key must exist and is what everything else reads |
| `Translation` | the Russian line, empty until translated |
| `Status` | `TextEntryStatus { Pending = 0, Translating = 1, Completed = 2 }` |
| `Verdict` | Translation Verdict JSON, same as a ChainLink's |
| `Reattempted`, `Duration`, `DraftTranslation` | same meanings as on a ChainLink |
| `DuplicateOf` | entry id whose Source Text this one repeats; null for the representative; a hand edit clears it |

Rules that fall out of ADR 0017:

- The Source Text of an entry is **never hand-edited** — it is the game's text and inject matches
  on it. A hand edit is legal on the Translation and the Speaker only. Re-extracting the game and
  re-importing replaces Sources and flags a mismatched Completed entry as needing review, the way
  `stale` works in far-away-ru.
- **Dedup at import**: entries whose normalized `Sources[SourceLanguage]` is equal form a group;
  the first in reading order is the representative, the rest are **Duplicate Entries**. Only the
  representative is ever sent to the model. When it receives a Model Translation, that Translation
  is copied into every duplicate the person has not touched yet, right in the table, not at export
  — translating one line fills its copies in front of the reader. A hand edit never propagates:
  editing any entry, representative or duplicate, belongs to that entry alone and detaches it from
  the fill. So a repeated line reads identically all over the game (≈20% of Far Away) unless the
  person deliberately makes one copy differ. A duplicate whose Reference Text differs from its
  representative's is *not* collapsed — same English over different Chinese may mean different
  things; it gets its own row.
- **Order at import, once**: an adapter declares whether its file order is reading order;
  far-away chunks are reversed (`storyText` ids ascend against the reading direction).
- **The line is opaque.** Nothing in the core classifies what a line *is* — dialogue, label, item
  name. `Speaker` and `group` are labels the adapter may attach, and nothing reads their meaning;
  the Project's System Prompt is the only channel that tells the model what kind of text it is
  translating. Scene awareness is only packing advice: where the adapter supplies a group
  (faraway: `bundle|CAB`), an Entry Batch does not cross group boundaries when it can; a format
  that says nothing is one flat run of 1500-character batches.

## Import and Export are the boundary

Extraction from an engine, font patching and injection stay per-game scripts outside the service.
Sartlan takes keyed text and gives keyed text back. The neutral shape is the `entries` contract —
`docs/gametext-contract.md` states it for an extraction script, and the Game Text page shows it
copyable under «Контракт».

Import: `POST api/projects/{id}/gametext/import` — body `{ format, entries }`, where an entry is
`{ externalId, speaker?, group?, sources: { lang: text } }`. The format adapter (`"faraway"` first,
the neutral `"entries"` contract next) normalizes order, reverses when declared, deduplicates and merges: an existing ExternalId
keeps its Translation, Verdict and Status and only updates Sources, marking a changed Completed
entry for review. `speaker` and `group` are optional advice from the adapter, never read as meaning.
A new Project of kind GameText can be created from the same endpoint.

Export: `GET api/projects/{id}/gametext/export?format=faraway` — answers the same shape as the
import file with the stored `ru` of every entry, and never inventing order. Export writes what the
table holds — the duplicate filling already happened during translation. Fail-closed like the
pcmxiao lesson: pre-check the whole file first (every ExternalId known, no duplicates, every
requested entry translatable), and a failing pre-check writes nothing. Entries whose Translation
equals their Source Text or is empty are reported as *candidates*, not failures — matching against
the source is a signal, not a verdict.

## The batch and the Run

`TranslationRun` keeps its shape (one active Run per Project, resumes after restart, no locks).
For a GameText project the worker takes the next Pending entries in OrderIndex order, skipping
duplicates, and packs them into one request of at most `BatchChars = 1500` source characters and
at most 40 entries — one Entry Batch. Context for the batch is the previous batch's Translations
(whole prior scene lines, trimmed by the same `ContextTailBudgetChars`).

Request contract (one system message as usual + user message):

```
<l n="1" who="Gein">This password is too strange and hard to remember.</l>
<l n="2" who="Woman">What's the point of saying the password after you enter the house?!</l>
```

with `<source_original lang="zh">` blocks for the same numbers when the project has a Reference
Language, and the standing rule: translate the numbered lines; answer the same tags in the same
order, one line each; the Reference Text is for names and meaning, not for translating from.

Answer parsing: exact `n`-tag match. Counts disagree, a tag is missing or duplicated, or a tag body
is empty ⇒ the **whole batch fails closed** — nothing is stored, the batch is retried like a failed
link Attempt (`Attempts = 3`), and the reason goes to the Run's `LastError`. The Repair Pass runs
over the batch as one subject when the failure is repairable; structural mismatch is not.

Per-entry after a good batch: checks run against `Sources[SourceLanguage]` (see below), Verdicts
stored per entry, `DraftTranslation` semantics unchanged. A batch of ~30 lines is one Model Draft
event per entry.

## Checks on an entry

`empty_output`, `truncated`, `context_echo`, `not_translated`, `glossary_coverage` and
`translationese` apply unchanged. `length_ratio` and `sentence_count` were deleted from the whole
check set after the first Far Away run: a 41-character line is not a paragraph, the entry-sized
thresholds would have been a second set of numbers nobody reads, and the person reading verdicts
ignored both findings as noise. `not_translated` compares against the Source Language text only. The Glossary block reaches the
prompt through the same `GlossaryFilter` path, matched against the batch's Source Texts; the
Glossary Proposal machinery works on GameText sources too (Candidate Terms over entries).

## The table view (slice 2)

A Project of kind GameText opens `GameText/` instead of `TranslateChain/`. The shape follows
SSE Edit (the Skyrim editor) as the person's reference design:

- **Group tree on the left**: the adapter's `group` label per entry (faraway: the file,
  `bundle|CAB`, the table name) — our answer to Skyrim's form lists. Where the adapter had
  nothing to say, the import file name is the group. Selecting a group filters the table to it;
  the group is also the natural page.
- **A filter on every column**: state, Speaker, verdict (any / needs Review / clean), and a text
  search over Source and Translation.
- **The grid**: `#`, Speaker, Source, Translation, state/verdict mark — a page at a time
  (server-side `skip/take`); 35k rows never reach the browser at once. Duplicate rows are visible
  and fill themselves in place when their representative is translated by the Model.
- **The editor drawer** below the grid, SSE Edit-style: the selected entry's Source Text and
  Translation as two text areas, verdict findings with Excerpts, the Selection Rewrite dialog
  pointed at the entry, translate-one-entry, Dismiss. Typing here is a hand edit: it never
  propagates to duplicates.

## Slices

1. **Backend end-to-end**: `ProjectKind`, `TextEntry`, migration, import (`faraway` adapter,
   reverse, dedup), batch mode of the Run, answer parsing, per-entry checks, export fail-closed.
   Far Away translates through the API with no UI.
2. **Table view**: GameText page, paging, drawer editing, single-entry translate, Rewrite, Run
   controls, review filter.
3. **Polish**: the `entries` contract format and the Glossary's Reference Form are done; the
   Batch Packer has respected group boundaries since slice 1; the entry-sized `length_ratio`/
   `sentence_count` thresholds were dropped instead (see "Checks on an entry").

## Settled after review

- **The Chinese Reference Text has no source yet**: getting it means downloading the game's Chinese
  depot in Steam and teaching the extraction script to merge it into the import JSON by ExternalId.
  That is game-side scripting, deferred; the Reference Language machinery in this spec does not
  change when the data arrives.
- **The `tables/` strings** — achievements, endings, menu labels, keywords, the game's config JSON —
  are a separate GameText Project, not flagged rows of the story one. That is the faraway adapter's
  choice at import time, not a core concept: the core cannot tell UI from dialogue, and splitting
  is what gives each kind its own length limits, context, System Prompt and Review queue.
- **Duplicate rows are visible in the table**, not hidden behind a filter — filling them in front
  of the person is the point.

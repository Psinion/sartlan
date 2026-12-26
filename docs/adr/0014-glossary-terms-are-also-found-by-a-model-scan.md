# Glossary terms are also found by a model scan, kept honest by code

ADR 0008 forbade the model from naming terms — only code finds them — because a model asked «which
terms are in this chunk» answers with common words and renders one name two ways in two chunks. But a
capitalisation/quote finder only sees what those marks happen to flag: it is blind to slang, invented
species, artifacts, the narrator's gender and role, and register, and it carries no gender or
declension advice. So the deterministic finder stays as a **recall floor**, and a new **Extraction
Pass** also scans each ChainLink with the model to nominate terms plus a one-line Note of what they
carry. The scan nominates and never translates; a term it proposes is a Proposed Entry that reaches
neither the prompt nor the checks until a person approves it. Renderings still come from one separate
render pass over the deduplicated list, so a term gets one consistent set of variants.

This does not undo 0008 — it changes who may *nominate* a term, not whether an unverified term can
enter force. The «code checks what the model claims» rule survives in a new form: Reduce drops any
scanned term that does not appear whole-word in the Chain's Source Text, and 0008's approval gate is
untouched. What 0008 forbade — a model's invented terms silently binding the model and the checks —
still cannot happen.

## Considered Options

- **Code finder only (0008 status quo)**: deterministic and testable, but structurally blind to every
  term a capital letter or a quote mark does not mark — exactly the terms a book hides.
- **The model both names and renders per chunk** (the option 0008 rejected): fewer passes, but the same
  term comes back rendered differently from different chunks. Kept split — the scan nominates, one
  render pass renders — so 0008's consistency guarantee stands.
- **Structured fields for gender/kind**: checkable in principle, but ADR 0010 already chose the free-text
  Note for this, and a field nothing reads adds only parsing and noise. Metadata stays one Note line.
- **A separate scan endpoint and background worker**: a long scan could be resumed; but a scan is cheap
  (Thinking off), re-runnable, and accumulates without touching approved entries, so the existing
  synchronous `ProposeGlossaryEntriesCommand` loop over ChainLinks is enough. On a wall-clock deadline
  it stops scanning and still reduces and renders what it gathered (partial save, no scan marker, no
  hard link cap).
- **An external `glossary.override` file**: untouchable decisions live inside the Glossary — an
  `approved` entry is already never overwritten by a scan (0008); a second file would be the second
  source of truth 0005 already refused.

## Consequences

- Scan per ChainLink emits `{term, note}`, Thinking off, a permissive JSON contract; unparseable objects
  dropped. Reduce is pure code (no LLM): normalise, `Merge`, first non-empty Note wins capped to
  `MaxNoteChars = 200`, drop scanned terms not whole-word in the Chain (`TermMatch`), rank by ChainLink
  count. Render stays the unchanged `GlossaryProposalPrompt` line format, with the Note now shown under
  each candidate so renderings agree with gender and declension.
- Snippets for Render come from `SnippetsFor` over the Chain, never from the scan's own windows.
- `GlossaryFilter` gains one second sort key — ChainLink count — so a book-wide character is not pushed
  out of the 30-entry cap by one-off scanned slang. ADR 0007 (never send a term absent from the link)
  is untouched; there is no Chapter entity, core-vs-local is simply «how many ChainLinks mention it».
- UI: proposals get bulk «одобрить все» / «убрать все» and sort by ChainLink count. There is no
  auto-approve — 0008's rule that a machine not grade its own work stands.
- No new columns, no new Translation Checks, no new endpoint or worker: `GlossaryEntry` keeps
  term/renderings/approved/note, the scan reuses the Propose command, and voice/register/wordplay are
  Note advice to the model, not something a check enforces (ADR 0010).

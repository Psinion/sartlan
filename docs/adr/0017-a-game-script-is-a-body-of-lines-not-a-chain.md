# A game script is a body of lines, not a Chain

A game's text arrives as a keyed table — one line per string, each with a stable game-side id, a
speaker and several source texts — and a translated line has to go back to its exact id. A Chain of
~2000-character ChainLinks cannot carry that contract: a person editing a link edits many lines at
once and nobody knows how the Translation falls back apart. Game Text projects therefore store a
**Text Entry** per line as the unit of translation and work, and pack consecutive Pending entries
into an **Entry Batch** only as transport: the model translates a batch as numbered lines and the
answer is split back entry by entry, the whole batch failing closed when the line counts disagree.

## Considered Options

- **One ChainLink per line**: reuses the whole Chain machinery but makes one model request per
  line — ~35 000 requests for one game, and a Context Tail the width of one sentence.
- **ChainLink per block with line numbers inside the text**: zero schema change, but every hand
  edit over a link risks realigning lines; fragile exactly where the person is most active.
- **Keep game translation entirely outside Sartlan** (the far-away-ru way): keeps the extract/inject
  glue, loses the Glossary, the Translation Checks, the Verdicts and the Review queue — the part
  where quality actually lives.

## Consequences

The game-side glue stays outside the service on purpose: extraction from an engine and injection
back (with fonts, CRCs, bundles) is per-game scripting; Sartlan receives entries and returns
entries, keyed by the game's own External Id. Import and Export are the boundary, and Export is
fail-closed — a batch with nothing to write or with ids that do not round-trip writes nothing.

The service never knows what a line *is* — dialogue, menu label, item name. A Text Entry is an
opaque string with a position; whatever meaning exists comes as advice: the adapter's optional
Speaker and group label, and the Project's System Prompt, which is the only thing that tells the
model what kind of text it is translating. Nothing in the core inspects or infers line kinds,
and a format that cannot say them simply says nothing.

A Text Entry carries its own Translation State, Verdict and Model Draft, so the Translation Run
gains a batch mode instead of a second runner, and Translation Checks run per entry against the
**Source Language** text only. A second **Reference Language** (the CJK original of a game localized
through English) may ride into the prompt for disambiguation — names, puns, tone — but nothing is
ever translated from it, and no check reads it. Duplicate Source Texts across entries are one
**Duplicate Entry** group: the model translates the group's representative once and its answer
fills the untouched duplicates in front of the person, while a hand edit belongs to one entry
alone and never propagates — so a repeated line reads identically unless a person deliberately
makes one copy differ.

The design spec is at `docs/specs/0017-game-text.md`.

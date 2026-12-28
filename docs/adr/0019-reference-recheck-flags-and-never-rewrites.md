# Reference Re-check flags finished Translations and never rewrites them

A game's table arrives in Sartlan carrying tens of thousands of human Translations, and the question is
whether they survive against the game's original. **Reference Re-check** is a second mode of the
Translation Run over a Game Text Project: it packs Completed Text Entries into Entry Batches and hands
the model the Source Text, the Reference Text and the finished Translation together, but it may write
only Verdict findings (`reference_mismatch`) — the Translation itself is untouchable, and a flagged
entry is fixed by hand or by re-translating that one entry. Mass rewriting would bury the human work
under fresh model output the person would have to re-review line by line anyway.

## Considered Options

- **Re-translating everything** (importing the table without its human Translations): the human work
  becomes a manual diff outside the service, and the model's mistakes hide among its fixes.
- **A model variant in a side field, awaiting "Apply"**: every entry gets read by the person, even
  the ones with nothing wrong.
- **A pure-code check over the Reference Text**: code cannot see meaning, gender or a name drift.

## Consequences

ADR 0017's claim that the Reference Text is never read by a check is loosened: it is still never a
translation source, but a model pass now reads it. `reference_mismatch` is a Translation Check like
any other — switchable off per Project, its findings carry Excerpts and take part in Review and
Dismissal. An entry remembers that it was re-checked; a Dismissal means "this one has been looked at",
and a hand edit to its Translation puts it back in the queue. A Re-check Run is a kind of
Translation Run and shares its lifecycle: one active Run per Project, a real Stop, a resume after a
restart, one LastError.

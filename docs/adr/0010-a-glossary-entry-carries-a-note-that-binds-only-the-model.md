# A Glossary Entry carries a Note that binds the model only

A term and its allowed renderings cannot say everything a reader needs: «Странник» has to stay
masculine and refuse declension, a title is read as a nickname, an abbreviation is spelled out once and
kept as letters afterwards. That knowledge is prose, not a pair of strings, so a Glossary Entry gained a
**Note** — one line of free text living with the entry (`термин = Странник | Скиталец # он, не
склоняется`, `note` in JSON). It travels into every prompt that shows the Glossary.

The Note is advice to the Model and nothing more. No Translation Check may read it: a check that
understood Russian prose would grade the model's interpretation of the instruction rather than the
instruction itself, and the Verdict would stop being something a reader can trust.

## Considered Options

- **A structured field per kind of constraint** (gender, declinable, case): checkable in principle, but
  the cases run out into syntax and every new one costs a field and a check; the Note costs nothing and
  covers the odd case.
- **Let a check enforce the Note**: that means interpreting free text, which is the model's job, not the
  checker's.
- **Put such advice in the Project's System Prompt**: it is about one term, and a prompt full of
  per-term clauses is a Glossary drawn in the wrong place.

## Consequences

A Note is read, written and rendered by `GlossaryText` on the same line as the entry, truncated to keep
a Glossary a readable block of text, and it survives the round trip through the UI textarea. It does not
participate in matching a term to a link, so an entry whose only interesting content is a Note still has
to be worth sending. Proposed Entries never carry one: a model proposes a rendering, a person decides
what else is true about the term.

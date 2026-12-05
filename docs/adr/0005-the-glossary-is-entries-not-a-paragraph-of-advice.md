# The Glossary is entries, not a paragraph of advice

A Glossary written as advice — «переводи “Wanderer” как “Странник”» buried in a System Prompt — is
something the model may ignore and nothing can notice. Storing terms as entries lets Sartlan do two
things advice never allows: put the term list in front of the model in a fixed shape, and check after
the fact that a term which appeared in the Source Text came back as one of its allowed renderings.
An entry is a term, the set of renderings it may take, and a flag saying a human approved it.

## Considered Options

- **Free text in the System Prompt**: nothing to enforce, and the term list fights for attention with
  the style instructions.
- **One term = one fixed rendering**: simpler, but Russian alternates (Странник/Скиталец, word order,
  case) are exactly where a model needs freedom; a single forced form produces stilted text and a
  check that cries wolf.
- **A separate Glossary table**: proper relational shape, but a Glossary is only ever read whole with
  its Project and edited as text, and a table means a migration, a repository and endpoints for what
  is one text column today.
- **Fuzzy matching of terms** (stems, embeddings): an inflected term is recognized, but a check that
  half-guesses is a check a person stops trusting.

## Consequences

The Glossary stays one column on `Project`, and its content becomes JSON entries; reading still
accepts the old `термин = вариант | вариант` lines, so no data migration is needed and the textarea
keeps the shape a person writes. A term is matched exactly and by whole word, so the term must be
given in a form that actually occurs in the text — inflections are missed and a missed term is simply
not enforced. `glossary_coverage` is a Violation, so a broken term costs one Repair Pass, the only
check that can call a Translation wrong rather than odd. The `Approved` flag is built now even though
every entry a person types is approved: terms a model extracts will be stored as proposals, and only a
person can move them into the prompt and into the checks.

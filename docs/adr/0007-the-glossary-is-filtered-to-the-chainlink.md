# The Glossary is filtered to the ChainLink

A Project's Glossary grows to hundreds of entries over a book, and sending all of them with every
link costs thousands of tokens that describe terms the link does not contain — and an irrelevant
entry is not only expensive, it invites the model to reuse a term where another rendering was meant.
A request therefore carries only the approved entries whose term occurs in that link's Source Text,
at most 30 of them, ranked by how often the term appears in the link and, on equal counts, by the
longer term first.

The two sides are deliberately not equally strict. The prompt uses a generous matcher: whole word,
or the term as the beginning of a longer word — for terms of at least 4 characters, so a two-letter
name does not match half the alphabet. That catches inflected forms (`Wanderer's`, «странника»),
where dropping the entry would silently drop the instruction. `glossary_coverage` stays strict and
demands the exact whole term, so the generosity cannot invent a violation.

## Considered Options

- **Send the whole Glossary**: simplest, and the only version where an inflected term is guaranteed
  to be covered — at a price that grows with the book rather than with the link.
- **Strict filter for both prompt and check**: consistent, but a Slavic or possessive form makes the
  instruction disappear exactly when the model needs it.
- **Stemming**: better recall than a prefix, and a stemmer would have to know both the source and the
  target language; a prefix is wrong rarely enough to be worth no dependency.

## Consequences

Prompt and check use the same normalisation and whole-word search (`PlainText`), so the difference
between them is the prefix rule and nothing else. A term that only ever appears in an inflected form
is still not enforced by the check — writing its forms as separate entries is the documented answer.

# Proposed Glossary Entries bind nobody until a person approves them

> Partially revised by [ADR 0014](0014-glossary-terms-are-also-found-by-a-model-scan.md): the model may
> now also *nominate* Candidate Terms for a person to confirm, not only render terms code found. The
> guardrails that made 0008 safe still hold — a nominated term is dropped unless it appears whole-word
> in the Chain, and nothing binds the model or the checks until a person approves it. The rest of this
> ADR stands.

Writing a Glossary by hand over a whole book is the labour this app exists to remove, but asking the
model «list the terms of this chunk» per chunk returns common words and renders one name two ways in
two chunks. So candidate terms are found **by code** over the Source Text of the whole Chain —
repeated at least twice, one to four words, capitalised away from a sentence start, or quoted;
numbers and dates out, a capital letter right after an opening quote or an em dash is not a name, and
a possessive `'s` is normalised away — capped at roughly 120 by frequency. The model is asked only to
**render** them, in batches of about 40, each candidate carrying one or two short snippets from the
text, with the Project's System Prompt passed as a `<project_instructions>` block inside the user
message rather than in the system role, so the output contract `термин = вариант` stays parseable.

What comes back is stored as a Proposed Entry (`Approved = false`). It reaches neither the prompt nor
the Translation Checks: only a person moves it into force, by «Подтвердить», or removes it. A proposal
whose term already has an approved entry is dropped rather than merged, because widening an approved
entry would silently widen what `glossary_coverage` accepts.

## Considered Options

- **The model names the terms too**: no candidate code at all, but the list is noisy, and the same
  term arrives with different renderings from different chunks.
- **Approve proposals automatically**: turns `glossary_coverage` into a machine grading its own work
  and produces violations the reader cannot trust.
- **A separate column or table for proposals**: the Glossary is one JSON column that already carries
  `approved`; a second place to keep in sync buys nothing.

## Consequences

Candidate rules are deterministic code in `Application/Glossary`, so they are testable without a model
and can be argued about in tests rather than in prompts. Extraction costs `ceil(candidates / 40)`
requests, not one per link. Proposals survive a re-run of extraction: they are stored, deduplicated by
term, and never overwritten under an approved term.

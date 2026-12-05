# The context of a translation is the previous ChainLink

A model translating one ChainLink does not know who is speaking, in which tense or on what
register the previous piece was written, which is where the gender slips and the ты/вы jumps
come from. A translation request now carries the ChainLink before the one being translated —
Source Text and Translation, read-only, in a tagged block the model is told not to translate —
and nothing older. One link back, because the link is already the unit the Chain is built from.

## Considered Options

- **The last 3–5 paragraphs of the previous link**: closer to what a human re-reads, but a
  paragraph is not a concept in this model, so its boundaries would have to be invented and
  recomputed per request.
- **Several links back**: consistency across a whole Chapter then costs a growing prompt for
  every link, and long-range consistency (names, who the narrator is) is a Project matter —
  Glossary and System Prompt — not a prompt-tail matter.
- **Chunk overlap** (`chunkOverlap > 0` in the splitter): overlap mixes source text into the
  previous link's tail and gives the model material to echo back into the Translation.
- **No tail at all, a Project-level style digest**: cheapest, but it cannot fix a gender that
  was only ever established one sentence earlier.

## Consequences

The prompt roughly doubles in size, so the token ceiling and the Context Tail budget become
the same argument: the tail is capped in characters as a Provider setting (default 4000), and
the tail is what gets trimmed first — never the Source Text. The Chain must be ordered by
`OrderIndex`: `GetChainedLinksByProjectHandler` had no `OrderBy`, so the run order followed
whatever SQLite returned. Chain boundaries are cut at paragraph, then sentence level, so a
link never opens mid-sentence. When the previous link has no Translation yet, the request
still goes out with a source-only tail rather than refusing, so one bad link cannot make the
rest of the Chain untranslatable.

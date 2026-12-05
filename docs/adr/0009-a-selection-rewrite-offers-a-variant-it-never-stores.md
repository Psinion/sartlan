# A Selection Rewrite offers a Variant and stores nothing

When a person already knows which sentence is wrong, re-translating the whole ChainLink throws away
every part they were happy with. So they select the stretch in the Translation and ask for it to be
rewritten — optionally saying in which direction. The request still carries what a translation request
carries: the Project's System Prompt, the Context Tail of the previous link, the Glossary filtered to
this link, and both the Source Text and the whole Translation, with the selected stretch wrapped in a
marker tag so the model rewrites only that. Every answer is a **Variant**: the backend stores nothing,
and only «Применить» writes text, through the ordinary hand-edit command.

The backend returns the rewritten fragment together with the Verdict the Translation Checks would give
the composed link, so the person sees what the machine thinks of the variant before accepting it. Up to
three Variants stay in page memory while that link is open, each «Ещё» request being told what it
already produced («так уже есть, нужно иначе»).

## Considered Options

- **Store Variants on the ChainLink**: they would need a lifetime, a UI to clean them and a rule for
  which one is authoritative; a Variant is a thought, not a state of the translation.
- **Send only the selected fragment**: cheaper, and the reason it is refused — gender, address and the
  terms already used in this very link come from the rest of the link, and dropping them reintroduces
  exactly the mismatches the app fights.
- **Generate several Variants in one request**: one answer is one sample; a batched answer has to be
  split again, and the later ones repeat the earlier ones anyway.
- **Apply the edit automatically**: the pass exists because the person distrusts this stretch; writing
  it into the Translation without them choosing removes the whole point.

## Consequences

A Variant never becomes Reattempted, never changes Duration and cannot appear anywhere but in that
dialog; closing it loses the work. Because applying is `UpdateChainLinkHandler`, the Verdict of an
applied Variant is recomputed by the checks and IsReviewed resets — the checks never trust the Verdict
the rewrite endpoint already computed. The selection length is capped (about 1500 characters): a person
who selects a whole link should re-translate it instead.

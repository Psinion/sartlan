# A blind Editing Pass rewrites the Translation

A translation that passes every check can still read like a translation: «он покачал своей
головой», heavy participial clauses, pronouns that Russian prose does not need. Those flaws are
invisible to code, so a second request — an Editing Pass — rewrites the finished Translation as
Russian. It is deliberately **blind**: it never sees the Source Text, because seeing it restores the
pressure that produced the calque in the first place. It sees the Translation, the previous link's
Translation and the Glossary renderings already present in the text.

The edited text replaces the Translation, and the Translation Checks run over it as over any other
answer: a Violation throws the edit away and keeps the model's Translation, and if that Translation
was itself valid nothing is written to the Verdict — the editor's failure is not the text's finding.
The Editing Pass gets one call, Thinking off, the Provider's Temperature, and its time counts in
Duration.

## Considered Options

- **Show the original «for reference»**: the editor then re-translates instead of re-editing, which
  is the failure the whole pass exists to avoid.
- **Keep both texts and let a person pick**: doubles the stored state and turns Review into a diff
  comparison; a discarded edit is discarded whole, not compared line by line.
- **Give the editor a Repair Pass when its edit fails a check**: a blind editor given the same
  instruction repeats the same damage and costs another request.
- **Run it as a separate stage over the Chain**: a second loop, a second Duration and a second Verdict
  for the same link; it lives inside the same translate command instead.

## Consequences

Every translated link costs two model calls, so the pass is a per-Project switch (`UsesEditingPass`)
and defaults to off. A hand-edited Translation is never edited by the model — `UpdateChainLinkHandler`
does not run the pass. Because the next link reads the previous link's Translation as its Context
Tail, the smoother prose propagates along the Chain on its own. The link's Verdict may also change
after the pass, since the checks see the edited text.

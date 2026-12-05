# A Verdict finding quotes the stretch of Translation it points at

«Конец предыдущего звена повторён в переводе» is useless in a 2000-character link: the reader has to
hunt for the sentence, and hunting is the manual work these checks were meant to remove. So a finding
now carries **Excerpts** — up to three stretches quoted verbatim from the Translation, each cut to about
120 characters at a word boundary — and Review turns one into a click that puts the caret on that place
in the Translation. The Repair Pass quotes them too, so the model is told which of its own sentences to
fix instead of guessing.

Excerpts point only at the Translation. The reader edits the Translation, and a check that explains
itself with the Source Text would be quoting text nobody is looking at. `glossary_coverage` carries none:
the term it complains about is, by definition, absent from the Translation, so its terms stay in the
message where they are named.

## Considered Options

- **Character offsets**: exact and cheap to render, but they break the moment the Translation is edited
  or a link is reordered, and a Verdict outlives neither; a quote can be found again.
- **An excerpt on every check**: some checks are about a property of the whole link — length, sentence
  count, whether anything arrived at all — and a quote from them is noise.
- **Storing excerpts as separate editable anchors**: they are a by-product of a Verdict, regenerated
  whenever the Translation changes, and an anchor a person could edit would drift from the finding.

## Consequences

Excerpts are stored in the Verdict JSON, so an old Verdict simply has an empty list; the UI shows a
finding without a quote exactly as before. A quote is not a location — it is searched for in the current
Translation, and a Translation edited after the Verdict was written may have made it unfindable, which
is the same thing the Verdict itself already means.

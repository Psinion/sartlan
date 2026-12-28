# Sartlan

Translating long texts with a local LLM: the reader's material is broken into a
chain of translatable pieces, each piece is translated once, and the whole chain
belongs to one Project that carries the translation instructions.

A Game Text Project holds a game's lines instead of a running text: every line is a
Text Entry that travels to the model in a batch with its neighbours but is stored,
checked, reviewed and returned to the game one line at a time.

## Language

**Project**:
A single body of work being translated, together with its translation instructions.
_Avoid_: Document, Book, Session

**System Prompt**:
The standing instruction a Project gives the model about how it should translate.
_Avoid_: Style, Persona

**Glossary**:
A Project's list of terms and their fixed renderings; it constrains how terms may be translated.
_Avoid_: Dictionary, Terms list

**Glossary Entry**:
One term of a Glossary together with the renderings that term is allowed to take; an approved entry binds the model and the Translation Checks, a Proposed Entry binds nobody.
_Avoid_: Term pair, Dictionary line, Rule

**Glossary Note**:
One line of free text attached to a Glossary Entry, saying what the renderings cannot say; it binds the Model and no Translation Check.

**Reference Form**:
The way a Glossary Entry's term reads in the Project's Reference Language — the Chinese name behind a Romanized one; it travels into the prompt beside the term, binds the Model and no Translation Check.
_Avoid_: Comment, Hint, Explanation

**Proposed Entry**:
A Glossary Entry a model suggested and no person has approved yet; it is stored and shown, but reaches neither the prompt nor the Translation Checks.
_Avoid_: Draft term, Suggestion, Auto term

**Candidate Term**:
A stretch of Source Text worth locking as a term, found either deterministically by code or nominated by an Extraction Pass and verified to occur in the Chain, before a model is asked to render it.
_Avoid_: Keyword, Phrase, Extracted term

**Extraction Pass**:
A pass over a Project's Chain that gathers Candidate Terms and their proposed renderings for a person to confirm; it never changes an Approved Entry and binds nobody until confirmed.
_Avoid_: Scan (as a noun for the pass), Auto-glossary, Term extraction

**Chain**:
The whole ordered sequence of ChainLinks of one Project — the text as it is being translated.
_Avoid_: Sequence, List, History

**ChainLink**:
One piece of a Chain: a stretch of source text paired with its translation, at a fixed position.
_Avoid_: Chunk, Segment, Paragraph, Piece

**Source Text**:
The untranslated text of a ChainLink or a Text Entry; for a Game Text Project, always in the Source Language.
_Avoid_: Original (used in code, but it collides with "untranslated" and "first version")

**Translation**:
The translated text of a ChainLink or a Text Entry; empty until that link or entry has been translated.
_Avoid_: Result, Answer

**Translation State**:
Where a ChainLink or a Text Entry stands: Pending, Translating, Completed.
_Avoid_: Status (as a bare noun — say Translation State)

**Translation Run**:
One continuous pass of Translation over a Project's Chain, kept going by the system itself — it does not stop when the person closes the page, when the model server goes away, or when the server restarts; it ends when the Chain has no link left to translate or the person stops it. A Project has at most one active Translation Run.
_Avoid_: Batch translation (in code), Background job, Session, Auto-translate

**Context Tail**:
The ChainLink that precedes the one being translated, carried into the request only so that gender, names, tense and style stay consistent; it is never itself translated.
_Avoid_: Chunk, History, Overlap, Memory

**Register**:
The level of address — ты or вы — that a Translation must hold steady across a Chain.
_Avoid_: Tone, Politeness, Style

**Translation Check**:
A mechanical test of one ChainLink's Translation against its Source Text, its Context Tail and the Project's Glossary.
_Avoid_: Validator, Validation, Assertion, Lint

**Switched-Off Check**:
A Translation Check that a Project has turned off by its Code; its findings stop being written, and the Verdicts already stored keep whatever they found.
_Avoid_: Disabled validator, Suppressed error, Ignored warning

**Verdict**:
What the Translation Checks found on one ChainLink or Text Entry; empty when they found nothing.
_Avoid_: Status, Error, Score, Warning

**Excerpt**:
A stretch of Translation quoted verbatim by a Verdict finding, so a reader knows where to look; it points only at the Translation and dies with it.
_Avoid_: Snippet (used for a Candidate Term's surroundings), Quote, Location, Offset

**Review**:
The human pass over the ChainLinks whose Verdict is not empty or which are Reattempted.
_Avoid_: Proofreading, Manual fix, Copy-editing

**Dismissed Verdict**:
A Verdict someone has looked at and accepted, so the ChainLink leaves Review while its Translation stays unchanged.
_Avoid_: Ignored finding, Skipped, Resolved

**Attempt**:
One request to the model server for one ChainLink; a failed Attempt is repeated with the identical request.
_Avoid_: Retry (as a thing stored on a link), Try

**Repair Pass**:
The single Attempt that follows a failed Translation Check: it carries a complaint about what was wrong and may run with different model parameters.
_Avoid_: Retry, Regeneration, Recheck

**Editing Pass**:
The second request over one ChainLink: it rereads the Translation as Russian and takes the translationese out of it without ever seeing the Source Text. A Project opting in only permits it — it runs when a Translation Check finds a Watched Construction in the Translation; its result replaces the Translation unless the Translation Checks reject it.
_Avoid_: Polishing, Post-editing, Proofreader, Rewrite on its own (say Selection Rewrite)

**Watched Construction**:
One entry of the Translationese Watchlist: a fixed turn of Russian — канцелярит or a calque — that a Translation Check flags wherever a Translation shows it, carrying the one line of fix a Editing Pass is told.
_Avoid_: Stop phrase, Blacklist entry, Bad word

**Translationese Watchlist**:
The one app-wide list of Watched Constructions; it belongs to no Project because it describes habits of Russian rather than of a book or a Model, grows and shrinks only by a person's decision, and reaches no prompt.
_Avoid_: Stop list, Lint config, Style dictionary

**Candidate**:
A stretch of Model Draft Russian that a person deleted from their own edits again and again across books, counted by code and offered for judgement; it binds nothing and is stored nowhere until it becomes a Watched Construction.
_Avoid_: Auto-entry, Suggestion, Rule from diffs

**Model Draft**:
The Translation of a translated ChainLink as the Model last produced it, kept when a person edits over it; shown nowhere, it is what the Model's habits are measured against.
_Avoid_: Draft (bare — for Glossary terms say Proposed Entry), Backup, Old translation

**Selection Rewrite**:
A request to rewrite one selected stretch of a Translation, the whole ChainLink staying visible to the Model as context; it is asked for by a person, never by the pipeline.
_Avoid_: Editing Pass, Local translation, Patch

**Variant**:
What a Selection Rewrite answers with: a candidate replacement for the selected stretch, kept only while the person is choosing and becoming a Translation only when they apply it.
_Avoid_: Candidate (that is a Glossary term), Draft, Suggestion, Diff

**Reattempted**:
A ChainLink whose Translation was produced by a Repair Pass; it belongs in Review even when its Verdict is empty. Repeating a request that never reached the server does not make a ChainLink Reattempted.
_Avoid_: Retried, Flaky, Problem link

**Duration**:
How long translating one ChainLink took, counting every Attempt including an Editing Pass and excluding any Selection Rewrite; it exists only while that ChainLink has a Translation.
_Avoid_: Latency, Speed, Time spent

**Game Text**:
A Project whose material is a game's separate lines rather than a running text; every line keeps the game's own key, so a finished Translation returns to exactly the place it came from.
_Avoid_: Localization patch, String table, Mod

**Text Entry**:
One line of a Game Text: its Source Texts, its Translation and its place in the game's reading order, under the game's own key.
_Avoid_: Row, String, Cell

**Entry Batch**:
A run of Text Entries — to translate or to re-check — sent to the model as one request; transport, never the unit of work — a batch that cannot be read back as the same entries in the same order is worth nothing.
_Avoid_: Chunk, ChainLink, Group

**Duplicate Entry**:
A Text Entry whose Source Text repeats another entry's; the Model Translation of that other entry fills it as it is translated, but a hand edit of any entry belongs to that entry alone.
_Avoid_: Copy (as a stored thing), Repeater, Alias

**Speaker**:
The voice the game gives a Text Entry; it tells the model who is talking and is never itself translated.
_Avoid_: Author, Character (the name is a label, not the person)

**Source Language**:
The language a Project translates from; the Glossary, the repeated-line collapsing and every Translation Check read only this one.
_Avoid_: Original language (that is the Reference Language)

**Reference Language**:
The language a game was first written in when the Project translates from another; its text comes to the model to settle names, wordplay and tone, but nothing is ever translated from it, and only the Reference Re-check reads it.
_Avoid_: Original language as the translation source, Native language

**Reference Text**:
A Text Entry written in the Reference Language, carried beside the Source Text for disambiguation.
_Avoid_: Backtranslation, Second source

**Reference Re-check**:
A Translation Run mode that reads finished Translations against the Reference Text and writes Verdict findings only — never a new Translation, and once per Text Entry until its Translation changes.
_Avoid_: Re-translation, Audit, Verification pass

**Provider**:
A model server the app can translate with (llama.cpp, LM Studio), together with the address, Model and model parameters the app has stored for it.
_Avoid_: Backend, Client, Integration

**Current Provider**:
The single Provider translations go through; setting one makes the others idle, not disabled.
_Avoid_: Active profile, Default server

**Model**:
The weights a Provider serves. A Provider may offer several and one of them is picked per Provider; an unpicked Model means "whatever the server currently has loaded".
_Avoid_: Engine, Brain, Version

**Model Parameters**:
How a Provider tells its Model to sample an answer — Temperature, Top K, Top P, Min P, Repeat penalty, Max tokens, Thinking. An unset one is not sent, leaving the server's own value; Thinking is always answered.
_Avoid_: Settings, Config, Hyperparameters, Sampling (as a noun for the stored values)

**Max Tokens**:
The Model Parameter that caps how many tokens a server may generate for one answer; only llama.cpp reads it. The same figure also stands in for the Model server's context window when the app estimates a safe batch size — an estimate, never the window itself.
_Avoid_: Context window, Response limit_

**Service Update**:
A deployed Sartlan build replaced by a newer one from GitVerse — compared over git in a check container, started by the person, carried out by a one-shot updater container, because a service cannot rebuild the image it runs from.
_Avoid_: Deploy (as the page action), Auto-update, Self-restart

# Sartlan

Translating long texts with a local LLM: the reader's material is broken into a
chain of translatable pieces, each piece is translated once, and the whole chain
belongs to one Project that carries the translation instructions.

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
One term of a Glossary together with the renderings that term is allowed to take.
_Avoid_: Term pair, Dictionary line, Rule

**Chain**:
The whole ordered sequence of ChainLinks of one Project — the text as it is being translated.
_Avoid_: Sequence, List, History

**ChainLink**:
One piece of a Chain: a stretch of source text paired with its translation, at a fixed position.
_Avoid_: Chunk, Segment, Paragraph, Piece

**Source Text**:
The untranslated text of a ChainLink.
_Avoid_: Original (used in code, but it collides with "untranslated" and "first version")

**Translation**:
The translated text of a ChainLink; empty until that link has been translated.
_Avoid_: Result, Answer

**Translation State**:
Where a ChainLink stands: Pending, Translating, Completed.
_Avoid_: Status (as a bare noun — say Translation State)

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
What the Translation Checks found on one ChainLink; empty when they found nothing.
_Avoid_: Status, Error, Score, Warning

**Review**:
The human pass over the ChainLinks whose Verdict is not empty.
_Avoid_: Proofreading, Editing, Manual fix

**Dismissed Verdict**:
A Verdict someone has looked at and accepted, so the ChainLink leaves Review while its Translation stays unchanged.
_Avoid_: Ignored finding, Skipped, Resolved

**Attempt**:
One request to the model server for one ChainLink; a failed Attempt is repeated with the identical request.
_Avoid_: Retry (as a thing stored on a link), Try

**Repair Pass**:
The single Attempt that follows a failed Translation Check: it carries a complaint about what was wrong and may run with different model parameters.
_Avoid_: Retry, Regeneration, Recheck

**Duration**:
How long translating one ChainLink took, counting every Attempt; it exists only while that ChainLink has a Translation.
_Avoid_: Latency, Speed, Time spent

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

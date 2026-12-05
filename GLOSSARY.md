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
Where a ChainLink stands: Pending, Translating, Completed, Error.
_Avoid_: Status (as a bare noun — say Translation State)

**Provider**:
A model server the app can translate with (llama.cpp, LM Studio, CoboldCpp), together with the address and Model the app has stored for it.
_Avoid_: Backend, Client, Integration

**Current Provider**:
The single Provider translations go through; setting one makes the others idle, not disabled.
_Avoid_: Active profile, Default server

**Model**:
The weights a Provider serves. A Provider may offer several and one of them is picked per Provider; an unpicked Model means "whatever the server currently has loaded".
_Avoid_: Engine, Brain, Version

# Game Text import contract (`format=entries`)

The contract a game-extraction script (or the agent writing one) aims at: the lines of a game as
Sartlan stores them, with no game shape around them. The page shows the same contract under the
«Контракт» button on a Game Text project, with a copyable example.

## Import

```
POST /api/projects/{id}/gametext/import?format=entries
Content-Type: application/json

<the raw contract file as the body — not a JSON-wrapped copy of it>
```

The file:

```json
{
  "entries": [
    {
      "externalId": "ch1|0001",
      "group": "chapter1",
      "speaker": "Gein",
      "sources": {
        "en": "This password is too strange and hard to remember.",
        "zh": "这个密码太奇怪了，很难记住。"
      },
      "translation": "Пароль слишком странный — не запомнить."
    }
  ]
}
```

- **`entries`** — in reading order. The service never reverses or sorts this format; the order in
  the file is the order of the table. (`faraway` is the one format that reverses, because that
  game is read bottom up.)
- **`externalId`** — required, unique in the file. It is how a re-import finds a line again and
  keeps its Translation, Verdict and state. A row without it is skipped.
- **`sources`** — `{ language: text }`, at least one non-empty text. The language keys are free
  (`en`, `zh`, …); the project picks its Source Language, the others ride along as Reference Texts
  for the model. A row with no source text is skipped.
- **`group`, `speaker`** — optional labels (scene/file, who speaks). The core never reads their
  meaning; a batch never crosses a `group` boundary when it can.
- **`translation`** — optional. A line that already has a translation comes in as Completed with
  this text.

## Export

```
GET /api/projects/{id}/gametext/export?format=entries
```

Answers the same shape in the same reading order, every entry's stored Translation in
`translation`. Export is fail-closed: a pre-check first (nothing is written if it fails). Lines
whose Translation is empty or equals their Source Text come back as *candidates*, not failures.

## Merge semantics (same for every format)

- An existing `externalId` keeps its Translation/Verdict/state; re-extract updates `sources` only,
  and a Completed line whose source changed is marked stale for review.
- Duplicate texts inside one group collapse to a representative; the Model Translation fills the
  duplicates when it lands, a hand edit never propagates.
- The import result reports `added / updated / duplicates / stale`.

## Notes for an extraction agent

- One Game Text Project per game **kind**: dialogue and UI strings (menus, achievements, config
  labels) are separate Projects, not flagged rows of one — each kind gets its own System Prompt,
  thresholds and review queue.
- Emit `group` where the game says anything (file, bundle, table name); it is the scene unit the
  batch respects and the table filters by.
- Offer every language the game carries under its key in `sources`; a Chinese/other Reference Text
  helps the model with names even when the translating happens from another language.

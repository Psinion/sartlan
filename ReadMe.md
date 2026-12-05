# Sartlan

Desktop app for translating long texts with a local LLM. It splits a text into an
ordered chain of links, translates each link through a local model server
(llama.cpp, LM Studio), and keeps everything — including the provider
settings — in a local SQLite database.

The UI runs in a PhotinoX window: a Vue 3 SPA on top of a local ASP.NET Core API.

## Development

Frontend (Vite dev server, `:5173`) — run from `Sartlan/Sartlan.View/SartlanVue`:

```bash
npm install --legacy-peer-deps
npm run dev
```

Backend — run from `Sartlan/`:

```bash
dotnet build
dotnet run --project Sartlan.View
```

In DEBUG the Photino window loads `http://localhost:5173`, so the Vite dev server has
to be running; the API itself listens on `http://localhost:5000` and is browsable at
`http://localhost:5000/swagger`. The database is created and migrated on startup at
`Sartlan/Sartlan.View/data/sartlan.db`.

Tests:

```bash
dotnet test          # in Sartlan/ — Sartlan.Tests (xunit v3)
npm run test:unit    # in Sartlan/Sartlan.View/SartlanVue — Vitest
```

## Project settings

A Project carries its own *Промпт* and *Глоссарий*. The Glossary is one term per line — `термин =
вариант`, and several allowed renderings separated by `|`:

```text
Wanderer = Странник | Скиталец
```

The lines are parsed as you edit them and the ones that do not read as a term are shown in red; they
are not saved. A term you save this way is enforced: a link that mentions it has to bring it back as
one of the allowed renderings, otherwise the `glossary_coverage` check flags the link and it gets one
Repair Pass. Matching is exact and by whole word, so an inflected form of a term is not recognized —
give the term in the form it appears in the text.

Under those fields, *Проверки перевода* lists the mechanical checks Sartlan runs over every finished
translation. Switch off the ones that bother you; a switch affects the translations made after it, it
never rewrites the findings already stored. A link whose checks found something is marked `!` and
counted under *На проверке* in the chain header — open the link to read the findings, and either fix
the text or press *Снять с проверки* to accept it as it stands. Dismissing keeps the findings on the
link; it only says a person has read them.

### Only the terms a link needs

A request is not shown your whole Glossary: it carries the entries its own link actually mentions, at
most 30 of them, the most mentioned first. A term counts there even when it stands at the beginning of
a longer word, so an inflected form still brings its entry along. The `glossary_coverage` check stays
exact, so it never flags a term the text merely resembles.

### Proposed terms

*Предложить термины* under the Glossary looks for the terms your text keeps repeating — a name that
comes back, a phrase the author marked with quotes — and asks the model only how each of them should
read in the translation. Code decides which terms are candidates; the model is never asked to invent
them. What comes back is listed under the Glossary as *Предложенные термины*: *Подтвердить* moves one
up into the lines you edit (correct it there before saving), *Убрать* drops it. Nothing a proposal
says affects a translation or a check until you confirm it, and a proposal for a term you already
agree to never overwrites your own rendering. Decisions are stored when you press *Сохранить*.

### Editing pass

*Проходы перевода → Слепой редактор* adds one more request to every link: the model rereads the
finished Russian and fixes gender, jumps between ты and вы, repeated words and calques — without ever
seeing the source, because a model shown both starts re-translating and loses the terms it had right.
Only the previous link's translation and your approved terms travel with it, and Thinking is off. The
same Translation Checks then read the edit: if they find a violation in it, the edit is thrown away and
the link keeps the translation it had. It is off by default, because it doubles what a link costs. A
link whose translation came out of a Repair Pass is marked *переведено не с первой попытки* and goes
into Review even when the checks find nothing left in it.

## Model server

Translation runs against a model server you start yourself. Pick it in
*Settings → API Provider* and give Sartlan the **root** of the server — no `/v1`,
no trailing slash:

| Provider  | Server                                     | Root URL                |
| --------- | ------------------------------------------ | ----------------------- |
| llama.cpp | `llama-server -m model.gguf --port 8080`   | `http://localhost:8080` |
| LM Studio | built-in local server                      | `http://localhost:1234` |

Start the server yourself; Sartlan reaches it from the API process, so nothing on the
model server has to allow the browser origin — no CORS setup.

llama.cpp and LM Studio also report the models they serve, and *Settings* offers them
in a **Model** list ("Update models" re-reads it). Leaving *Server default model*
selected sends whatever the server currently has loaded.

A translation can run for a long time: the API waits up to `Llm:RequestTimeout` in
`Sartlan/Sartlan.View/appsettings.json` (default `00:10:00`).

### Model parameters

*Settings* stores the sampler per provider — Temperature, Top K, Top P, Min P, Repeat
penalty, Max tokens and Thinking. An empty field is not sent at all, so the server default
stays in force; Thinking is always sent, and empty means off. llama.cpp receives Thinking as
`chat_template_kwargs: {"enable_thinking": …}`, which is what the chat template of a reasoning
model reads; LM Studio gets its own `enable_thinking` and never a `max_tokens`, because there
it truncates translations.

### Context tail

Every request also carries the link that stands before the one being translated — its source and
its finished translation — in a `<context_previous>` block, and tells the model not to translate
that block, only to match the gender, names, tense and the ты/вы it already uses. *Context tail,
chars* in *Settings* caps how much of it is sent (default 4000; `0` switches the tail off).
The tail is what gets cut when the window is tight, never the text being translated. Links are cut
at paragraph and sentence boundaries, so a link is usually shorter than 2000 characters and almost
never starts mid-sentence.

### Retries and stopping

One link is one request from the API, and Sartlan repeats it up to three times when the server never
answered it — was not reachable, was too slow, or answered with nothing. Then the checks run, and a
finding the model can fix earns one Repair Pass. A link that still fails goes back to *Pending*: there
is no error state to clean up, and the run stops with a toast saying why. **Остановить** stops a run —
the request in flight is aborted and the link returns to *Pending* — and starting the app again clears
any link left *Translating*.

The chain header shows how long the whole Chain took and the average per link; a link's *Duration*
counts every Attempt that produced its translation, so a repeated or repaired link costs more than a
lucky one.

### Launching llama.cpp

The app cannot raise the ceiling the server was started with, so start `llama-server` with
room for a link plus its context tail:

```bash
llama-server -m model.gguf --port 8080 \
  -c 16384 \            # context window: source text + Context tail + answer
  --n_predict 4096 \    # hard token ceiling per request, >= Max tokens in Settings
  --reasoning auto      # keep thinking available so the Thinking switch has something to switch
```

For thinking models add `--reasoning-budget <tokens>` to cap the chain of thought and
`--reasoning-format deepseek` to get it in a separate field instead of inside the answer. A
request that hits the ceiling comes back truncated, and Sartlan reports it rather than storing
half a sentence — raise `-c`/`--n_predict` or turn Thinking off in *Settings*.

## Production build

```bash
# in Sartlan/Sartlan.View/SartlanVue
npm run build
# copy Sartlan/Sartlan.View/SartlanVue/dist/* into Sartlan/Sartlan.View/wwwroot
dotnet build -c Release   # in Sartlan/
```

In release the UI is served by `PhotinoServer` from the embedded `Resources` folder.

## Docs

- [AGENTS.md](./AGENTS.md) — stack, layout, architecture, conventions, commands.
- [GLOSSARY.md](./GLOSSARY.md) — the domain language: Project, Chain, ChainLink, Provider, Model.
- [docs/adr/0001](./docs/adr/0001-model-servers-are-called-from-the-backend.md) — why the backend, not the browser, talks to the model server.
- [docs/adr/0002](./docs/adr/0002-a-chain-link-never-stays-in-an-error-state.md) — why a failed ChainLink returns to Pending.
- [docs/adr/0003](./docs/adr/0003-the-context-of-a-translation-is-the-previous-chainlink.md) — why the Context Tail is one link, not a window.
- [docs/adr/0004](./docs/adr/0004-two-model-server-dialects-and-the-provider-owns-the-model-parameters.md) — why there are two dialects and the Provider owns the model parameters.
- [docs/adr/0005](./docs/adr/0005-the-glossary-is-entries-not-a-paragraph-of-advice.md) — why the Glossary is entries with allowed renderings, not advice.

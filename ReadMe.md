# Sartlan

Desktop app for translating long texts with a local LLM. It splits a text into an
ordered chain of links, translates each link through a local model server
(llama.cpp, LM Studio, CoboldCpp), and keeps everything — including the provider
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

## Model server

Translation runs against a model server you start yourself. Pick it in
*Settings → API Provider* and give Sartlan the **root** of the server — no `/v1`,
no trailing slash:

| Provider    | Server                                     | Root URL                |
| ----------- | ------------------------------------------ | ----------------------- |
| llama.cpp   | `llama-server -m model.gguf --port 8080`   | `http://localhost:8080` |
| LM Studio   | built-in local server                      | `http://localhost:1234` |
| CoboldCPP   | built-in API                               | `http://localhost:8000` |

Start the server yourself; Sartlan reaches it from the API process, so nothing on the
model server has to allow the browser origin — no CORS setup.

llama.cpp and LM Studio also report the models they serve, and *Settings* offers them
in a **Model** list ("Update models" re-reads it). Leaving *Server default model*
selected sends whatever the server currently has loaded.

A translation can run for a long time: the API waits up to `Llm:RequestTimeout` in
`Sartlan/Sartlan.View/appsettings.json` (default `00:10:00`).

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

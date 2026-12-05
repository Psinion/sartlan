# Sartlan

Desktop app for translating long texts with a local LLM. It splits a text into an
ordered chain of links, translates each link through a local model endpoint
(LM Studio, CoboldCpp), and keeps everything in a local SQLite database.

The UI runs in a PhotinoX window: a Vue 3 SPA on top of a local ASP.NET Core API.

## Development

Frontend (Vite dev server, `:5173`) — run from `Sartlan/Sartlan.View/SartlanVue`:

```bash
npm install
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
- [GLOSSARY.md](./GLOSSARY.md) — the domain language: Project, Chain, ChainLink.

# AGENTS.md

## Tech Stack

Frontend: Vue 3, TypeScript, SCSS, Pinia, vue-i18n, Vite
Backend: .NET 10, C#, ASP.NET Core (controllers), EF Core + SQLite, LangChain (text splitting only)
Deploy: one Docker container on the home server (`compose.yaml`); the browser is the only client

## What this project is

Sartlan is a self-hosted web app for translating long texts with a local LLM — one ASP.NET
Core process serves the SPA, the API and the Translation Runs (see `docs/adr/0012`).
A Project carries the source material plus translation instructions (`SystemPrompt`,
`Glossary`). Its text is split into an ordered **chain** of ChainLinks (~2000 chars
each); translating one link is one request to the backend, which talks to the model
server of the **current Provider** (llama.cpp, LM Studio).

The .NET side owns data, commands, validation **and** the model-server clients: the
frontend never opens a connection to a model server (see `docs/adr/0001`).

## Layout

- `AGENTS.md`, `ReadMe.md`, `GLOSSARY.md` — entry docs (note: `ReadMe.md`, capital M).
- `docs/adr/` — architecture decisions.
- `Dockerfile`, `compose.yaml`, `.dockerignore` — self-hosting: multi-stage image (Vite build → `wwwroot` → `dotnet publish`), the SQLite database in a `./data` bind mount, `host.docker.internal` reaches a model server on the same machine.
- `Sartlan/` — the .NET solution root (`Sartlan.sln`; solution folders: **Core** = Domain + Application, **Infrastructure** = Data.EF.Access + Llm.Access, **Presentation** = View).
  - `Sartlan.Domain/` — entities and enums, no dependencies.
    - `Entities/Projects/` — `Project`, `ChainLink`, `TranslationRun`; `Entities/Providers/` — `Provider`, `ModelParameters`
    - `Enums/` — `ChainLinkStatus`, `TranslationRunStatus`, `LlmProviderType`
  - `Sartlan.Application/` — contracts and application model, depends on Domain only.
    - `Data/` — `ICommand`, `IQuery`, handler interfaces, `IHandlerFactory`, `IUnitOfWork`, repository interfaces; `Data/Providers/` — `ILLMClient`, `ILLMClientFactory`, `LlmCompletionRequest`
    - `Modules/Projects/` and `Modules/Providers/` — `Commands/`, `Queries/` and their `Handlers/` interfaces
    - `DTOs/`, `Mappings/` (hand-written), `QueryObjects/`, `OperationResults/`, `Prompting/`, `Glossary/`, `Validation/`, `Validation/`
  - `Sartlan.Data.EF.Access/` — EF Core implementation: `Contexts/MainDbContext`, `Migrations/`, `Repositories/`, and **all** command/query handlers under `Handlers/Projects/` and `Handlers/Providers/`.
  - `Sartlan.Llm.Access/` — HTTP clients for the model servers: `OpenAiCompatibleClient` (the only dialect left), `LlmClientFactory`, `ServerRoot`.
  - `Sartlan.Tests/` — xunit v3 tests (model-server clients, factory).
  - `Sartlan.View/` — the executable: one ASP.NET Core process serving the built SPA and the API; composition root.
    - `Controllers/` — `ProjectsController`, `ChainLinksController`, `ProvidersController`
    - `StartupConfiguration/` — `Startup.cs`, `ServicesExtensions.cs` (all DI lives here)
    - `Factories/HandlerFactory.cs`, `Extensions/Migration.cs`, `Workers/TranslationRunWorker.cs` (drives Translation Runs server-side)
    - `wwwroot/` — the built SPA (the Dockerfile copies the Vite `dist` in here)
    - `data/sartlan.db` — dev SQLite database
    - `SartlanVue/` — the Vue 3 SPA (`src/modules/main`, `src/shared`, `src/layouts`, `src/locales`)
- Frontend tests are colocated Vitest specs; backend tests live in `Sartlan.Tests`.

## Architecture

- **Domain ← Application ← Data.EF.Access**; `Sartlan.View` is the composition root and the only place that knows every layer.
- **Hand-rolled CQRS**: controller → `IHandlerFactory.GetHandler<THandler>()` → `Handle(command or query)`. Application declares the handler interface, `Sartlan.Data.EF.Access` implements it.
- **Handlers return `OperationResult<T>`**; controllers translate `ErrorType` into an HTTP status code.
- **DTO ↔ entity mapping is manual** (`Application/Mappings`), no AutoMapper.
- **Two features: Projects and Providers.** ChainLink endpoints live in `ChainLinksController`, Project endpoints in `ProjectsController`, provider settings in `ProvidersController`.
- **Text splitting** is `LangChain`'s `RecursiveCharacterTextSplitter` inside `DivideTextToChainLinksHandler`: chunk 2000 is a target, not a cut — separators go paragraph → line → sentence end → clause → word → character, and only text with neither paragraphs nor sentences is cut mid-word. Overlap stays 0 (the Context Tail replaces it). Re-dividing deletes the project's existing links.
- **Model servers are backend-only** (`Sartlan.Llm.Access`, wired by `ServicesExtensions.AddLlmClients()`): `ILLMClient` is declared in Application and `OpenAiCompatibleClient` implements it for both remaining kinds (`/v1/chat/completions`, `/v1/models`); `LlmClientFactory` picks a client by `LlmProviderType`.
- **Provider settings live in the database** (`Provider` row per `LlmProviderType`, exactly one flagged `IsCurrent`). Endpoints: `GET api/providers`, `PUT api/providers/{type}`, `PUT api/providers/{type}/current`, `GET api/providers/{type}/models?apiUrl=`. The frontend holds no model-server code at all.
- **A saved `ApiUrl` is the server root** (`http://localhost:8080`), never a path; `ServerRoot.ToRoot` trims a trailing slash and a legacy `/v1` suffix, the clients append `/v1/...` or `/api/v1/...` themselves.
- **The chosen model is a per-provider setting** (`Provider.Model`); empty means "whatever the server has loaded", resolved from `/v1/models` at call time. `SettingsDialog/ModelPicker` asks the backend for the list and passes a URL that has not been saved yet.
- **The model parameters are Provider columns** (`Temperature`, `TopK`, `TopP`, `MinP`, `RepeatPenalty`, `MaxTokens`, `Thinking`, `ContextTailBudgetChars`), read back as the `ModelParameters` record and handed to the client — there are no sampling constants in the handlers. An empty setting is **not sent at all**, so the server keeps its own default; `Thinking` is the exception and is always sent (`false` when unset) because chat templates read a missing flag as off. `max_tokens`, `top_k`, `min_p`, `repeat_penalty` and `chat_template_kwargs` go to llama.cpp only — LM Studio truncates translations when `max_tokens` is set and takes `enable_thinking` as a body field.
- **Translating one link is one command**: `POST api/chainLinks/{chainLinkId}/translate` → `TranslateChainLinkHandler` marks the link `Translating`, sends one request built once (up to `Attempts = 3` times when it never got an answer — see `CompletionFailure.IsRetryable`), then stores `Completed` with `CleanTranslation`, a `Duration` that sums every Attempt and a `Verdict`. **There is no `Error` state**: a link that gives up goes back to `Pending` keeping the Translation it already had, and the reason lives only in the error the caller toasts. `ResetInterruptedTranslations()` in `Program.cs` puts every non-`Completed` link back to `Pending` on startup.
- **Stopping a run is real**: the controller passes `HttpContext.RequestAborted`; `ModelServerClient` answers `CompletionFailure.Cancelled` (never retried) instead of "unreachable", and the handler saves the rollback with `CancellationToken.None`, because the caller's token is the cancelled one. Every `PsiRequestor` verb takes an `AbortSignal` as its last argument, and the Stop button of `TranslateChain.vue` ends the server-side Run: `TranslationRunWorker.Cancel(projectId)` aborts the request in flight.
- **A Translation Run translates the whole Chain on the server** (`docs/adr/0013`): `POST api/projects/{projectId}/run` starts one (400 `run_active` while a Running row exists), `POST api/projects/{projectId}/run/stop` stops it, `GET api/projects/{projectId}/run` reads the newest one. A `TranslationRun` row persists it (`Running`/`Stopped`/`Completed`, `LastError`); `TranslationRunWorker` (View, a `BackgroundService`) drives every Running row — a fresh DI scope per link, the next link being the earliest `Pending` with a non-blank `Original` (`GetNextPendingLinkAsync`; blank links are passed over, never a failure), translated by the ordinary `TranslateChainLinkHandler`. A failed link stores `LastError`, waits 30 s and is retried without limit; nothing left to translate is `Completed`; a `Running` row survives a restart and resumes on its own; there is one active Run per Project and no locks — hand edits, Rewrites and dismissals stay legal while a Run is going. While a Run runs, `TranslateChain.vue` polls `run` and `by_project` every 2 s and merges the result into the local list without trampling unsaved hand edits. No WebSocket, no SSE.
- **`UpdateChainLinkCommand` carries only `OrderIndex`, `Original`, `Translate`**: `UpdateChainLinkHandler` moves the Translation State itself (`Pending`/`Completed` from the Translation) and drops `Duration` together with the Translation it measured.
- **Translation Checks are pure code in `Application/Validation`**, run by `TranslateChainLinkHandler` over the cleaned answer and by `UpdateChainLinkHandler` whenever the Translation is edited: `TranslationChecks.Verify(subject, switchedOff)` → `TranslationVerdict`. Findings are stored on the ChainLink as JSON in `Verdict`; `IsReviewed` is the Dismissed Verdict and is reset whenever the Translation changes. A Violation the model can fix (`NeedsRepair`) earns exactly one Repair Pass — the same material plus a complaint message, `Thinking` forced off and nothing else changed; `truncated` is a Violation that is never repeated. The `Code` of a check is a stable string (`empty_output`, `truncated`, `context_echo`, `not_translated`, `glossary_coverage`, `register_jump`, `length_ratio`, `sentence_count`) — the UI labels and per-Project toggles use it, and the TS mirror of a finding lives in `shared/types/projects.ts`. A Translation that came out of the Repair Pass sets `ChainLink.Reattempted` (transport repeats never set it, a hand edit never clears it). A finding that can name a place carries `Excerpts` — up to 3 stretches quoted **verbatim from the Translation**, cut at whole words (`Application/Validation/Excerpts`, `MaxCount = 3`, `MaxChars = 120`); `PlainText.Map` is what turns a match found in normalized text back into a raw span. `glossary_coverage` leaves them empty (the term it means is absent), and `TranslationVerdict.Complaints` quotes them so the Repair Pass is told which of its own sentences to fix. They cross to the UI in `TranslationFindingDto`, and `TranslateChain.vue` puts the caret on the quote when it is clicked.
- **Checks are switched off per Project** (`Project.SwitchedOffChecks` — a JSON array of codes, read and written by `SwitchedOffChecks`), and switching one off only affects the Verdicts written afterwards: stored findings are never rewritten. Dismissing a Verdict is `POST`/`DELETE api/chainLinks/{chainLinkId}/dismiss` → `DismissVerdictHandler`, which changes `IsReviewed` and nothing else. The frontend mirror of the check list (code + Russian label, used by the per-Project toggles) is `SartlanVue/src/shared/utils/translationChecks.ts` — add the entry there when adding a check. `TranslateChain.vue` renders a link's Verdict under the text fields, marks links needing Review with `!`, and filters them with the *На проверке* toggle. **Review = Verdict non-empty OR `Reattempted`**, and `IsReviewed` takes a link out of it either way.
- **The Glossary is one text column that holds JSON entries** (`[{ "term", "renderings", "approved", "note" }]`). `Sartlan.Application/Glossary/GlossaryText.Read` accepts that JSON *or* the `термин = вариант | вариант # оговорка` lines a person pastes, so rows written before entries existed keep working; `GlossaryText.Write` writes JSON and keeps `approved: false` rows, which is the only reason a proposal survives a round trip. Only `approved` entries reach a `<glossary>` block or the `glossary_coverage` check. The `note` is one line of advice the renderings cannot carry (gender, whether a name declines): `GlossaryText.Render` puts it on the entry line after `#`, truncated to `MaxNoteChars = 200`, and it binds **the model only** — no check reads it (`docs/adr/0010`). `SartlanVue/src/shared/utils/glossary.ts` is the mirror that parses the textarea and writes the JSON; saving refuses while a line is unparsable, and `glossaryToText` renders **approved entries only** — `ProjectSettings.vue` keeps proposals in a separate list and re-appends them on save, otherwise saving the textarea would delete them.
- **A request carries only the terms its own link names**: `Application/Glossary/GlossaryFilter.ForSource` keeps approved entries whose term occurs in that link's Source Text, capped at 30, ranked by occurrences in the chunk then by longer term. `Application/Glossary/TermMatch` is the single matcher — strict whole-word (`CountStrict`, what `glossary_coverage` enforces) and generous (`CountGenerous`, what selects entries for the prompt: whole-word plus a term beginning a longer word, from `PrefixMinLength = 4` on, so inflections and possessives keep their entry). Never re-implement matching in a check or a prompt builder.
- **The Editing Pass is one blind request over the finished Translation** (`docs/adr/0006`): `Project.UsesEditingPass` opts a Project in, `TranslateChainLinkHandler` runs it after the Repair Pass with `EditingPrompt.Build(translation, previousTranslation, glossary)` — no Source Text, no Project System Prompt, `Thinking` off — and its output replaces the Translation. `GlossaryFilter.ForTranslation` supplies the terms by their renderings, since the editor cannot see the source. The checks run over the edit: `TranslationVerdict.HasViolation` discards it and keeps both the model's Translation and its Verdict. It never runs from `UpdateChainLinkHandler` — a hand-edited Translation is never model-edited.
- **A Selection Rewrite stores nothing** (`docs/adr/0009`): `POST api/chainLinks/{chainLinkId}/rewrite` → `RewriteChainLinkHandler` takes `{ translation, selection, selectionStart?, direction?, alreadyTried[] }` and answers `RewriteResultDto { Fragment, Verdict }`. One request, Thinking off, no retry; `MaxSelectionChars = 1500` rejects a selection that is really a whole link. `Application/Prompting/RewritePrompt` shows the whole link — `<context_previous>`, `<source_text>` and `<translation>` with only the selected stretch wrapped in `<edit_this>` — plus `<direction>` and `<already_tried>` when they are there, and `SelectionRewrite.ComposedWith` is what the checks are run over, so the Verdict returned describes the link the person would get. Nothing is written: «Применить» in `RewriteDialog.vue` edits the textarea and goes through the ordinary `PUT api/chainLinks/{chainLinkId}`; variants live only in that dialog's memory (keyed by link + selection, max 3).
- **Proposed Glossary entries bind nobody until a person confirms them** (`docs/adr/0008`): `POST api/projects/{projectId}/glossary/propose` → `ProposeGlossaryEntriesHandler`. `Application/Glossary/GlossaryCandidates` finds the terms in code (names mid-sentence, quoted phrases; 1–4 words, ≥ 2 occurrences over the whole Chain, numbers/dates and known terms dropped, cap 120, ranked by frequency); `Application/Prompting/GlossaryProposalPrompt` asks the model only for renderings — batches of 40, snippets per candidate, Thinking off, the Project's System Prompt as a `<project_instructions>` block **in the user message** so the parse contract survives, unparsable answer lines dropped. Results are stored `approved: false`; a proposal colliding with an approved term is dropped, never merged, and a term the model invented outside the offered list is dropped. The UI answers them one by one (*Подтвердить* / *Убрать*) in `ProjectSettings.vue`.
- **`LlmCompletion` carries `FinishReason` and `Thoughts`** (`reasoning_content`/`reasoning` from the server). `finish_reason == "length"` becomes the `truncated` finding, which is how a half-sentence translation is caught; Thoughts may be shown but are never stored.
- **The request is worded in `Application/Prompting`, not in the handler**: `TranslationPrompt.Build(project, predecessor, sourceText, budget)` produces one system message (System Prompt + filtered `<glossary>` + the fixed rules) and one user message (`<context_previous>` then `<source_text>`). The predecessor is `IChainLinksRepository.GetPredecessorAsync` — the link with the greatest `OrderIndex` below the current one; it is fetched even when it has no Translation, and `ContextTail.Render` then sends a source-only tail instead of blocking. The budget is `Provider.ContextTailBudgetChars`: only the tail is ever trimmed, and it is trimmed from the front (the Translation of the previous link gets the budget before its Source Text). A Chain query must order by `OrderIndex` — `GetChainedLinksByProjectHandler` had no `OrderBy` and returned SQLite's order.
- **Migrations run on startup** via `MigrateDatabase<MainDbContext>()` in `Program.cs`.
- **Enums cross the wire as ints** (no `JsonStringEnumConverter`): the C# enum and its TypeScript mirror must keep the same order and values — `ChainLinkStatus`, `TranslationRunStatus` ↔ `SartlanVue/src/shared/types/projects.ts`, `LlmProviderType` ↔ `providers.ts`.
- **Dev vs release wiring**: the SPA always calls its own origin (`main.config.ts` `appUrl: "/"`; Vite proxies `/api` → `:5000` in dev). In DEBUG the API pins `http://localhost:5000`; everywhere else `ASPNETCORE_URLS` decides — in the container `:5000`, published to `:8080` for the LAN, no auth. The built SPA ships in `wwwroot`, `MapFallbackToFile("index.html")` hands every non-API route to the SPA, and Swagger sits at `/swagger`.

### Conventions

- No new NuGet/npm packages, no version bumps, no folder restructuring. If you need it then ask user.
- Commentaries in English.
- Enum members are PascalCase (`ChainLinkStatus.Pending`); add the matching member to the TS mirror when adding a status.
- A new feature means mirroring the same feature name across layers: `Modules/<Feature>/…` in Application, `Handlers/<Feature>/…` in Data.EF.Access, `<Feature>Repository` + interface, one controller in View, and a registration in `ServicesExtensions.AddHandlers()`.
- Frontend aliases: `@` → `SartlanVue/src`, `@scss-mixins` → `SartlanVue/src/assets/styles/mixins`.
- A new provider means: a member of `LlmProviderType` (+ the TS mirror in `SartlanVue/src/shared/types/providers.ts`), a client class in `Sartlan.Llm.Access` registered in `LlmClientFactory`, and a `<Name>Options.vue` (+ `.scss`) wired into `SettingsDialog.vue`. That component embeds the shared `SettingsDialog/ModelSettings` block instead of repeating the sampling fields. Components sit next to a same-named `.scss` and are imported with `<style scoped lang="scss" src="./Name.scss">`. Nothing on the frontend talks to the model server.
- Frontend tests are colocated Vitest specs (`Something.spec.ts` next to `Something.ts`).

## Commands

| Command                          | Description                                      |
| -------------------------------- | ------------------------------------------------ |
| `npm install`                    | Install frontend dependencies (in `Sartlan/Sartlan.View/SartlanVue`) — needs `--legacy-peer-deps` (@vitejs/plugin-vue peer vs Vite 8) |
| `npm run dev`                    | Start Vite dev server on `:5173` (frontend)      |
| `npm run build`                  | Type-check + build frontend into `dist/`         |
| `npm run preview`                | Preview production build locally                 |
| `npm run lint`                   | Run ESLint (check + fix)                         |
| `npm run type-check`             | `vue-tsc` type check only                        |
| `npm run test:unit`              | Run Vitest test suite (frontend)                 |
| `dotnet build`                   | Build the backend solution (run in `Sartlan/`)   |
| `dotnet test`                    | Run `Sartlan.Tests` (xunit v3; `Sartlan/global.json` selects Microsoft.Testing.Platform) |
| `dotnet run --project Sartlan.View` | Run the web app (UI + API on `http://localhost:5000` in DEBUG; Vite `:5173` proxies `/api`) |
| `docker compose up --build`         | Build the image and run the app for the LAN (`:8080`; database in `./data`) |
| `dotnet ef migrations add <Name> --project Sartlan.Data.EF.Access --startup-project Sartlan.View` | Add an EF migration — needs the global `dotnet-ef` tool, it is not a package reference |
| `dotnet ef database update`      | Apply migrations manually (startup does it automatically) |

## File search

Never search rooted at `/`. Work from the repo root; the solution is `./Sartlan/`, the frontend is `./Sartlan/Sartlan.View/SartlanVue/`.

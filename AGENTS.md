# AGENTS.md

## Tech Stack

Frontend: Vue 3, TypeScript, SCSS, Pinia, vue-i18n, Vite
Backend: .NET 10, C#, ASP.NET Core (controllers), PhotinoX (desktop shell), EF Core + SQLite, LangChain (text splitting only)

## What this project is

Sartlan is a desktop app for translating long texts with a local LLM.
A Project carries the source material plus translation instructions (`SystemPrompt`,
`Glossary`). Its text is split into an ordered **chain** of ChainLinks (~2000 chars
each); each link is sent to a local LLM provider (LM Studio, CoboldCpp) and the
translation is written back through the API.

The .NET side owns data, commands and validation. The LLM call itself happens in the
frontend — the backend never talks to a model.

## Layout

- `AGENTS.md`, `ReadMe.md`, `GLOSSARY.md` — entry docs (note: `ReadMe.md`, capital M).
- `Sartlan/` — the .NET solution root (`Sartlan.sln`; solution folders: **Core** = Domain + Application, **Infrastructure** = Data.EF.Access, **Presentation** = View).
  - `Sartlan.Domain/` — entities and enums, no dependencies.
    - `Entities/Projects/` — `Project`, `ChainLink`
    - `Enums/` — `ChainLinkStatus`
  - `Sartlan.Application/` — contracts and application model, depends on Domain only.
    - `Data/` — `ICommand`, `IQuery`, handler interfaces, `IHandlerFactory`, `IUnitOfWork`, repository interfaces
    - `Modules/Projects/` — `Commands/`, `Queries/` and their `Handlers/` interfaces
    - `DTOs/`, `Mappings/` (hand-written), `QueryObjects/`, `OperationResults/`
  - `Sartlan.Data.EF.Access/` — EF Core implementation: `Contexts/MainDbContext`, `Migrations/`, `Repositories/`, and **all** command/query handlers under `Handlers/Projects/`.
  - `Sartlan.View/` — the executable: PhotinoX window + ASP.NET Core API; composition root.
    - `Controllers/` — `ProjectsController`, `ChainLinksController`
    - `StartupConfiguration/` — `Startup.cs`, `ServicesExtensions.cs` (all DI lives here)
    - `Factories/HandlerFactory.cs`, `Extensions/Migration.cs`
    - `Resources/` (embedded into the assembly) and `wwwroot/` — built UI for release
    - `data/sartlan.db` — SQLite database
    - `SartlanVue/` — the Vue 3 SPA (`src/modules/main`, `src/shared`, `src/layouts`, `src/locales`)
- No test project for the backend yet; frontend tests are Vitest inside `SartlanVue`.

## Architecture

- **Domain ← Application ← Data.EF.Access**; `Sartlan.View` is the composition root and the only place that knows every layer.
- **Hand-rolled CQRS**: controller → `IHandlerFactory.GetHandler<THandler>()` → `Handle(command or query)`. Application declares the handler interface, `Sartlan.Data.EF.Access` implements it.
- **Handlers return `OperationResult<T>`**; controllers translate `ErrorType` into an HTTP status code.
- **DTO ↔ entity mapping is manual** (`Application/Mappings`), no AutoMapper.
- **One feature so far: Projects.** ChainLink endpoints live in `ChainLinksController`, Project endpoints in `ProjectsController`.
- **Text splitting** is `LangChain`'s `RecursiveCharacterTextSplitter` (chunk 2000, overlap 0) inside `DivideTextToChainLinksHandler`; re-dividing deletes the project's existing links.
- **LLM providers are frontend-only**: `SartlanVue/src/shared/types/providers/` — `ProviderFactory` maps a `ProviderType` to a class implementing `ILLMProvider`. `LMStudioProvider` and `LlamaCppProvider` extend `OpenAiCompatibleProvider` (chat completions + `/v1/models` model listing); `CoboldCppProvider` speaks CoboldCpp's native `/api/v1/generate` and formats the prompt itself.
- **Provider settings hold the server root** (`http://localhost:8080`), never a path: `PsiRequestor` concatenates `baseUrl + path` verbatim, so providers append `/v1/...` or `/api/v1/...` themselves (`providers/baseUrl.ts` tolerates saved values with a trailing slash or a legacy `/v1` suffix).
- **The chosen model is a per-provider setting** (`LMStudioSettings.model`, `LlamaCppSettings.model`); an empty value means "whatever the server has loaded", resolved from `/v1/models` at call time. `SettingsDialog/ModelPicker` fetches the list through `ILLMProvider.listModels(apiUrl)`, passing the URL typed in the dialog, which may not be saved yet.
- **Migrations run on startup** via `MigrateDatabase<MainDbContext>()` in `Program.cs`.
- **Enums cross the wire as ints** (no `JsonStringEnumConverter`): the C# enum and its TypeScript mirror in `SartlanVue/src/shared/types/projects.ts` must keep the same order and values.
- **Dev vs release wiring**: in DEBUG the Photino window loads the Vite server on `:5173`; the API always listens on `:5000`; in release the UI is served from embedded `Resources` by `PhotinoServer`.

### Conventions

- No new NuGet/npm packages, no version bumps, no folder restructuring. If you need it then ask user.
- Commentaries in English.
- Enum members are PascalCase (`ChainLinkStatus.Pending`); add the matching member to the TS mirror when adding a status.
- A new feature means mirroring the same feature name across layers: `Modules/<Feature>/…` in Application, `Handlers/<Feature>/…` in Data.EF.Access, `<Feature>Repository` + interface, one controller in View, and a registration in `ServicesExtensions.AddHandlers()`.
- Frontend aliases: `@` → `SartlanVue/src`, `@scss-mixins` → `SartlanVue/src/assets/styles/mixins`.
- A new provider means: settings interface + entry in `ProviderSettingsMap` (that key is the `ProviderType`), a class in `types/providers/`, a registration in `ProviderFactory`, an `isProviderConfigured` case in `providerSettingsStore`, and a `<Name>Options.vue` (+ `.scss`) wired into `SettingsDialog.vue`. Components sit next to a same-named `.scss` and are imported with `<style scoped lang="scss" src="./Name.scss">`.
- Frontend tests are colocated Vitest specs (`Something.spec.ts` next to `Something.ts`).

## Commands

| Command                          | Description                                      |
| -------------------------------- | ------------------------------------------------ |
| `npm install`                    | Install frontend dependencies (in `Sartlan/Sartlan.View/SartlanVue`) |
| `npm run dev`                    | Start Vite dev server on `:5173` (frontend)      |
| `npm run build`                  | Type-check + build frontend into `dist/`         |
| `npm run preview`                | Preview production build locally                 |
| `npm run lint`                   | Run ESLint (check + fix)                         |
| `npm run type-check`             | `vue-tsc` type check only                        |
| `npm run test:unit`              | Run Vitest test suite (frontend)                 |
| `dotnet build`                   | Build the backend solution (run in `Sartlan/`)   |
| `dotnet run --project Sartlan.View` | Run the desktop app (API `:5000`; expects Vite on `:5173` in DEBUG) |
| `dotnet ef migrations add <Name>` | Add an EF migration — needs the global `dotnet-ef` tool, it is not a package reference |
| `dotnet ef database update`      | Apply migrations manually (startup does it automatically) |

## File search

Never search rooted at `/`. Work from the repo root; the solution is `./Sartlan/`, the frontend is `./Sartlan/Sartlan.View/SartlanVue/`.

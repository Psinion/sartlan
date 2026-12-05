# Model servers are called from the backend

The Vue SPA used to call llama.cpp, LM Studio and CoboldCpp directly — that was the
quickest way to get translation working, and the .NET side never touched a model. Now
translating one ChainLink is a single request (`POST api/chainLinks/{id}/translate`) and
the model-server dialects live in `Sartlan.Llm.Access`, because provider settings,
Translation State, duration and request timeouts all belong where the data is written.

## Considered Options

- **Frontend calls the model server** (what existed): no backend round-trip, but every
  server had to be CORS-enabled for the browser, provider settings were trapped in
  `localStorage`, and retries plus status writes lived inside a page component.
- **One backend call per whole Chain**: fewer requests, but the Chain loses per-link
  state, per-link retry and the ability to stop mid-chain.
- **Thin HTTP proxy in the backend**: the loop stays in the frontend, so the settings and
  the model list would still sit outside the database.

## Consequences

Provider settings are a `Provider` row and travel over `ProvidersController` instead of
browser storage; the frontend contains no model-server code at all; long model calls need
a real timeout (`Llm:RequestTimeout`, default 10 minutes) and `Sartlan.Llm.Access` has to
know each server's request shape. Model servers no longer need CORS.

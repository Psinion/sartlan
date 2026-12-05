# A ChainLink never stays in an error state

Translation State is only Pending, Translating and Completed. A model call that fails does
not mark the ChainLink as failed: the app either recovers it (3 Attempts for a transport
problem or an answer that carries no translation, one Repair Pass for a failed Translation
Check) or stops the whole run and returns the ChainLink to Pending. Retries, the Repair Pass
and cancellation are therefore the backend's business, not the page component's — the loop
that lived in `TranslateChain.vue` could not tell a cancelled call from a dead server.

## Considered Options

- **Keep an `Error` state**: the state becomes a dump where a truncated translation, a refused
  request and a user cancellation all look the same, and every filter has to exclude it by hand.
- **A separate `Interrupted` state**: shows more, but a link that was interrupted is exactly a
  link that still needs translating — that is what Pending already means.
- **Retries stay in the frontend**: two attempt-counters, two notions of failure, and a
  Repair Pass cannot be sent at all, because the complaint about the Verdict is backend knowledge.

## Consequences

`UpdateChainLinkCommand` no longer accepts `Status` or `Duration`, so Translation State is
written only where the model was called. `ModelServerClient` has to separate cancellation by
the caller from its own timeout — today cancellation falls into the "model server unreachable"
branch and the frontend has no way to abort a request at all. ChainLinks left in `Translating`
by a crash are reset to `Pending` on startup, so `Translating` only ever means "this request
is in flight". `Duration` sums every Attempt and exists only while the ChainLink has a
Translation, which is what makes the total and the average over a Chain honest.

# A server-side Translation Run drives the Chain

"Перевести всё" was a loop in `TranslateChain.vue`: it called `POST api/chainLinks/{id}/translate`
link by link, and the controller cancelled the handler through `HttpContext.RequestAborted`.
That meant closing the browser tab cancelled the ChainLink in flight and started nothing
after it — on a server deployment the translator would stop the moment the person left the
page. The loop moves to the backend as a persisted Translation Run: a Project has at most
one active Run, it translates the Chain in OrderIndex order, skipping Completed links and
links with no Source Text, and it never stops for a failed link — after a 30-second pause
it retries that same link without limit until it succeeds or the person stops the Run.
A stopped Run returns the link in flight to Pending exactly as cancellation did before.
The frontend only starts, stops and watches a Run (polling `by_project` every couple of
seconds); translating a single link stays a browser-driven request with its own abort.

## Considered Options

- **Keep the browser loop, detach the in-flight request**: closes only half the gap — the
  next links start again only when the page is reopened.
- **Stop the Run at the first failed link** (what the browser loop did): the whole Chain
  stalls because llama.cpp was restarting; waiting and retrying fits a home server better
  than a person watching for the right moment to press the button again.
- **Push progress over WebSocket/SSE**: polling the existing Chain query is enough for one
  reader, and adds no channel to keep alive.

## Consequences

The Run is an entity with its own state (Running, Stopped, Completed), so a container
restart resumes it: startup first resets interrupted links to Pending, then a host worker
takes over every Run left Running. A Run failure stays visible as the Run's reason, never
as a Translation State — ADR 0002 still holds. Nothing is locked while a Run works: the
person may edit other links, run a Selection Rewrite or dismiss a Verdict, and the Run owns
only the link it is translating. A link the person is translating by hand while a Run runs
is accepted as a rare race nobody resolves.

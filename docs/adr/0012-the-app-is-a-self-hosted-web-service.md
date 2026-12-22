# The app is a self-hosted web service, Photino is gone

Sartlan ran as a desktop app: a Photino window over an ASP.NET API on `localhost:5000`.
The app now lives on a home Ubuntu server in Docker Compose, so the desktop shell is
removed entirely rather than kept beside a new headless mode: Kestrel serves the built
SPA from `wwwroot` (with a fallback to `index.html`) and the API on one origin, and the
listen address comes from `ASPNETCORE_URLS`. A single container built from the repository
on the server (no image registry, nothing published) is the whole deployment; the SQLite
file lives in a bind-mounted `./data` directory so it survives container recreation.

## Considered Options

- **One binary, two modes (window / headless by flag)**: keeps Photino alive for a desktop
  nobody uses; every release would carry a browser-runtime dependency for a dead path.
- **Serving the SPA from a separate nginx container**: one more moving part for no benefit
  when Kestrel can hand out the same files.
- **Publishing an image to a registry**: the server builds from the repo; a registry would
  be a second thing to keep current.

## Consequences

`Program.cs` is a plain ASP.NET host; `PhotinoX` and `PhotinoX.Server` leave the csproj and
the embedded `Resources` manifest with them. The frontend drops the hardcoded
`http://localhost:5000/` for a relative API origin, so in development Vite on `:5173`
proxies `/api` to the API on `:5000`. Access is LAN-only with no authentication — the same
trust level the desktop app had; the port is not exposed beyond the home network. The model
server is not containerized: Provider `ApiUrl`s reach it through `host.docker.internal`
and are corrected in the UI once after the move, because the stored `localhost` no longer
means the right machine.

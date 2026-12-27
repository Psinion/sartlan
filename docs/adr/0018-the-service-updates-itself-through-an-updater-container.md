# The service updates itself from GitVerse through a one-shot updater container

The home server runs Sartlan from a git checkout with `docker compose up --build`; getting a new
build there used to mean SSH-ing in and rebuilding by hand. Now the app carries an *Update* page:
it reads the newest commits of the watched branch through GitVerse's public API
(`GET /repos/{owner}/{repo}/commits`, Bearer read-token from `.env`), compares them with the commit
baked into its own image (`ARG GIT_SHA` → `version.txt`), and its button starts the update.

The service cannot rebuild the image it is running from and stay alive to report it. So the update
runs in a one-shot `sartlan-updater` container: compose mounts the Docker socket into the service
(read-only — connecting to a socket is not writing to it), the service inspects **its own** container
record through that socket to learn where the checkout and the socket live on the host, and creates
the updater with the checkout mounted at *the same absolute path* — which is what lets the
`docker compose up -d --build` inside the updater resolve the compose file's relative bind mounts to
the real host folders. The updater pulls, refreshes its own image, rebuilds `sartlan` and leaves;
`./data` is a bind mount, migrations run on startup, so nothing is lost.

Considered: a host-side cron/systemd timer (no socket, no UI power — but the person wanted the
button, not a scheduled surprise); GitVerse CI with a self-hosted runner (zero app code — but it
needs a runner daemon on the server and CI configuration for a one-container app). The updater
container won because it keeps everything in one compose file and makes the update an explicit,
visible act: the person sees which commits are coming before agreeing to them.

The price, stated plainly: the service container holds the Docker socket and therefore root over
the host. On a LAN-only box with no auth in front of the app (ADR 0012) that is the same trust
boundary as before — anyone who can reach `:8081` could already rewrite Projects and talk to the
model server — and the update never needs to be reachable from outside the LAN. The GitVerse token
is read-only, anonymous fetch is tried before the token URL, and the updater's log — which the
browser shows — runs through a credential redactor.

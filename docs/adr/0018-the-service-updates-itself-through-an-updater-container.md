# The service updates itself from GitVerse through a one-shot updater container

The home server runs Sartlan from a git checkout with `docker compose up --build`; getting a new
build there used to mean SSH-ing in and rebuilding by hand. Now the app carries an *Update* page:
it compares its own build with the watched branch and its button starts the update. The comparison
reads the branch through plain git — the updater image run in check mode, `git fetch` plus
`git log`, machine lines in its container log — because GitVerse's public API (which an earlier
version of this design used) demands a Bearer token even for a public repository, while the git
transport answers anonymously. A read token in `.env` remains as the fetch retry, and only a
private checkout ever needs it. The running build is compared with the commit baked into its own
image (`ARG GIT_SHA` → `version.txt`).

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
visible act: the person sees which commits are coming before agreeing to them. Reading the branch
through the same container rather than through GitVerse's API (revised after the first build, when
the API turned out to be token-gated for public repos too) keeps one transport, one credential
story, and no dependence on a second host.

The price, stated plainly: the service container holds the Docker socket and therefore root over
the host. On a LAN-only box with no auth in front of the app (ADR 0012) that is the same trust
boundary as before — anyone who can reach `:8081` could already rewrite Projects and talk to the
model server — and the update never needs to be reachable from outside the LAN. An anonymous fetch
is tried before the optional token URL, and the updater's log — which the browser shows — runs
through a credential redactor.

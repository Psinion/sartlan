#!/bin/sh
# Pull the watched branch and rebuild the service around this very container (docs/adr/0018).
# REPO_DIR is the checkout at its host path, so the compose run below resolves its relative
# bind mounts against the real host folders.
set -eu

echo "Sartlan updater: fetching $GIT_BRANCH from GitVerse"

cd "$REPO_DIR"

# Anonymous first; the read token only as a retry, so a public checkout never needs the secret.
if ! git fetch --quiet "$GIT_URL_PLAIN" "$GIT_BRANCH"; then
    echo "Anonymous fetch failed — retrying with the read token"
    git fetch --quiet "$GIT_URL_TOKEN" "$GIT_BRANCH"
fi

git reset --hard FETCH_HEAD
git log -1 --format="checkout now at %h — %s"

# The updater refreshes itself from the checked-out sources before it steps aside.
docker build -q -t "$UPDATER_IMAGE" "$REPO_DIR/updater"

# Only the service is (re)built and restarted; this container is not part of the compose file
# and stays untouched while it works.
cd "$REPO_DIR"
GIT_SHA=$(git rev-parse HEAD)
export GIT_SHA
docker compose up -d --build sartlan

echo "Service rebuilt on $GIT_SHA — it restarts now."

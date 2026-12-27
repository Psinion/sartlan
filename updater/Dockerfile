# The one-shot updater behind the Update button (docs/adr/0018). Sartlan starts a container from
# this image with the repository checkout mounted at its own host path and the Docker socket next
# to it; this image pulls, rebuilds, and replaces the service container it was summoned by.
FROM docker:cli

RUN apk add --no-cache git

# The checkout belongs to the host user; this container runs as root, and git calls that
# "dubious ownership" unless told the whole mount is trusted.
ENV GIT_CONFIG_COUNT=1 \
    GIT_CONFIG_KEY_0=safe.directory \
    GIT_CONFIG_VALUE_0=*

COPY update.sh /usr/local/bin/update.sh

ENTRYPOINT ["/bin/sh", "/usr/local/bin/update.sh"]

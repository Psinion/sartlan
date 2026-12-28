# syntax=docker/dockerfile:1

# Sartlan is one self-hosted web service (docs/adr/0012): the page is built first, its output is
# copied into the backend's wwwroot, and the final image is a single process that serves the page,
# the API and the Translation Runs.

# --- The frontend ---
FROM node:22-alpine AS spa

WORKDIR /spa

# Deps in their own layer: the Vue sources change far more often than package.json.
COPY Sartlan/Sartlan.View/SartlanVue/package.json Sartlan/Sartlan.View/SartlanVue/package-lock.json ./

# --legacy-peer-deps: @vitejs/plugin-vue's peer against Vite 8, same as the local install.
RUN npm ci --legacy-peer-deps

COPY Sartlan/Sartlan.View/SartlanVue/ ./

# The same commit stamp the backend embeds in version.txt, so the page can show what it was built
# from. compose passes GIT_SHA=$(git rev-parse HEAD); the left menu prints it short. Kept below the
# deps COPY so a new stamp rebuilds the page, not npm ci.
ARG GIT_SHA=unknown
ENV VITE_APP_VERSION=$GIT_SHA

# build = type-check + vite build: a broken frontend fails the image, not the browser.
RUN npm run build

# --- The backend ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# The build knows which commit it serves: the Update page compares this stamp against GitVerse.
# compose passes GIT_SHA=$(git rev-parse HEAD) of the checkout it builds from.
ARG GIT_SHA=unknown

COPY Sartlan/ ./Sartlan/

# The built page rides into the backend as static files.
COPY --from=spa /spa/dist ./Sartlan/Sartlan.View/wwwroot/

RUN dotnet publish Sartlan/Sartlan.View/Sartlan.View.csproj -c Release -o /app/publish

RUN printf '%s' "$GIT_SHA" > /app/publish/version.txt

# --- The image ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish ./

# The connection string resolves its relative data/ against this folder: the compose bind mount
# makes /app/data the persistence.
ENV ASPNETCORE_URLS=http://+:5000

EXPOSE 5000

ENTRYPOINT ["./Sartlan.View"]

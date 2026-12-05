// Provider settings hold the root of the server, e.g. "http://localhost:8080".
// PsiRequestor concatenates baseUrl and path as-is, so paths are written in full
// by each provider and the root must not end with a slash.

export function trimTrailingSlash(url: string): string {
  return url.replace(/\/+$/, "");
}

// Older saved settings may already carry the OpenAI "/v1" prefix; accepting it here
// keeps those installations working now that providers append "/v1/…" themselves.
export function toOpenAiServerRoot(apiUrl: string | undefined, defaultRoot: string): string {
  const root = apiUrl?.trim() || defaultRoot;

  return trimTrailingSlash(root).replace(/\/v1$/, "");
}

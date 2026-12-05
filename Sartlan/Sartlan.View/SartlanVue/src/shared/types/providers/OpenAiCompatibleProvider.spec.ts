import { beforeEach, describe, expect, it, vi } from "vitest";
import { createPinia, setActivePinia } from "pinia";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";
import { type OperationResult } from "@/shared/PsiUI/utils/operationResults.ts";
import { LlamaCppProvider } from "./LlamaCppProvider.ts";
import { LMStudioProvider } from "./LMStudioProvider.ts";

interface IFetchCall {
  url: string;
  body?: Record<string, unknown>;
}

function unwrap<T>(result: OperationResult<T>): T {
  if (result.isFailure()) {
    throw new Error(result.error.message);
  }

  return result.value;
}

// Minimal stand-in for the browser fetch used by PsiRequestor.
function stubFetch(responses: Record<string, unknown>): IFetchCall[] {
  const calls: IFetchCall[] = [];

  vi.stubGlobal("fetch", (url: string, options: RequestInit) => {
    calls.push({
      url,
      body: options.body ? JSON.parse(String(options.body)) : undefined
    });

    const path = new URL(url).pathname;
    const data = responses[path] ?? { data: [] };

    return Promise.resolve({
      ok: true,
      headers: { get: () => "application/json" },
      json: async () => data
    } as unknown as Response);
  });

  return calls;
}

describe("OpenAI compatible providers", () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    vi.unstubAllGlobals();
  });

  it("posts to the OpenAI chat endpoint of the configured server root", async () => {
    const settingsStore = useProviderSettingsStore();
    settingsStore.setSettings("llamacpp", { apiUrl: "http://localhost:8080/", model: "qwen2.5-7b-instruct" });

    const provider = new LlamaCppProvider();
    provider.initialise();

    const calls = stubFetch({
      "/v1/chat/completions": { choices: [{ message: { content: "переведено" } }] }
    });

    const result = await provider.generate({
      messages: [{ role: "user", content: "оригинал" }],
      maxTokens: 2048
    });

    expect(result.isSuccess()).toBe(true);
    expect(unwrap(result).text).toBe("переведено");
    expect(calls[0].url).toBe("http://localhost:8080/v1/chat/completions");
    expect(calls[0].body).toMatchObject({
      model: "qwen2.5-7b-instruct",
      max_tokens: 2048,
      repeat_penalty: 1.1
    });
  });

  it("accepts settings that already carry the /v1 prefix", async () => {
    const settingsStore = useProviderSettingsStore();
    settingsStore.setSettings("lmstudio", { apiUrl: "http://localhost:1234/v1", model: "gemma" });

    const provider = new LMStudioProvider();
    provider.initialise();

    const calls = stubFetch({
      "/v1/chat/completions": { choices: [{ message: { content: "ok" } }] }
    });

    await provider.generate({ messages: [{ role: "user", content: "text" }] });

    expect(calls[0].url).toBe("http://localhost:1234/v1/chat/completions");
  });

  it("falls back to the model the server reports when none is chosen", async () => {
    const settingsStore = useProviderSettingsStore();
    settingsStore.setSettings("llamacpp", { apiUrl: "http://localhost:8080" });

    const provider = new LlamaCppProvider();
    provider.initialise();

    const calls = stubFetch({
      "/v1/models": { data: [{ id: "phi-3-mini" }] },
      "/v1/chat/completions": { choices: [{ message: { content: "ok" } }] }
    });

    await provider.generate({ messages: [{ role: "user", content: "text" }] });

    const chatCall = calls.find(call => call.url.endsWith("/v1/chat/completions"));

    expect(chatCall?.body).toMatchObject({ model: "phi-3-mini" });
  });

  it("reads the model list from a URL that is not saved yet", async () => {
    const settingsStore = useProviderSettingsStore();
    settingsStore.setSettings("llamacpp", { apiUrl: "http://localhost:8080" });

    const provider = new LlamaCppProvider();
    provider.initialise();

    const calls = stubFetch({
      "/v1/models": { data: [{ id: "model-a" }, { id: "model-b" }] }
    });

    const result = await provider.listModels?.("http://localhost:9090");

    expect(result?.isSuccess()).toBe(true);
    expect(unwrap(result!)).toEqual(["model-a", "model-b"]);
    expect(calls[0].url).toBe("http://localhost:9090/v1/models");
  });
});

import type { ILLMRequest } from "@/shared/types/llm-provider.ts";
import { OpenAiCompatibleProvider } from "./OpenAiCompatibleProvider.ts";

export class LlamaCppProvider extends OpenAiCompatibleProvider {
  constructor() {
    super("llamacpp");
  }

  public getName(): string {
    return "llama.cpp";
  }

  protected getDefaultApiUrl(): string {
    // llama-server's default port
    return "http://localhost:8080";
  }

  protected buildRequestParameters(request: ILLMRequest): Record<string, unknown> {
    return {
      // llama-server accepts these sampler fields on its OpenAI endpoint. The values
      // mirror the CoboldCpp provider: translations loop and repeat otherwise.
      max_tokens: request.maxTokens ?? 500,
      repeat_penalty: 1.1,
      top_k: 100,
      top_p: 0.95
    };
  }
}

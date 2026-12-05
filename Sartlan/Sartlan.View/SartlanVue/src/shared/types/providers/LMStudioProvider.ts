import { OpenAiCompatibleProvider } from "./OpenAiCompatibleProvider.ts";

export class LMStudioProvider extends OpenAiCompatibleProvider {
  constructor() {
    super("lmstudio");
  }

  public getName(): string {
    return "LMStudio";
  }

  protected getDefaultApiUrl(): string {
    // LM Studio's built-in server listens on :1234
    return "http://localhost:1234";
  }

  protected buildRequestParameters(): Record<string, unknown> {
    return {
      // LM Studio extension for reasoning models.
      enable_thinking: true
      // max_tokens is deliberately not sent: LM Studio truncates translations with it.
    };
  }
}

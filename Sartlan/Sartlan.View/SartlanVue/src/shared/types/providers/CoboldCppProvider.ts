import type { ILLMMessage, ILLMProvider, ILLMRequest, ILLMResponse } from "@/shared/types/llm-provider.ts";
import { createRequestor } from "@/shared/PsiUI/utils/requests/requestor.ts";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { trimTrailingSlash } from "./baseUrl.ts";

interface ICoboldGenerateResponse {
  results?: Array<{ text?: string }>;
}

export class CoboldCppProvider implements ILLMProvider {
  private requestor = createRequestor();
  private providerSettingsStore = useProviderSettingsStore();

  private systemStringPrefix = "<|turn>system\n";
  private systemStringSuffix = "<turn|>";
  private userStringPrefix = "<|turn>user\n";
  private userStringSuffix = "<turn|>";

  getName(): string {
    return "CoboldCpp";
  }

  initialise() {
    const settings = this.providerSettingsStore.getSettings("coboldcpp");

    if (!settings) {
      return;
    }

    this.requestor.setOptions({
      baseUrl: trimTrailingSlash(settings?.apiUrl ?? "")
    });
  }

  async testConnection(): Promise<OperationResult<boolean>> {
    try {
      await this.requestor.get(`/api/v1/info/version`);
      return Result.success(true);
    }
    catch (error) {
      if (error instanceof Error) {
        return Result.failure("Произошла ошибка", error.message);
      }
      return Result.failure("Произошла ошибка");
    }
  }

  async generate(request: ILLMRequest): Promise<OperationResult<ILLMResponse>> {
    const prompt = this.formatMessagesToPrompt(request.messages);

    const payload = {
      prompt: prompt,
      max_context_length: request.maxContextLength ?? 2048,
      max_length: request.maxTokens ?? 500,
      temperature: request.temperature ?? 0.7,

      // Параметры для контроля повторений (критично для переводов)
      rep_pen: 1.1, // Penalty for repetitions
      rep_pen_range: 256, // Range for repetition penalty
      rep_pen_slope: 1, // Slope of repetition penalty

      // Параметры семплинга (качество текста)
      top_k: 100, // Top-k sampling
      top_p: 0.95, // Nucleus sampling
      typical: 1, // Typical sampling
      tfs: 1, // Tail free sampling
      top_a: 0, // Top-a sampling

      // Дополнительные опции
      quiet: false,
      stop_sequence: ["\nUser:", "\n\nUser:"], // Для чата
      trim_stop: true,
      prevent_eos: false
    };

    try {
      const response = await this.requestor.post(`/api/v1/generate`, payload) as ICoboldGenerateResponse;

      return Result.success({ text: response?.results?.[0]?.text ?? "" });
    }
    catch (error) {
      return Result.failure(`Ошибка генерации (CoboldCpp): ${error instanceof Error ? error.message : "сервер недоступен"}`);
    }
  }

  private formatMessagesToPrompt(messages: ILLMMessage[]): string {
    let prompt = "";
    for (const msg of messages) {
      if (msg.role === "system") {
        prompt += `${this.systemStringPrefix}${msg.content}${this.systemStringSuffix}`;
      }
      else if (msg.role === "user") {
        prompt += `${this.userStringPrefix}${msg.content}${this.userStringSuffix}`;
      }
      else if (msg.role === "assistant") {
        prompt += `Assistant: ${msg.content}\n\n`;
      }
    }
    return prompt;
  }
}

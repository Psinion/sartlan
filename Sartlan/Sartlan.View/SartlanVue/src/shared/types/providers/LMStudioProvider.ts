// providers/lmstudio-provider.ts
import type { ILLMProvider, ILLMRequest, ILLMResponse } from "@/shared/types/llm-provider.ts";
import { createRequestor, useRequestor } from '../../PsiUI/utils/requests/requestor.ts'
import { useProviderSettingsStore } from "../../stores/providerSettingsStore.ts";
import { type OperationResult, Result } from "../../PsiUI/utils/operationResults.ts";

// Типы для ответа LMStudio (OpenAI-compatible)
interface ILMStudioChatResponse {
  id: string;
  object: string;
  created: number;
  model: string;
  choices: Array<{
    index: number;
    message: {
      role: "system" | "user" | "assistant";
      content: string;
    };
    finish_reason: string | null;
  }>;
  usage?: {
    prompt_tokens: number;
    completion_tokens: number;
    total_tokens: number;
  };
}

interface ILMStudioChatStreamChunk {
  id: string;
  object: string;
  created: number;
  model: string;
  choices: Array<{
    index: number;
    delta: {
      role?: "system" | "user" | "assistant";
      content?: string;
    };
    finish_reason: string | null;
  }>;
}

export class LMStudioProvider implements ILLMProvider {
  private requestor = createRequestor();
  private providerSettingsStore = useProviderSettingsStore();

  getName(): string {
    return "LMStudio";
  }

  initialise() {
    const settings = this.providerSettingsStore.getSettings("lmstudio");

    if (!settings) {
      return;
    }

    // LMStudio по умолчанию работает на http://localhost:1234/v1
    // API полностью совместим с OpenAI
    this.requestor.setOptions({
      baseUrl: settings?.apiUrl ?? "http://localhost:1234/v1"
      /* headers: {
        "Authorization": `Bearer ${settings?.apiKey ?? "lm-studio"}`, // LMStudio принимает любой non-empty токен
        "Content-Type": "application/json"
      } */
    });
  }

  async testConnection(): Promise<OperationResult<boolean>> {
    try {
      // Проверяем доступность моделей — стандартный эндпоинт OpenAI API
      const response = await this.requestor.get(`/models`);

      if (response?.data && Array.isArray(response.data)) {
        return Result.success(true);
      }

      // Если ответ в другом формате, пробуем просто сделать запрос
      return Result.success(true);
    }
    catch (error) {
      if (error instanceof Error) {
        return Result.failure("Не удалось подключиться к LMStudio", error.message);
      }
      return Result.failure("Не удалось подключиться к LMStudio");
    }
  }

  async generate(request: ILLMRequest): Promise<ILLMResponse> {
    const payload = {
      model: "gemma-4-26b-a4b-it-heretic", // LMStudio игнорирует это поле, но оно обязательно по спецификации
      messages: request.messages.map(msg => ({
        role: msg.role,
        content: msg.content
      })),
      temperature: request.temperature ?? 0.7,
      // max_tokens: request.maxTokens ?? 500,
      stream: false
    };

    const response = await this.requestor.post(
      `/chat/completions`,
      payload
    );

    const choice = response.choices?.[0];

    return {
      text: choice?.message?.content ?? "",
      model: response.model,
      usage: response.usage
        ? {
            promptTokens: response.usage.prompt_tokens,
            completionTokens: response.usage.completion_tokens,
            totalTokens: response.usage.total_tokens
          }
        : undefined
    };
  }

  async *generateStream(request: ILLMRequest): AsyncGenerator<string> {
    const payload = {
      model: "gemma-4-26b-a4b-it-heretic",
      messages: request.messages.map(msg => ({
        role: msg.role,
        content: msg.content
      })),
      temperature: request.temperature ?? 0.7,
      max_tokens: request.maxTokens ?? 500,
      stream: true
    };

    // LMStudio поддерживает streaming через SSE
    const response = await fetch(
      `${this.requestor.getBaseUrl()}/chat/completions`,
      {
        method: "POST",
        headers: this.requestor.getHeaders(),
        body: JSON.stringify(payload)
      }
    );

    if (!response.body) {
      throw new Error("Response body is null");
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder("utf-8");
    let buffer = "";

    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;

        buffer += decoder.decode(value, { stream: true });

        // Парсим SSE-события (формат: "data: {...}\n\n")
        const lines = buffer.split("\n");
        buffer = lines.pop() ?? ""; // Оставляем неполную строку в буфере

        for (const line of lines) {
          const trimmed = line.trim();
          if (trimmed.startsWith("data: ")) {
            const dataStr = trimmed.slice(6).trim();
            if (dataStr === "[DONE]") {
              return;
            }

            try {
              const chunk: ILMStudioChatStreamChunk = JSON.parse(dataStr);
              const content = chunk.choices?.[0]?.delta?.content;
              if (content) {
                yield content;
              }
            }
            catch (e) {
              // Пропускаем невалидные JSON-чанки
              console.warn("Failed to parse stream chunk:", dataStr);
            }
          }
        }
      }
    }
    finally {
      reader.releaseLock();
    }
  }
}

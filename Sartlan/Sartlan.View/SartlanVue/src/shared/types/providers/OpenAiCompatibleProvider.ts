import type { ILLMProvider, ILLMRequest, ILLMResponse } from "@/shared/types/llm-provider.ts";
import type { ProviderType } from "@/shared/types/providerSettings.ts";
import { createRequestor } from "@/shared/PsiUI/utils/requests/requestor.ts";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { toOpenAiServerRoot } from "./baseUrl.ts";

// Shape of an OpenAI-compatible server response, all fields optional because local
// servers differ in what they report.
interface IOpenAiChatResponse {
  model?: string;
  choices?: Array<{
    index?: number;
    message?: { role?: string; content?: string };
    finish_reason?: string | null;
  }>;
  usage?: {
    prompt_tokens?: number;
    completion_tokens?: number;
    total_tokens?: number;
  };
  error?: string;
}

interface IOpenAiModelsResponse {
  data?: Array<{ id?: string }>;
}

// Settings common to every provider that speaks the OpenAI HTTP API of a local server.
interface IOpenAiCompatibleSettings {
  apiUrl: string;
  model?: string;
}

// "model" is mandatory by the OpenAI specification; it is only used when the server
// refuses to generate without one and reports no models of its own.
const PLACEHOLDER_MODEL_ID = "default";

export abstract class OpenAiCompatibleProvider implements ILLMProvider {
  protected readonly requestor = createRequestor();

  private providerSettingsStore = useProviderSettingsStore();

  private configuredApiUrl = "";
  private cachedServerModelId: string | null = null;

  protected constructor(private readonly providerType: ProviderType) {}

  public abstract getName(): string;

  // Used when the user has not filled the URL in yet.
  protected abstract getDefaultApiUrl(): string;

  // Provider specific request fields: sampling knobs and vendor extensions.
  // The base class ignores the request and sends nothing extra.
  protected buildRequestParameters(request: ILLMRequest): Record<string, unknown> {
    return {};
  }

  public initialise(): void {
    this.configuredApiUrl = this.readSettings()?.apiUrl ?? "";
    this.cachedServerModelId = null;

    this.requestor.setOptions({
      baseUrl: toOpenAiServerRoot(this.configuredApiUrl, this.getDefaultApiUrl())
    });
  }

  public async testConnection(): Promise<OperationResult<boolean>> {
    const models = await this.listModels();

    return models.isSuccess()
      ? Result.success(true)
      : Result.failure(`Не удалось подключиться к ${this.getName()}: ${models.error.message}`);
  }

  public async listModels(apiUrl?: string): Promise<OperationResult<string[]>> {
    // The settings dialog probes the URL currently typed in, which may be unsaved,
    // so the requestor is pointed there and back around the call.
    const probedRoot = toOpenAiServerRoot(apiUrl, this.getDefaultApiUrl());
    const isProbe = apiUrl !== undefined && probedRoot !== toOpenAiServerRoot(this.configuredApiUrl, this.getDefaultApiUrl());

    if (isProbe) {
      this.requestor.setOptions({ baseUrl: probedRoot });
    }

    try {
      const response = await this.requestor.get("/v1/models") as IOpenAiModelsResponse;

      const modelIds = (response?.data ?? [])
        .map(entry => entry?.id)
        .filter((id): id is string => typeof id === "string" && id.length > 0);

      if (!isProbe && this.cachedServerModelId === null && modelIds.length > 0) {
        this.cachedServerModelId = modelIds[0];
      }

      return Result.success(modelIds);
    }
    catch (error) {
      return Result.failure(`Не удалось получить список моделей ${this.getName()}: ${error instanceof Error ? error.message : "сервер недоступен"}`);
    }
    finally {
      if (isProbe) {
        this.requestor.setOptions({
          baseUrl: toOpenAiServerRoot(this.configuredApiUrl, this.getDefaultApiUrl())
        });
      }
    }
  }

  public async generate(request: ILLMRequest): Promise<OperationResult<ILLMResponse>> {
    const payload = {
      model: await this.resolveModel(),
      messages: request.messages.map(message => ({
        role: message.role,
        content: message.content
      })),
      temperature: request.temperature ?? 0.7,
      stream: false,
      ...this.buildRequestParameters(request)
    };

    try {
      const response = await this.requestor.post("/v1/chat/completions", payload) as IOpenAiChatResponse;

      if (response?.error) {
        return Result.failure(response.error);
      }

      const choice = response?.choices?.[0];

      return Result.success({
        text: choice?.message?.content ?? "",
        model: response?.model,
        usage: response?.usage
          ? {
            promptTokens: response.usage.prompt_tokens ?? 0,
            completionTokens: response.usage.completion_tokens ?? 0,
            totalTokens: response.usage.total_tokens ?? 0
          }
          : undefined
      });
    }
    catch (error) {
      return Result.failure(`Ошибка генерации (${this.getName()}): ${error instanceof Error ? error.message : "сервер недоступен"}`);
    }
  }

  // An empty "model" setting means "whichever model the server has loaded", so the id
  // is taken from the server itself.
  private async resolveModel(): Promise<string> {
    const configured = this.readSettings()?.model?.trim();

    if (configured) {
      return configured;
    }

    if (this.cachedServerModelId) {
      return this.cachedServerModelId;
    }

    const models = await this.listModels();
    this.cachedServerModelId = models.isSuccess() && models.value.length > 0
      ? models.value[0]
      : PLACEHOLDER_MODEL_ID;

    return this.cachedServerModelId;
  }

  private readSettings(): IOpenAiCompatibleSettings | undefined {
    return this.providerSettingsStore.getSettings(this.providerType) as IOpenAiCompatibleSettings | undefined;
  }
}

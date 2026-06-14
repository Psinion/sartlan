import { type OperationResult } from "@/shared/PsiUI/utils/operationResults";

export interface ILLMMessage {
  role: "system" | "user" | "assistant";
  content: string;
}

export interface ILLMRequest {
  messages: ILLMMessage[];
  temperature?: number;
  maxContextLength?: number;
  maxTokens?: number;
  stream?: boolean;
}

export interface ILLMResponse {
  text: string;
  model?: string;
  usage?: {
    promptTokens: number;
    completionTokens: number;
    totalTokens: number;
  };
}

export interface ILLMProvider {
  getName(): string;
  initialise(): void;
  testConnection(): Promise<OperationResult<boolean>>;
  generate(request: ILLMRequest): Promise<ILLMResponse>;
  // generateStream?(request: ILLMRequest): AsyncGenerator<string>;
}

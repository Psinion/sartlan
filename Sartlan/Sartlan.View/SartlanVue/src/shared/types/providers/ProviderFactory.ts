import { CoboldCppProvider } from "./CoboldCppProvider.ts";
import { LlamaCppProvider } from "./LlamaCppProvider.ts";
import { LMStudioProvider } from "./LMStudioProvider.ts";
import type { ProviderType, ILLMProvider } from '@/shared/types'

export class ProviderFactory {
  private static providers: Map<ProviderType, () => ILLMProvider> = new Map([
    ["coboldcpp", () => new CoboldCppProvider()],
    ["lmstudio", () => new LMStudioProvider()],
    ["llamacpp", () => new LlamaCppProvider()]
  ]);

  static create(type: ProviderType): ILLMProvider {
    const constructor = this.providers.get(type);
    if (!constructor) {
      throw new Error(`Unknown provider type: ${type}`);
    }
    return constructor();
  }

  static listProviders(): ProviderType[] {
    return Array.from(this.providers.keys());
  }
}

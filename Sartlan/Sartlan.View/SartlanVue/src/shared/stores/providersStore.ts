import { defineStore } from "pinia";
import { computed, ref } from "vue";
import ProvidersServiceInstance from "@/shared/services/ProvidersService.ts";
import { type OperationResult } from "@/shared/PsiUI/utils/operationResults.ts";
import { type IProvider, type LlmProviderType } from "@/shared/types/providers.ts";
import type { IProviderUpdateRequest } from "@/shared/services/base/IProvidersTypes.ts";

export const useProvidersStore = defineStore("providers", () => {
  const providersService = ProvidersServiceInstance;

  const providers = ref<IProvider[]>([]);

  // The provider every translation goes through.
  const currentProvider = computed<IProvider | null>(() => {
    return providers.value.find(provider => provider.isCurrent) ?? null;
  });

  // A provider kind that has never been saved has no settings yet.
  function providerFor(type: LlmProviderType): IProvider | undefined {
    return providers.value.find(provider => provider.type === type);
  }

  async function loadProviders(): Promise<OperationResult<IProvider[]>> {
    const result = await providersService.getProviders();

    if (result.isSuccess()) {
      providers.value = result.value;
    }

    return result;
  }

  async function saveProvider(type: LlmProviderType, params: IProviderUpdateRequest): Promise<OperationResult<IProvider>> {
    const result = await providersService.updateProvider(type, params);

    if (result.isSuccess()) {
      remember(result.value);
    }

    return result;
  }

  async function setCurrentProvider(type: LlmProviderType): Promise<OperationResult<IProvider>> {
    const result = await providersService.setCurrentProvider(type);

    if (result.isSuccess()) {
      providers.value.forEach(provider => provider.isCurrent = provider.type === result.value.type);
      remember(result.value);
    }

    return result;
  }

  // apiUrl asks a server whose address has not been saved yet.
  async function loadModels(type: LlmProviderType, apiUrl?: string): Promise<OperationResult<string[]>> {
    return await providersService.getProviderModels(type, apiUrl);
  }

  function remember(provider: IProvider): void {
    const stored = providerFor(provider.type);

    if (stored) {
      Object.assign(stored, provider);
    }
    else {
      providers.value.push(provider);
    }
  }

  return {
    providers,
    currentProvider,

    providerFor,

    loadProviders,
    saveProvider,
    setCurrentProvider,
    loadModels
  };
});

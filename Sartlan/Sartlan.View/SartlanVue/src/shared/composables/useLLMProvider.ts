import type { ILLMProvider, ILLMRequest, ProviderType } from '@/shared/types';
import { ProviderFactory } from "../types/providers/ProviderFactory.ts";
import { computed, onMounted, ref, watch } from "vue";
import { useProviderSettingsStore } from "../stores/providerSettingsStore.ts";

export function useLLMProvider() {
  const providerSettingsStore = useProviderSettingsStore();

  const currentProvider = ref<ILLMProvider | null>(null);
  const isLoading = ref(false);
  const error = ref<string | null>(null);

  const availableProviders = computed(() => ProviderFactory.listProviders());
  const currentProviderName = computed(() => currentProvider.value?.getName() || "Не выбран");

  // Инициализация или смена провайдера
  const switchProvider = async (type: ProviderType): Promise<boolean> => {
    try {
      const newProvider = ProviderFactory.create(type);
      newProvider.initialise();

      const isConnected = await newProvider.testConnection();
      if (isConnected) {
        currentProvider.value = newProvider;
        error.value = null;
        return true;
      }
      else {
        error.value = `Не удалось подключиться к ${newProvider.getName()}`;
        return false;
      }
    }
    catch (err) {
      error.value = err instanceof Error ? err.message : "Ошибка при переключении провайдера";
      return false;
    }
  };

  const testConnection = async (type?: ProviderType): Promise<boolean> => {
    const providerType = type ?? providerSettingsStore.currentProvider;
    const provider = ProviderFactory.create(providerType);
    provider.initialise();

    return await provider.testConnection();
  };

  const generate = async (options: Partial<ILLMRequest>): Promise<string> => {
    if (!currentProvider.value) {
      throw new Error("Провайдер не инициализирован");
    }

    isLoading.value = true;
    error.value = null;

    try {
      const response = await currentProvider.value.generate({
        messages: [
          { role: "system", content: "You are professional translator." }
        ],
        ...options
      });
      return response.text;
    }
    catch (err) {
      error.value = err instanceof Error ? err.message : "Ошибка генерации";
      throw err;
    }
    finally {
      isLoading.value = false;
    }
  };

  watch(() => providerSettingsStore.currentProvider, () => autoConnect());

  const autoConnect = async () => {
    await switchProvider(providerSettingsStore.currentProvider);
  };

  onMounted(() => autoConnect());

  return {
    currentProvider,
    currentProviderName,
    availableProviders,
    isLoading,
    error,

    switchProvider,
    testConnection,
    generate,
    autoConnect
  };
}

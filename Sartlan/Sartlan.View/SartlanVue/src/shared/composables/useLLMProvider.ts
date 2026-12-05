import type { ILLMProvider, ILLMRequest, ProviderType } from '@/shared/types';
import { ProviderFactory } from "../types/providers/ProviderFactory.ts";
import { computed, onMounted, ref, watch } from "vue";
import { useProviderSettingsStore } from "../stores/providerSettingsStore.ts";
import { type OperationResult, Result } from '@/shared/PsiUI/utils/operationResults.ts'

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

      const connection = await newProvider.testConnection();

      if (connection.isSuccess()) {
        currentProvider.value = newProvider;
        error.value = null;
        return true;
      }
      else {
        error.value = `Не удалось подключиться к ${newProvider.getName()}: ${connection.error.message}`;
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

    if (!providerType) {
      error.value = "Провайдер не выбран";
      return false;
    }

    const provider = ProviderFactory.create(providerType);
    provider.initialise();

    const connection = await provider.testConnection();

    if (connection.isFailure()) {
      error.value = connection.error.message;
      return false;
    }

    return true;
  };

	const delay = (ms: number) => new Promise(resolve => setTimeout(resolve, ms));

	const getRandomFloat = (min: number, max: number): number => {
		return Math.random() * (max - min) + min;
	};


	const generate = async (options: Partial<ILLMRequest>): Promise<OperationResult<string>> => {
		/*await delay(5000);

		if(getRandomFloat(0, 10) > 5) {
			return Result.failure("Ойойой");
		}
		else {
			return Result.success("Заебумба!");
		}*/

		if (!currentProvider.value) {
      return Result.failure("Провайдер не инициализирован");
    }

    isLoading.value = true;
    error.value = null;

		const result = await (Result.withLoading(() => currentProvider.value!.generate({
			messages: [
				{ role: "system", content: "You are professional translator." }
			],
			...options
		}), isLoading));


		if (result.isFailure()) {
			error.value = result.error.message;
			return Result.failure(error.value);
		}

		return Result.success(result.value.text);
  };

  watch(() => providerSettingsStore.currentProvider, () => autoConnect());

  const autoConnect = async () => {
    if (!providerSettingsStore.currentProvider) {
      currentProvider.value = null;
      return;
    }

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

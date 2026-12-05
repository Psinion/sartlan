import type { ILLMProvider, ILLMRequest, ProviderType } from "@/shared/types";
import { ProviderFactory } from "../types/providers/ProviderFactory.ts";
import { ref, watch } from "vue";
import { useProviderSettingsStore } from "../stores/providerSettingsStore.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";

// The connected provider is application state, not component state: every useLLMProvider()
// call used to build its own provider instance, so a saved URL or a saved model only took
// effect after reloading the app.
const currentProvider = ref<ILLMProvider | null>(null);
const isLoading = ref(false);
const error = ref<string | null>(null);

// Identifies the exact provider type plus settings the instance above was built from.
let connectedSignature: string | null = null;
let connecting: Promise<boolean> | null = null;
let watchersInstalled = false;

// The store is resolved lazily: module import happens before pinia is installed.
function settingsSignature(provider: ProviderType | null): string {
  if (!provider) {
    return "";
  }

  return JSON.stringify({
    provider,
    settings: useProviderSettingsStore().getSettings(provider) ?? null
  });
}

// Connects when nothing is connected yet or when the saved settings changed.
async function connect(): Promise<boolean> {
  const providerType = useProviderSettingsStore().currentProvider;

  if (!providerType) {
    currentProvider.value = null;
    connectedSignature = null;
    error.value = "Провайдер не выбран";
    return false;
  }

  const signature = settingsSignature(providerType);

  if (currentProvider.value && connectedSignature === signature) {
    return true;
  }

  if (connecting) {
    return connecting;
  }

  connecting = connectTo(providerType, signature);

  try {
    return await connecting;
  }
  finally {
    connecting = null;
  }
}

async function connectTo(providerType: ProviderType, signature: string): Promise<boolean> {
  isLoading.value = true;

  try {
    const provider = ProviderFactory.create(providerType);
    provider.initialise();

    const connection = await provider.testConnection();

    if (!connection.isSuccess()) {
      currentProvider.value = null;
      connectedSignature = null;
      error.value = connection.error.message;
      return false;
    }

    currentProvider.value = provider;
    connectedSignature = signature;
    error.value = null;

    return true;
  }
  catch (err) {
    currentProvider.value = null;
    connectedSignature = null;
    error.value = err instanceof Error ? err.message : "Ошибка при переключении провайдера";
    return false;
  }
  finally {
    isLoading.value = false;
  }
}

function watchSettings() {
  if (watchersInstalled) {
    return;
  }

  watchersInstalled = true;

  // Saving the dialog rewrites the settings object, which is what reconnects the app:
  // the provider type alone may stay the same.
  watch(
    () => settingsSignature(useProviderSettingsStore().currentProvider),
    () => {
      void connect();
    }
  );
}

export function useLLMProvider() {
  watchSettings();

  const switchProvider = async (type: ProviderType): Promise<boolean> => {
    useProviderSettingsStore().setCurrentProvider(type);

    return await connect();
  };

  const generate = async (options: Partial<ILLMRequest>): Promise<OperationResult<string>> => {
    if (!currentProvider.value) {
      const isConnected = await connect();

      if (!isConnected || !currentProvider.value) {
        return Result.failure(error.value ?? "Провайдер не инициализирован");
      }
    }

    isLoading.value = true;
    error.value = null;

    const result = await Result.withLoading(() => currentProvider.value!.generate({
      messages: [
        { role: "system", content: "You are professional translator." }
      ],
      ...options
    }), isLoading);

    if (result.isFailure()) {
      error.value = result.error.message;
      return Result.failure(error.value);
    }

    return Result.success(result.value.text);
  };

  return {
    currentProvider,
    isLoading,
    error,

    connect,
    switchProvider,
    generate,
    autoConnect: connect
  };
}

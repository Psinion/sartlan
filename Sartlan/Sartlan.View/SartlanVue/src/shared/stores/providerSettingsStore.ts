// stores/providerSettingsStore.ts
import { ref, computed } from "vue";
import { defineStore } from "pinia";
import type { CoboldCppSettings, LlamaCppSettings, LMStudioSettings, ProviderSettingsMap, ProviderType } from "../types/providerSettings";
import { LocalStorageHandler } from "../utils/helpers/localStorageHandler";

export const useProviderSettingsStore = defineStore("providerSettings", () => {
  const settings = ref<Partial<ProviderSettingsMap>>({});
  const currentProvider = ref<ProviderType | null>(null);

  const getSettings = <T extends ProviderType>(provider: T): ProviderSettingsMap[T] | undefined => {
    return settings.value[provider] as ProviderSettingsMap[T];
  };

  const getCurrentSettings = computed(() => {
    if (!currentProvider.value) return null;
    return settings.value[currentProvider.value] || null;
  });

  const isProviderConfigured = (provider: ProviderType): boolean => {
    const providerSettings = settings.value[provider];
    if (!providerSettings) return false;

    switch (provider) {
      case "coboldcpp":
        return !!(providerSettings as CoboldCppSettings)?.apiUrl;
      case "lmstudio":
        return !!(providerSettings as LMStudioSettings)?.apiUrl;
      case "llamacpp":
        // The model is optional: an empty choice means the server's own loaded model.
        return !!(providerSettings as LlamaCppSettings)?.apiUrl;
      default:
        return false;
    }
  };

  const isCurrentProviderConfigured = computed(() => {
    if (!currentProvider.value) return false;
    return isProviderConfigured(currentProvider.value);
  });

  const availableProviders = computed((): ProviderType[] => {
    return Object.keys(settings.value) as ProviderType[];
  });

  // Actions
  const initializeFromStorage = () => {
    const savedSettings = LocalStorageHandler.getItem("providerSettings");
    if (savedSettings) {
      settings.value = JSON.parse(savedSettings);
      console.log(settings.value);
    }

    const savedProvider = LocalStorageHandler.getItem("currentProvider") as ProviderType | null;
    if (savedProvider && settings.value[savedProvider]) {
      currentProvider.value = savedProvider;
    }
  };

  const saveToStorage = () => {
    LocalStorageHandler.setItem("providerSettings", JSON.stringify(settings.value));
  };

  const setSettings = <T extends ProviderType>(provider: T, newSettings: ProviderSettingsMap[T]) => {
    setCurrentProvider(provider);

    settings.value = {
      ...settings.value,
      [provider]: newSettings
    };
    saveToStorage();
  };

  const updateSettings = <T extends ProviderType>(provider: T, partialSettings: Partial<ProviderSettingsMap[T]>) => {
    const currentSettings = settings.value[provider] || {} as ProviderSettingsMap[T];

    // Spreading a generic keyed type widens it, so the merge is asserted back.
    setSettings(provider, { ...currentSettings, ...partialSettings } as ProviderSettingsMap[T]);
  };

  const setCurrentProvider = (provider: ProviderType) => {
    currentProvider.value = provider;
    LocalStorageHandler.setItem("currentProvider", provider);
  };

  const clearProviderSettings = (provider: ProviderType) => {
    const newSettings = { ...settings.value };
    delete newSettings[provider];
    settings.value = newSettings;
    saveToStorage();

    if (currentProvider.value === provider) {
      currentProvider.value = null;
      LocalStorageHandler.removeItem("currentProvider");
    }
  };

  return {
    settings,
    currentProvider,

    getSettings,
    getCurrentSettings,
    isProviderConfigured,
    isCurrentProviderConfigured,
    availableProviders,

    initializeFromStorage,
    saveToStorage,
    setSettings,
    updateSettings,
    setCurrentProvider,
    clearProviderSettings
  };
});

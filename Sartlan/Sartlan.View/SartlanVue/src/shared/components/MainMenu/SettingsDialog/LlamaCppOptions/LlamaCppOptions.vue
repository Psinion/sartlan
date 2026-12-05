<template>
  <section class="provider-options">
    <PsiInput
      v-model="apiUrl"
      label="llama.cpp API URL"
    />

    <span class="hint-regular">Корень сервера, например http://localhost:8080</span>

    <ModelPicker
      v-model="model"
      :provider="provider"
      :api-url="apiUrl"
    />

    <ModelSettings
      ref="modelSettingsRef"
      :provider="provider"
    />
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref, type PropType } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import ModelPicker from "@/shared/components/MainMenu/SettingsDialog/ModelPicker/ModelPicker.vue";
import ModelSettings from "@/shared/components/MainMenu/SettingsDialog/ModelSettings/ModelSettings.vue";
import { useProvidersStore } from "@/shared/stores/providersStore.ts";
import {
  DEFAULT_MODEL_SETTINGS,
  type IProviderModelSettings,
  type LlmProviderType
} from "@/shared/types/providers.ts";
import type { IProviderUpdateRequest } from "@/shared/services/base/IProvidersTypes.ts";

const DEFAULT_API_URL = "http://localhost:8080";

const props = defineProps({
  provider: {
    type: Number as PropType<LlmProviderType>,
    required: true
  }
});

const providersStore = useProvidersStore();

const apiUrl = ref<string>(DEFAULT_API_URL);
const model = ref<string | undefined>("");
const modelSettingsRef = ref<{ getSettings: () => IProviderModelSettings } | null>(null);

onMounted(() => {
  const saved = providersStore.providerFor(props.provider);

  apiUrl.value = saved?.apiUrl || DEFAULT_API_URL;
  model.value = saved?.model ?? undefined;
});

function getData(): IProviderUpdateRequest {
  const settings = modelSettingsRef.value?.getSettings() ?? DEFAULT_MODEL_SETTINGS;

  return {
    apiUrl: apiUrl.value,
    model: model.value || null,
    ...settings
  };
}

defineExpose({
  getData
});
</script>

<style scoped lang="scss" src="./LlamaCppOptions.scss"></style>

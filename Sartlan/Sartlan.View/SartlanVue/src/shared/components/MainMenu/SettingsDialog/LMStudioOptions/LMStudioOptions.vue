<template>
  <section class="provider-options">
    <PsiInput
      v-model="apiUrl"
      label="LMStudio API URL"
    />

    <span class="hint-regular">Корень сервера, например http://localhost:1234</span>

    <ModelPicker
      v-model="model"
      provider="lmstudio"
      :api-url="apiUrl"
    />
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import ModelPicker from "@/shared/components/MainMenu/SettingsDialog/ModelPicker/ModelPicker.vue";
import { type LMStudioSettings } from "@/shared/types/providerSettings.ts";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";

const providerSettingsStore = useProviderSettingsStore();

const apiUrl = ref<string>("http://localhost:1234");
const model = ref<string | undefined>("");

onMounted(() => {
  const settings = providerSettingsStore.getSettings("lmstudio");

  apiUrl.value = settings?.apiUrl ?? "http://localhost:1234";
  model.value = settings?.model;
});

function getData(): LMStudioSettings {
  return {
    apiUrl: apiUrl.value,
    model: model.value
  };
}

defineExpose({
  getData
});
</script>

<style scoped lang="scss" src="./LMStudioOptions.scss"></style>

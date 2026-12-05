<template>
  <section class="provider-options">
    <PsiInput
      v-model="apiUrl"
      label="llama.cpp API URL"
    />

    <span class="hint-regular">Корень сервера, например http://localhost:8080</span>

    <ModelPicker
      v-model="model"
      provider="llamacpp"
      :api-url="apiUrl"
    />
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import ModelPicker from "@/shared/components/MainMenu/SettingsDialog/ModelPicker/ModelPicker.vue";
import { type LlamaCppSettings } from "@/shared/types/providerSettings.ts";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";

const providerSettingsStore = useProviderSettingsStore();

const apiUrl = ref<string>("http://localhost:8080");
const model = ref<string | undefined>("");

onMounted(() => {
  const settings = providerSettingsStore.getSettings("llamacpp");

  apiUrl.value = settings?.apiUrl ?? "http://localhost:8080";
  model.value = settings?.model;
});

function getData(): LlamaCppSettings {
  return {
    apiUrl: apiUrl.value,
    model: model.value
  };
}

defineExpose({
  getData
});
</script>

<style scoped lang="scss" src="./LlamaCppOptions.scss"></style>

<template>
  <section>
    <PsiInput
      v-model="lmStudioApiURL"
      label="LMStudio API URL"
    />
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import type { CoboldCppSettings } from "@/shared/types/providerSettings.ts";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";

const providerSettingsStore = useProviderSettingsStore();

const lmStudioApiURL = ref<string | undefined>("");

onMounted(() => {
  const settings = providerSettingsStore.getSettings("lmstudio");

  lmStudioApiURL.value = settings?.apiUrl;
});

function getData(): CoboldCppSettings {
  return {
    apiUrl: lmStudioApiURL.value
  };
}

defineExpose({
  getData
});
</script>

<style scoped lang="scss" src="./LMStudioOptions.scss"></style>

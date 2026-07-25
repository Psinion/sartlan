<template>
  <section>
    <PsiInput
      v-model="coboldCppApiURL"
      label="CoboldCPP API URL"
    />
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import { type CoboldCppSettings } from "@/shared/types/providerSettings.ts";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";

const providerSettingsStore = useProviderSettingsStore();

const coboldCppApiURL = ref<string | undefined>("");

onMounted(() => {
  const settings = providerSettingsStore.getSettings("coboldcpp");

  coboldCppApiURL.value = settings?.apiUrl;
});

function getData(): CoboldCppSettings {
  return {
    apiUrl: coboldCppApiURL.value
  };
}

defineExpose({
  getData
});
</script>

<style scoped lang="scss" src="./CoboldCPPOptions.scss"></style>

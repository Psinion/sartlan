<template>
  <section class="provider-options">
    <PsiInput
      v-model="apiUrl"
      label="CoboldCPP API URL"
    />

    <span class="hint-regular">
      Корень сервера, например http://localhost:8000. Модель выбирается в самом CoboldCPP.
    </span>
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref, type PropType } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import { useProvidersStore } from "@/shared/stores/providersStore.ts";
import { type LlmProviderType } from "@/shared/types/providers.ts";
import type { IProviderUpdateRequest } from "@/shared/services/base/IProvidersTypes.ts";

const DEFAULT_API_URL = "http://localhost:8000";

const props = defineProps({
  provider: {
    type: Number as PropType<LlmProviderType>,
    required: true
  }
});

const providersStore = useProvidersStore();

const apiUrl = ref<string>(DEFAULT_API_URL);

onMounted(() => {
  const saved = providersStore.providerFor(props.provider);

  apiUrl.value = saved?.apiUrl || DEFAULT_API_URL;
});

function getData(): IProviderUpdateRequest {
  return {
    apiUrl: apiUrl.value,
    model: null
  };
}

defineExpose({
  getData
});
</script>

<style scoped lang="scss" src="./CoboldCPPOptions.scss"></style>

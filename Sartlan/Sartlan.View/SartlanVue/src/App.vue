<template>
  <IndexPage class="font-color" />
</template>

<script setup lang="ts">
import IndexPage from "@/modules/main/IndexPage/IndexPage.vue";
import { onMounted } from "vue";
import { useProvidersStore } from "@/shared/stores/providersStore.ts";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";

const providersStore = useProvidersStore();
const toaster = useToaster();

// Provider settings live in the database, so the app reads them on start.
onMounted(async () => {
  const loaded = await providersStore.loadProviders();

  if (loaded.isFailure()) {
    toaster.error("Не удалось загрузить настройки провайдеров:", loaded.error.message);
  }
});
</script>

<style scoped lang="scss">

</style>

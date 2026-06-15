<template>
  <IndexPage class="font-color" />
</template>

<script setup lang="ts">
import IndexPage from "@/modules/main/IndexPage/IndexPage.vue";
import { onMounted } from "vue";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";

const store = useProviderSettingsStore();

onMounted(async () => {
  store.initializeFromStorage();
});
</script>

<style scoped lang="scss">

</style>

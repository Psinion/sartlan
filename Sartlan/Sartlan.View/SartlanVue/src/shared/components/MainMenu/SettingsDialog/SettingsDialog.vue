<template>
  <PsiDialog
    :visible="visible"
    @update:visible="$emit('update:visible', $event)"
    @confirm="onConfirm"
    @open="onOpen"
  >
    <div class="settings-dialog">
      <PsiSelect
        label="API Provider"
        :model-value="selectedType"
        :options="apiProviders"
        @update:model-value="onProviderTypeChange"
      />

      <div
        v-if="optionsComponent"
        class="provider-settings"
      >
        <component
          :is="optionsComponent"
          :key="selectedType"
          ref="providerSettingsRef"
          :provider="selectedType"
        />
      </div>
    </div>
  </PsiDialog>
</template>

<script setup lang="ts">
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import PsiDialog from "@/shared/PsiUI/components/PsiDialog/PsiDialog.vue";
import { type PsiSelectIdentifier, type PsiSelectOption } from "@/shared/PsiUI/components/PsiSelect/types.ts";
import { computed, ref } from "vue";
import CoboldCPPOptions from "@/shared/components/MainMenu/SettingsDialog/CoboldCPPOptions/CoboldCPPOptions.vue";
import LMStudioOptions from "@/shared/components/MainMenu/SettingsDialog/LMStudioOptions/LMStudioOptions.vue";
import LlamaCppOptions from "@/shared/components/MainMenu/SettingsDialog/LlamaCppOptions/LlamaCppOptions.vue";
import { useProvidersStore } from "@/shared/stores/providersStore.ts";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { LlmProviderType } from "@/shared/types/providers.ts";
import type { IProviderUpdateRequest } from "@/shared/services/base/IProvidersTypes.ts";

defineProps({
  visible: {
    type: Boolean,
    default: false
  }
});

defineEmits({
  "update:visible": (value: boolean) => true
});

const providersStore = useProvidersStore();
const toaster = useToaster();

const providerSettingsRef = ref<{ getData: () => IProviderUpdateRequest } | null>(null);

const apiProviders: PsiSelectOption<LlmProviderType>[] = [{
  id: LlmProviderType.LlamaCpp,
  label: "llama.cpp"
}, {
  id: LlmProviderType.LmStudio,
  label: "LM Studio"
}, {
  id: LlmProviderType.CoboldCpp,
  label: "CoboldCPP"
}];

const selectedType = ref<LlmProviderType>(LlmProviderType.LlamaCpp);

const optionsComponent = computed(() => {
  switch (selectedType.value) {
    case LlmProviderType.LlamaCpp: return LlamaCppOptions;
    case LlmProviderType.LmStudio: return LMStudioOptions;
    case LlmProviderType.CoboldCpp: return CoboldCPPOptions;
    default: return null;
  }
});

function onProviderTypeChange(value: PsiSelectIdentifier | undefined) {
  selectedType.value = Number(value) as LlmProviderType;
}

async function onOpen() {
  const loaded = await providersStore.loadProviders();

  if (loaded.isFailure()) {
    toaster.error("Не удалось загрузить настройки провайдеров:", loaded.error.message);
    return;
  }

  selectedType.value = providersStore.currentProvider?.type ?? LlmProviderType.LlamaCpp;
}

// Saving also makes the provider current, as it did when the settings lived in the browser.
async function onConfirm() {
  const settings = providerSettingsRef.value?.getData();

  if (!settings) {
    return;
  }

  const saved = await providersStore.saveProvider(selectedType.value, settings);

  if (saved.isFailure()) {
    toaster.error("Не удалось сохранить настройки провайдера:", saved.error.message);
    return;
  }

  const current = await providersStore.setCurrentProvider(saved.value.type);

  if (current.isFailure()) {
    toaster.error("Не удалось сделать провайдер текущим:", current.error.message);
  }
}
</script>

<style scoped lang="scss" src="./SettingsDialog.scss"></style>

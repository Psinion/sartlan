<template>
  <PsiDialog
    :visible="visible"
    @update:visible="$emit('update:visible', $event)"
    @confirm="onConfirm"
    @open="onOpen"
  >
    <div class="settings-dialog">
      <PsiSelect
        v-model="currentProvider"
        label="API Provider"
        :options="apiProviders"
      />

      <div
        v-if="currentProvider"
        class="provider-settings"
      >
        <component
          :is="currentOptionsComponent"
          ref="providerSettingsRef"
          :provider="currentProvider"
        />
      </div>
    </div>
  </PsiDialog>
</template>

<script setup lang="ts">
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import PsiDialog from "@/shared/PsiUI/components/PsiDialog/PsiDialog.vue";
import type { PsiSelectOption } from "@/shared/PsiUI/components/PsiSelect/types.ts";
import { computed, ref } from "vue";
import CoboldCPPOptions from "@/shared/components/MainMenu/SettingsDialog/CoboldCPPOptions/CoboldCPPOptions.vue";
import { useProviderSettingsStore } from "@/shared/stores/providerSettingsStore.ts";
import { storeToRefs } from "pinia";
import type { ProviderType } from "@/shared/types/providerSettings.ts";
import LMStudioOptions from "@/shared/components/MainMenu/SettingsDialog/LMStudioOptions/LMStudioOptions.vue";
import LlamaCppOptions from "@/shared/components/MainMenu/SettingsDialog/LlamaCppOptions/LlamaCppOptions.vue";

const props = defineProps({
  visible: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  "update:visible": (value: boolean) => true
});

const providerSettingsStore = useProviderSettingsStore();

const providerSettingsRef = ref();

const { isCurrentProviderConfigured } = storeToRefs(providerSettingsStore);

const apiProviders: PsiSelectOption<ProviderType>[] = [{
  id: "coboldcpp",
  label: "CoboldCPP"
},
{
  id: "lmstudio",
  label: "LM Studio"
},
{
  id: "llamacpp",
  label: "llama.cpp"
}
];

const currentProvider = ref<ProviderType>();

const currentOptionsComponent = computed(() => {
  switch (currentProvider.value) {
    case "coboldcpp": return CoboldCPPOptions;
    case "lmstudio": return LMStudioOptions;
    case "llamacpp": return LlamaCppOptions;
    default: return null;
  }
});

function onOpen() {
  currentProvider.value = providerSettingsStore.currentProvider ?? undefined;
}

const onConfirm = () => {
  if (!currentProvider.value || !providerSettingsRef.value) {
    return;
  }

  providerSettingsStore.setSettings(currentProvider.value, providerSettingsRef.value.getData());
};
</script>

<style scoped lang="scss" src="./SettingsDialog.scss"></style>

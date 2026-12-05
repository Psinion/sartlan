<template>
  <section class="model-picker">
    <PsiSelect
      v-if="hasModelList"
      v-model="model"
      label="Model"
      :options="modelOptions"
    />
    <PsiInput
      v-else
      v-model="model"
      label="Model"
    />

    <div class="model-picker__footer">
      <PsiButton
        :disabled="isLoading"
        @click="loadModels"
      >
        {{ isLoading ? "Loading…" : "Update models" }}
      </PsiButton>

      <span
        v-if="hint"
        class="hint-regular model-picker__hint"
      >{{ hint }}</span>
    </div>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch, type PropType } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import { type PsiSelectOption } from "@/shared/PsiUI/components/PsiSelect/types.ts";
import { ProviderFactory } from "@/shared/types/providers/ProviderFactory.ts";
import type { ProviderType } from "@/shared/types/providerSettings.ts";

const props = defineProps({
  provider: {
    type: String as PropType<ProviderType>,
    required: true
  },
  // The URL currently held in the settings dialog, which may not be saved yet.
  apiUrl: {
    type: String,
    default: ""
  },
  modelValue: {
    type: String as PropType<string | undefined>,
    default: undefined
  }
});

const emit = defineEmits({
  "update:modelValue": (value: string | undefined) => true
});

const modelIds = ref<string[]>([]);
const isLoading = ref(false);
const hint = ref("");
const hasTriedToLoad = ref(false);

const model = computed({
  get: () => props.modelValue,
  set: (value: string | undefined) => emit("update:modelValue", value)
});

const hasModelList = computed(() => modelIds.value.length > 0);

const modelOptions = computed<PsiSelectOption<string>[]>(() => {
  const ids = [...modelIds.value];

  // A saved model the server no longer serves must stay selectable.
  if (props.modelValue && !ids.includes(props.modelValue)) {
    ids.unshift(props.modelValue);
  }

  return [
    { id: "", label: "Server default model" },
    ...ids.map(id => ({ id, label: id }))
  ];
});

async function loadModels() {
  if (isLoading.value) {
    return;
  }

  if (!props.apiUrl.trim()) {
    hint.value = "Укажите URL сервера, чтобы получить список моделей.";
    return;
  }

  isLoading.value = true;
  hint.value = "";

  const provider = ProviderFactory.create(props.provider);
  provider.initialise();

  if (!provider.listModels) {
    hint.value = `${provider.getName()} не отдаёт список моделей — впишите модель вручную.`;
    isLoading.value = false;
    return;
  }

  const result = await provider.listModels(props.apiUrl);

  result.match(
    (ids) => {
      modelIds.value = ids;
      hasTriedToLoad.value = true;

      if (ids.length === 0) {
        hint.value = "Сервер не сообщил ни одной модели — впишите модель вручную.";
      }
    },
    (error) => {
      hint.value = `Список моделей недоступен: ${error.message}. Впишите модель вручную.`;
    }
  );

  isLoading.value = false;
}

// The parent fills apiUrl after this component mounts, so the first load waits for it.
watch(
  () => props.apiUrl,
  (url) => {
    if (hasTriedToLoad.value || !url?.trim()) {
      return;
    }

    hasTriedToLoad.value = true;
    void loadModels();
  },
  { immediate: true }
);

defineExpose({
  loadModels
});
</script>

<style scoped lang="scss" src="./ModelPicker.scss"></style>

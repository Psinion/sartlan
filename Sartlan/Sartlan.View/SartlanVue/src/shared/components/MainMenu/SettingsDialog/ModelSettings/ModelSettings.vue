<template>
  <section class="model-settings">
    <PsiInputNumeric
      v-model="temperature"
      label="Temperature"
      :min="0"
      :max="2"
    />

    <PsiInputNumeric
      v-model="topK"
      label="Top K"
      :min="0"
    />

    <PsiInputNumeric
      v-model="topP"
      label="Top P"
      :min="0"
      :max="1"
    />

    <PsiInputNumeric
      v-model="minP"
      label="Min P"
      :min="0"
      :max="1"
    />

    <PsiInputNumeric
      v-model="repeatPenalty"
      label="Repeat penalty"
      :min="1"
      :max="2"
    />

    <PsiInputNumeric
      v-model="maxTokens"
      label="Max tokens"
      :min="1"
    />

    <PsiInputNumeric
      v-model="contextTailBudgetChars"
      label="Context tail, chars"
      :min="0"
    />

    <PsiInputNumeric
      v-model="glossaryScanBatchSize"
      label="Glossary scan, links per request"
      :min="1"
    />

    <PsiToggle
      v-model="thinking"
      active-label="Thinking"
    />

    <span class="hint-regular">
      Пустое поле не отправляется вовсе — сервер использует свой собственный параметр.
      Thinking отправляется всегда, пустое значение значит «выключено».
    </span>

    <span class="hint-regular">
      Context tail — сколько символов предыдущего звена передаётся модели, чтобы род, имена и
      обращение не менялись от куска к куску.
    </span>

    <span class="hint-regular">
      Glossary scan — сколько звеньев один запрос к модели сканирует для глоссария. Больше — меньше
      запросов и быстрее проход, но заметки становятся общими для целого батча.
    </span>

    <div
      v-if="recommendedScanBatchSize"
      class="scan-recommendation"
    >
      <span class="hint-regular">
        Ориентир: при Max tokens {{ maxTokens }} безопасно брать ≈{{ recommendedScanBatchSize }} звена
        в батче. Оценка грубая и с запасом: звено ~900 токенов, обвязка запроса и ответ ещё ~1000,
        плюс пятая окна в резерве — точного токенайзера в приложении нет, ошибаемся в безопасную
        сторону.
      </span>
      <PsiButton
        variant="secondary"
        :scale="0.85"
        @click="applyRecommendedScanBatchSize"
      >
        Подставить
      </PsiButton>
    </div>

    <span
      v-if="isLmStudio"
      class="hint-regular"
    >
      Top K, Min P, Repeat penalty и Max tokens читает только llama.cpp: LM Studio берёт их из
      своих настроек, а лимит токенов в LM Studio обрывает перевод.
    </span>
  </section>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, type PropType } from "vue";
import PsiInputNumeric from "@/shared/PsiUI/components/PsiInputNumeric/PsiInputNumeric.vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import { useProvidersStore } from "@/shared/stores/providersStore.ts";
import {
  DEFAULT_MODEL_SETTINGS,
  type IProviderModelSettings,
  LlmProviderType
} from "@/shared/types/providers.ts";

const props = defineProps({
  provider: {
    type: Number as PropType<LlmProviderType>,
    required: true
  }
});

const providersStore = useProvidersStore();

const temperature = ref<number | undefined>();
const topK = ref<number | undefined>();
const topP = ref<number | undefined>();
const minP = ref<number | undefined>();
const repeatPenalty = ref<number | undefined>();
const maxTokens = ref<number | undefined>();
const contextTailBudgetChars = ref<number | undefined>();
const glossaryScanBatchSize = ref<number | undefined>();
const thinking = ref<boolean>(false);

const isLmStudio = computed<boolean>(() => props.provider === LlmProviderType.LmStudio);

// Max tokens doubles as the server-window figure the person typed in; the guide stays deliberately
// pessimistic — the app never sees real token counts, so a smaller batch than the window allows is
// the harmless direction.
const recommendedScanBatchSize = computed<number | null>(() => {
  const windowTokens = maxTokens.value;

  if (!windowTokens) {
    return null;
  }

  return Math.max(1, Math.floor((windowTokens * 0.85 - 1000) / 900));
});

function applyRecommendedScanBatchSize() {
  if (recommendedScanBatchSize.value) {
    glossaryScanBatchSize.value = recommendedScanBatchSize.value;
  }
}

onMounted(() => {
  // A provider kind that has never been saved starts from the sampling the app measured.
  const saved = providersStore.providerFor(props.provider) ?? DEFAULT_MODEL_SETTINGS;

  temperature.value = saved.temperature ?? undefined;
  topK.value = saved.topK ?? undefined;
  topP.value = saved.topP ?? undefined;
  minP.value = saved.minP ?? undefined;
  repeatPenalty.value = saved.repeatPenalty ?? undefined;
  maxTokens.value = saved.maxTokens ?? undefined;
  contextTailBudgetChars.value = saved.contextTailBudgetChars;
  glossaryScanBatchSize.value = saved.glossaryScanBatchSize;
  thinking.value = saved.thinking ?? false;
});

function getSettings(): IProviderModelSettings {
  return {
    temperature: temperature.value ?? null,
    topK: topK.value ?? null,
    topP: topP.value ?? null,
    minP: minP.value ?? null,
    repeatPenalty: repeatPenalty.value ?? null,
    maxTokens: maxTokens.value ?? null,
    thinking: thinking.value,
    contextTailBudgetChars: contextTailBudgetChars.value ?? DEFAULT_MODEL_SETTINGS.contextTailBudgetChars,
    glossaryScanBatchSize: glossaryScanBatchSize.value ?? DEFAULT_MODEL_SETTINGS.glossaryScanBatchSize
  };
}

defineExpose({
  getSettings
});
</script>

<style scoped lang="scss" src="./ModelSettings.scss"></style>

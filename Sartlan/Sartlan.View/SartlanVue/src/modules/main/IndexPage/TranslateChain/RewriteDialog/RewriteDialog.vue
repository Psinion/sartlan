<template>
  <PsiDialog
    :visible="visible"
    size="M"
    @update:visible="$emit('update:visible', $event)"
    @open="onOpen"
  >
    <template #header>
      Переделка выделенного куска
    </template>

    <div class="rewrite-dialog">
      <div class="selected">
        <span class="caption-regular">Выделено в переводе</span>
        <p class="selected-text">
          {{ selection }}
        </p>
      </div>

      <PsiTextarea
        v-model="direction"
        label="Что не так и как править — можно оставить пустым"
        height="70px"
      />

      <div
        v-if="variants.length > 0"
        class="variants"
      >
        <div
          v-for="(variant, index) in variants"
          :key="`${index}-${variant.fragment}`"
          class="variant"
        >
          <div class="variant-head">
            <span class="caption-regular">Вариант {{ index + 1 }}</span>

            <PsiButton
              variant="primary"
              size="small"
              @click="onApplyClick(variant)"
            >
              Применить
            </PsiButton>
          </div>

          <p class="variant-text">
            {{ variant.fragment }}
          </p>

          <ul
            v-if="variant.verdict.length > 0"
            class="variant-verdict"
          >
            <li
              v-for="finding in variant.verdict"
              :key="finding.code"
              :class="finding.severity === TranslationCheckSeverity.Violation ? 'violation' : 'warning'"
            >
              {{ finding.message }}
            </li>
          </ul>

          <p
            v-else
            class="variant-clean hint-regular"
          >
            Проверки не находят в этом варианте ничего.
          </p>
        </div>
      </div>

      <p
        v-else-if="!loading"
        class="hint-regular"
      >
        Вариантов пока нет.
      </p>
    </div>

    <template #footer>
      <PsiButton @click="$emit('update:visible', false)">
        Закрыть
      </PsiButton>

      <PsiButton
        variant="primary"
        :loading="loading"
        :disabled="loading"
        @click="askAnother"
      >
        Ещё
      </PsiButton>
    </template>
  </PsiDialog>
</template>

<script setup lang="ts">
import { ref } from "vue";
import PsiDialog from "@/shared/PsiUI/components/PsiDialog/PsiDialog.vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { TranslationCheckSeverity, type IRewriteResult } from "@/shared/types";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";

const props = defineProps({
  visible: {
    type: Boolean,
    default: false
  },
  chainLinkId: {
    type: Number,
    required: true
  },
  translation: {
    type: String,
    default: ""
  },
  selection: {
    type: String,
    default: ""
  },
  selectionStart: {
    type: Number,
    default: -1
  }
});

const emit = defineEmits({
  "update:visible": (value: boolean) => true,
  "apply": (fragment: string) => true
});

// Сколько вариантов держим: третий обычно уже повторяет первые два.
const MAX_VARIANTS = 3;

// Варианты живут в памяти страницы, пока это окно открыто для этого выделения: закрыл и открыл на том
// же месте — те же варианты. Бэкенд не хранит ничего, пока человек не применит вариант.
const memory = new Map<string, IRewriteResult[]>();

const variants = ref<IRewriteResult[]>([]);
const direction = ref("");
const loading = ref(false);

const projectsStore = useProjectsStore();
const toaster = useToaster();

function memoryKey(): string {
  return `${props.chainLinkId}:${props.selectionStart}:${props.selection.length}`;
}

function onOpen() {
  direction.value = "";
  variants.value = memory.get(memoryKey()) ?? [];

  // Первый вариант заказывается сам; «Ещё» — это уже человек просит другой.
  if (variants.value.length === 0) {
    void askAnother();
  }
}

// Один запрос — один вариант. Ошибка не меняет ничего из уже написанного в звене.
async function askAnother() {
  if (loading.value) {
    return;
  }

  loading.value = true;

  const asked = direction.value.trim();

  const result = await projectsStore.rewriteChainLink(props.chainLinkId, {
    translation: props.translation,
    selection: props.selection,
    selectionStart: props.selectionStart >= 0 ? props.selectionStart : undefined,
    direction: asked.length > 0 ? asked : null,
    alreadyTried: variants.value.map(variant => variant.fragment)
  });

  loading.value = false;

  result.matchObjective({
    success: (value) => {
      variants.value = [...variants.value, value].slice(-MAX_VARIANTS);
      memory.set(memoryKey(), variants.value);
    },
    failure: error => toaster.error("Не удалось переделать фрагмент:", error.message)
  });
}

// Применить — обычная правка звена: вердикт пересчитают проверки, а не этот диалог.
function onApplyClick(variant: IRewriteResult) {
  emit("apply", variant.fragment);
  emit("update:visible", false);
}
</script>

<style scoped lang="scss" src="./RewriteDialog.scss"></style>

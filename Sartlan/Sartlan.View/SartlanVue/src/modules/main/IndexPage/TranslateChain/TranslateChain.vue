<template>
  <div class="translate-chain">
    <div class="chain-header">
      <div class="chain-title">
        <span>Цепочка переводов</span>
        <span class="chain-stats hint-regular">
          {{ translatedCount }}/{{ chains.length }} переведено
        </span>

        <PsiButton
          variant="primary"
          size="small"
          :disabled="translateAllLoading || chains.length == 0"
          @click="clearAllChains"
        >
          Очистить всё
        </PsiButton>
      </div>

      <div class="chain-actions">
        <PsiButton
          variant="secondary"
          size="small"
          :disabled="translateAllLoading"
          icon="left"
          @click="importTextDialog = true"
        >
          Импорт
        </PsiButton>

        <PsiButton
          variant="secondary"
          size="small"
          :disabled="translateAllLoading"
          icon="plus"
          @click="onAddLink"
        >
          Добавить звено
        </PsiButton>
        <PsiButton
          variant="primary"
          size="small"
          :loading="translateAllLoading"
          :disabled="translateAllLoading || untranslatedLinks.length === 0"
          @click="onTranslateAllClick"
        >
          Начать перевод
        </PsiButton>
      </div>
    </div>

    <div
      v-if="chains && chains.length > 0"
      class="chain-scroll"
    >
      <div class="chain-links">
        <div
          v-for="(link, index) in chains"
          :key="link.id"
          class="chain-link"
          :class="{
            'selected': selectedLinkId === link.id,
            'empty': !link.translate,
            'translated': link.translate && !link.isLoading,
            'loading': link.isLoading
          }"
          @click="selectLink(link.id)"
        >
          <div class="link-header">
            <span class="link-number">#{{ index + 1 }}</span>
            <div class="link-status">
              <div
                v-if="link.duration"
                class="duration hint-regular"
              >
                {{ link.duration / 1000 }}с
              </div>

              <div
                v-if="link.isLoading"
                class="spinner"
              />
              <div
                v-else-if="link.translate"
                class="status-badge done"
              >
                ✓
              </div>
              <div
                v-else
                class="status-badge pending"
              >
                ○
              </div>
            </div>
          </div>
          <div class="link-preview">
            <div class="preview-original">
              {{ truncateText(link.original, 50) || 'Нет текста' }}
            </div>
            <div class="preview-translate">
              {{ truncateText(link.translate, 50) || 'Ожидает перевода' }}
            </div>
          </div>
        </div>
      </div>
    </div>

    <div
      v-if="selectedLink"
      class="link-editor"
    >
      <div class="editor-header">
        <h4>
          Редактирование звена #{{ selectedLinkIndex + 1 }}
          <PsiButton
            variant="primary"
            size="small"
            :loading="selectedLink.isLoading"
            :disabled="selectedLink.isLoading"
            @click="clearChain"
          >
            Очистить
          </PsiButton>
        </h4>

        <div class="actions">
          <PsiButton
            variant="primary"
            size="small"
            :loading="selectedLink.isLoading"
            :disabled="selectedLink.isLoading"
            @click="saveCurrentLink"
          >
            Сохранить
          </PsiButton>
          <PsiButton
            variant="primary"
            size="small"
            :loading="selectedLink.isLoading"
            :disabled="selectedLink.isLoading || !selectedLink.original"
            @click="onTranslateSingleClick"
          >
            {{ selectedLink.isLoading ? 'Перевод...' : 'Перевести звено' }}
          </PsiButton>
        </div>
      </div>
      <div class="fields">
        <PsiTextarea
          v-model="selectedLink.original"
          label="Оригинал"
          :disabled="selectedLink.isLoading"
          height="calc(100vh - 456px)"
        />
        <PsiTextarea
          v-model="selectedLink.translate"
          label="Перевод"
          :disabled="selectedLink.isLoading"
          height="calc(100vh - 456px)"
        />
      </div>
    </div>

    <div
      v-else-if="chains.length === 0"
      class="empty-state"
    >
      <h3>Нет звеньев в цепочке</h3>
      <PsiButton
        variant="primary"
        @click="onAddLink"
      >
        Создать первое звено
      </PsiButton>
    </div>

    <ImportTextDialog
      v-model:visible="importTextDialog"
      @submit="chains = $event"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import { useLLMProvider } from "@/shared/composables/useLLMProvider.js";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { ChainLinkStatus, type IProjectChainLink } from "@/shared/types";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { IChainLinkUpdateRequest } from "@/shared/services/base/IChainLinksTypes.ts";
import ImportTextDialog from "@/modules/main/IndexPage/TranslateChain/ImportTextDialog/ImportTextDialog.vue";

const toaster = useToaster();
const projectsStore = useProjectsStore();
const { generate } = useLLMProvider();

const chainsLoading = ref(false);
const chains = ref<IProjectChainLink[]>([]);
const selectedLinkId = ref<number | null>(null);
const translateAllLoading = ref(false);

const importTextDialog = ref(false);

// Столько попыток перевести одно звено, дальше цепочка останавливается
const translateAttempts = 2;

const selectedLink = computed(() => {
  if (!selectedLinkId.value) return null;
  return chains.value.find(link => link.id === selectedLinkId.value);
});

const selectedLinkIndex = computed(() => {
  if (!selectedLinkId.value) return -1;
  return chains.value.findIndex(link => link.id === selectedLinkId.value);
});

const translatedCount = computed(() => {
  return chains.value.filter(link => link.translate && !link.isLoading).length;
});

const untranslatedLinks = computed(() => {
  return chains.value.filter(link => !link.translate && !link.isLoading);
});

const currentProjectId = computed(() => projectsStore.selectedProject?.id);

async function createEmptyLink(orderIndex?: number): Promise<OperationResult<IProjectChainLink>> {
  const projectId = currentProjectId.value;
  if (!projectId) {
    return Result.failure("Проект не выбран");
  }

  return await projectsStore.createChainLink({
    projectId: projectId,
    orderIndex: orderIndex ?? chains.value.length
  });
}

async function onAddLink() {
  (await createEmptyLink()).matchObjective({
    success: (value) => {
      const newLink = value;
      chains.value.push(newLink);
      selectedLinkId.value = newLink.id;
    },
    failure: error => toaster.error("Ошибка создания звена:", error.message)
  });
}

function selectLink(id: number) {
  if (chains.value.find(link => link.id === id)?.isLoading) return;
  selectedLinkId.value = id;
}

async function saveCurrentLink() {
  if (!selectedLinkId.value || !selectedLink.value) {
    return;
  }

  const link = selectedLink.value;
  await updateChainLink(link.id, {
    original: link.original ?? null,
    translate: link.translate ?? null,
    status: link.translate ? ChainLinkStatus.Completed : ChainLinkStatus.Pending,
    orderIndex: link.orderIndex,
    duration: link.duration
  });
}

async function updateChainLink(linkId: number, payload: IChainLinkUpdateRequest) {
  await Result.withLoading(() => projectsStore.updateChainLink(linkId, payload), chainsLoading, {
    success: () => toaster.success("Звено сохранено"),
    failure: error => toaster.error("Ошибка при изменении звена:", error.message)
  });
}

async function loadChainsByProject() {
  if (!currentProjectId.value) return;

  await Result.withLoading(() => projectsStore.getChainLinksByProjectList(currentProjectId.value!), chainsLoading, {
    success: (dbLinks) => {
      chains.value = dbLinks;

      if (chains.value.length > 0 && !selectedLinkId.value) {
        selectedLinkId.value = chains.value[0].id;
      }
    },
    failure: error => toaster.error("Ошибка загрузки цепочки:", error.message)
  });
}

// Перевод одного звена: две попытки, после них звено остаётся с ошибкой
async function translateLink(link: IProjectChainLink): Promise<boolean> {
  if (!link.original || link.isLoading) {
    return false;
  }

  link.isLoading = true;

  for (let attempt = 1; attempt <= translateAttempts; attempt++) {
    const startedAt = Date.now();

    await saveStatus(link, ChainLinkStatus.Translating);

    const result = await generate({
      messages: [
        { role: "system", content: projectsStore.selectedProject?.systemPrompt ?? "" },
        { role: "system", content: projectsStore.selectedProject?.glossary ?? "" },
        { role: "user", content: link.original }
      ],
      maxContextLength: 12288,
      maxTokens: 32000,
      temperature: 0.7
    });

    if (!result.error) {
      const duration = Date.now() - startedAt;
      const translate = result.value.replace(/^[sS]*?<channel|>/, "");

      await updateChainLink(link.id, {
        orderIndex: link.orderIndex,
        original: link.original,
        translate: translate,
        status: ChainLinkStatus.Completed,
        duration: duration
      });

      link.translate = translate;
      link.status = ChainLinkStatus.Completed;
      link.duration = duration;
      link.isLoading = false;

      return true;
    }

    toaster.error(`Ошибка перевода (попытка ${attempt} из ${translateAttempts}):`, result.error.message);
  }

  await saveStatus(link, ChainLinkStatus.Error);

  link.status = ChainLinkStatus.Error;
  link.isLoading = false;

  return false;
}

// Статусы перевода пишутся без тостов и без спинонера списка
async function saveStatus(link: IProjectChainLink, status: ChainLinkStatus) {
  link.status = status;

  await projectsStore.updateChainLink(link.id, {
    orderIndex: link.orderIndex,
    original: link.original ?? null,
    translate: link.translate ?? null,
    status: status,
    duration: link.duration
  });
}

// Перевод выбранного звена
async function onTranslateSingleClick() {
  if (!selectedLink.value) return;
  await translateLink(selectedLink.value);
}

async function onTranslateAllClick() {
  if (translateAllLoading.value) return;

  translateAllLoading.value = true;

  const linksToTranslate = [...untranslatedLinks.value];

  for (const link of linksToTranslate) {
    if (!link.translate && !link.isLoading && !(await translateLink(link))) {
      toaster.error("Перевод цепочки остановлен.");
      break;
    }
  }

  translateAllLoading.value = false;
}

// Обрезка текста для предпросмотра
function truncateText(text: string, maxLength: number): string {
  if (!text) return "";
  if (text.length <= maxLength) return text;
  return text.slice(0, maxLength) + "...";
}

async function clearAllChains() {
  if (!chains.value) {
    return;
  }

  for (const link of chains.value) {
    if (link.original || link.translate) {
      link.original = "";
      link.translate = "";
      link.duration = null;
      await updateChainLink(link.id, {
        original: "",
        translate: "",
        duration: null,
        status: ChainLinkStatus.Pending,
        orderIndex: link.orderIndex
      });
    }
  }
}

function clearChain() {
  if (!selectedLink.value) {
    return;
  }

  selectedLink.value.original = "";
  selectedLink.value.translate = "";
}

// Следим за изменением проекта
watch(currentProjectId, async (newId, oldId) => {
  if (newId !== oldId) {
    await loadChainsByProject();
  }
});

// Инициализация
onMounted(async () => {
  await loadChainsByProject();
});
</script>

<style scoped lang="scss" src="./TranslateChain.scss"></style>

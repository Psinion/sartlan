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
          :disabled="translateAllLoading"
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
          Перевести все
        </PsiButton>
      </div>
    </div>

    <div class="chain-scroll">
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
      <p>Нет звеньев в цепочке</p>
      <PsiButton
        variant="primary"
        @click="onAddLink"
      >
        Создать первое звено
      </PsiButton>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import { useLLMProvider } from "@/shared/composables/useLLMProvider.js";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { generateId } from "@/shared/utils/helpers/generators.ts";
import { IProjectChain } from "@/shared/types";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";

const toaster = useToaster();
const projectsStore = useProjectsStore();
const { generate } = useLLMProvider();

const chains = ref<IProjectChain[]>([]);
const selectedLinkId = ref<string | null>(null);
const translateAllLoading = ref(false);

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

const currentProjectId = computed(() => projectsStore.selectedProjectItem?.id);

async function createEmptyLink(orderIndex?: number): Promise<IProjectChain> {
  const projectId = currentProjectId.value;
  if (!projectId) throw new Error("No project selected");

  const newLink: Omit<IProjectChain, "createdAt" | "updatedAt" | "isLoading"> = {
    id: generateId(),
    projectId: projectId,
    original: "",
    translate: "",
    status: "pending",
    orderIndex: orderIndex ?? chains.value.length
  };

  const createdLink = await window.filesProvider.createChainLink(newLink);

  return {
    ...createdLink,
    isLoading: false
  };
}

async function onAddLink() {
  try {
    const newLink = await createEmptyLink();
    chains.value.push(newLink);
    selectedLinkId.value = newLink.id;
  }
  catch (error) {
    toaster.error("Ошибка создания звена:", error);
  }
}

function selectLink(id: string) {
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
    status: link.translate ? "completed" : "pending"
  });
}

async function updateChainLink(linkId: string, updates: Partial<Omit<IProjectChain, "id" | "projectId" | "createdAt" | "updatedAt" | "isLoading">>) {
  try {
    await window.filesProvider.updateChainLink(linkId, updates);
  }
  catch (error) {
    toaster.error("Ошибка обновления звена:", error);
  }
}

// Загрузка цепочки из файла
async function loadChainsFromFile() {
  if (!currentProjectId.value) return;

  try {
    const dbLinks = await window.filesProvider.getChainLinksByProject(currentProjectId.value);

    if (dbLinks && dbLinks.length > 0) {
      console.log(dbLinks);
      chains.value = dbLinks.map(link => ({
        ...link,
        isLoading: false,
        createdAt: new Date(link.createdAt),
        updatedAt: new Date(link.updatedAt)
      }));

      if (chains.value.length > 0 && !selectedLinkId.value) {
        selectedLinkId.value = chains.value[0].id;
      }
    }
    else if (chains.value.length === 0) {
      // Создаем одно звено по умолчанию
      const defaultLink = await createEmptyLink(0);
      chains.value = [defaultLink];
      selectedLinkId.value = defaultLink.id;
    }
  }
  catch (error) {
    toaster.error("Ошибка загрузки цепочки:", error);
  }
}

// Перевод одного звена
async function translateLink(link: IProjectChain) {
  if (!link.original || link["isLoading"]) return;

  const start = Date.now();

  link["isLoading"] = true;

  try {
    const result = await generate({
      messages: [
        { role: "system", content: projectsStore.selectedProjectItem?.systemPrompt },
        { role: "system", content: projectsStore.selectedProjectItem?.glossary },
        { role: "user", content: link.original }
      ],
      maxContextLength: 12288,
      maxTokens: 2048,
      temperature: 0.7
    });

    const end = Date.now();
    const duration = end - start;

    const translate = result.replace(/^[\s\S]*?<channel\|>/, "");
    await updateChainLink(link.id, {
      translate: translate,
      status: "completed",
      duration: duration
    });
    link.translate = translate;
    link.status = "completed";
    link.duration = duration;
  }
  catch (error) {
    toaster.error("Ошибка перевода:", error);
    await translateLink(link);
  }
  finally {
    link["isLoading"] = false;
  }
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
    if (!link.translate && !link.isLoading) {
      await translateLink(link);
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
        duration: null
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
    await loadChainsFromFile();
  }
});

// Инициализация
onMounted(async () => {
  await loadChainsFromFile();
});
</script>

<style scoped lang="scss" src="./TranslateChain.scss"></style>

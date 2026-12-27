<template>
  <div class="translate-chain">
    <div class="chain-header">
      <div class="chain-title">
        <span>Цепочка переводов</span>
        <span class="chain-stats hint-regular">
          {{ translatedCount }}/{{ chains.length }} переведено
        </span>

        <span class="chain-stats hint-regular">
          {{ formatDuration(totalDuration) }} всего · {{ formatDuration(averageDuration) }} на звено
        </span>

        <PsiToggle
          v-model="reviewOnly"
          :active-label="`На проверке: ${needsReviewCount}`"
        />

        <PsiButton
          variant="primary"
          size="small"
          :disabled="isRunActive || chains.length == 0"
          @click="clearAllChains"
        >
          Очистить всё
        </PsiButton>
      </div>

      <div class="chain-actions">
        <PsiButton
          variant="secondary"
          size="small"
          :disabled="isRunActive"
          icon="left"
          @click="importTextDialog = true"
        >
          Импорт
        </PsiButton>

        <PsiButton
          variant="secondary"
          size="small"
          :disabled="isRunActive"
          icon="plus"
          @click="onAddLink"
        >
          Добавить звено
        </PsiButton>
        <PsiButton
          variant="primary"
          size="small"
          :loading="runStarting"
          :disabled="isRunActive || runStarting || untranslatedLinks.length === 0"
          @click="onTranslateAllClick"
        >
          Начать перевод
        </PsiButton>
        <PsiButton
          v-if="isRunActive"
          variant="secondary"
          size="small"
          @click="stopRun"
        >
          Остановить
        </PsiButton>
      </div>
    </div>

    <!-- Run принадлежит серверу: страница только смотрит за ним и говорит, что он нашёл. -->
    <p
      v-if="isRunActive"
      class="run-status hint-regular"
    >
      {{ currentRun?.lastError
        ? `Сервер ждёт перед повтором: ${currentRun.lastError}`
        : 'Цепочку переводит сервер — вкладку можно закрыть, перевод не остановится.' }}
    </p>

    <div
      v-if="chains && chains.length > 0"
      class="chain-scroll"
    >
      <div class="chain-links">
        <div
          v-for="link in visibleLinks"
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
            <span class="link-number">#{{ chainNumber(link) }}</span>
            <div class="link-status">
              <div
                v-if="link.duration"
                class="duration hint-regular"
              >
                {{ formatDuration(link.duration) }}
              </div>

              <div
                v-if="link.isLoading"
                class="spinner"
              />
              <div
                v-else-if="link.translate"
                class="status-badge"
                :class="needsReview(link) ? 'review' : 'done'"
              >
                {{ needsReview(link) ? '!' : '✓' }}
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
            v-if="selectedLink.isLoading"
            variant="secondary"
            size="small"
            @click="stopSingleTranslation"
          >
            Стоп
          </PsiButton>
          <PsiButton
            v-else
            variant="primary"
            size="small"
            :disabled="isRunActive || !selectedLink.original"
            @click="onTranslateSingleClick"
          >
            Перевести звено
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
          ref="translateField"
          v-model="selectedLink.translate"
          label="Перевод"
          :disabled="selectedLink.isLoading"
          height="calc(100vh - 456px)"
          @select="onTranslationSelect"
        />
      </div>

      <!-- Выделение в переводе — повод предложить переделку этого куска. Оригинал его не заказывает:
           правят то, что читаешь. -->
      <div
        v-if="selectedSelection"
        class="selection-bar"
      >
        <span class="hint-regular">
          Выделено в переводе: {{ selectedSelection.text.length }} знаков
        </span>

        <PsiButton
          variant="secondary"
          size="small"
          :disabled="isRunActive || selectedLink.isLoading"
          @click="rewriteDialog = true"
        >
          Переделать
        </PsiButton>
      </div>

      <p
        v-if="selectedLink.reattempted"
        class="reattempted hint-regular"
      >
        Переведено не с первой попытки: перевод переписывался по находкам проверок.
      </p>

      <div
        v-if="selectedLink.verdict && selectedLink.verdict.length > 0"
        class="verdict"
        :class="{ dismissed: selectedLink.isReviewed }"
      >
        <div class="verdict-header">
          <span class="caption-regular">Проверки нашли:</span>

          <PsiButton
            variant="secondary"
            size="small"
            @click="onDismissVerdictClick(selectedLink)"
          >
            {{ selectedLink.isReviewed ? "Вернуть на проверку" : "Снять с проверки" }}
          </PsiButton>
        </div>

        <ul class="verdict-findings">
          <li
            v-for="finding in selectedLink.verdict"
            :key="finding.code"
            :class="finding.severity === TranslationCheckSeverity.Violation ? 'violation' : 'warning'"
          >
            {{ finding.message }}

            <!-- Находка знает, о каком месте перевода она, и ведёт курсор туда. -->
            <span
              v-if="finding.excerpts && finding.excerpts.length > 0"
              class="finding-excerpts"
            >
              <button
                v-for="(excerpt, index) in finding.excerpts"
                :key="index"
                type="button"
                class="excerpt"
                @click="showExcerpt(excerpt)"
              >
                «{{ excerpt }}»
              </button>
            </span>
          </li>
        </ul>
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

    <RewriteDialog
      v-if="selectedLink"
      v-model:visible="rewriteDialog"
      :chain-link-id="selectedLink.id"
      :translation="selectedLink.translate ?? ''"
      :selection="selectedSelection?.text ?? ''"
      :selection-start="selectedSelection?.start ?? -1"
      @apply="applyVariant"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { ChainLinkStatus, TranslationCheckSeverity, TranslationRunStatus, type IProjectChainLink, type ITranslationRun } from "@/shared/types";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { formatDuration } from "@/shared/utils/duration.ts";
import type { IChainLinkUpdateRequest } from "@/shared/services/base/IChainLinksTypes.ts";
import ImportTextDialog from "@/modules/main/IndexPage/TranslateChain/ImportTextDialog/ImportTextDialog.vue";
import RewriteDialog from "@/modules/main/IndexPage/TranslateChain/RewriteDialog/RewriteDialog.vue";

const toaster = useToaster();
const projectsStore = useProjectsStore();

const chainsLoading = ref(false);
const chains = ref<IProjectChainLink[]>([]);
const selectedLinkId = ref<number | null>(null);
const runStarting = ref(false);

const importTextDialog = ref(false);

// Список можно сузить до звеньев, чей вердикт никто не снимал.
const reviewOnly = ref(false);

// Звено идёт в проверку, когда проверки что-то нашли или когда перевод достался не с первой попытки:
// ответ, который модель переделывала по находкам, стоит перечитать глазами.
function needsReview(link: IProjectChainLink): boolean {
  return ((link.verdict?.length ?? 0) > 0 || link.reattempted) && !link.isReviewed;
}

const needsReviewCount = computed(() => chains.value.filter(needsReview).length);

const visibleLinks = computed(() => reviewOnly.value
  ? chains.value.filter(needsReview)
  : chains.value);

// Номер звена — его место в цепочке, а не позиция в отфильтрованном списке.
function chainNumber(link: IProjectChainLink): number {
  return chains.value.indexOf(link) + 1;
}

// Снять вердикт — признать находки и убрать звено из проверки; текст перевода при этом не меняется.
async function onDismissVerdictClick(link: IProjectChainLink) {
  const result = link.isReviewed
    ? await projectsStore.restoreVerdict(link.id)
    : await projectsStore.dismissVerdict(link.id);

  result.matchObjective({
    success: (value) => {
      link.isReviewed = value.isReviewed;
      link.updatedAt = value.updatedAt;
    },
    failure: error => toaster.error("Не удалось изменить статус проверки:", error.message)
  });
}

// «Перевести всё» — Run на сервере: страница его запускает, останавливает и следит за ним.
// На странице больше не висит открытого запроса, и закрытая вкладка не останавливает перевод.
const currentRun = ref<ITranslationRun | null>(null);

const isRunActive = computed(() => currentRun.value?.status === TranslationRunStatus.Running);

// Один ручной запрос перевода единственного звена — вот у него контроллер есть.
let singleLinkController: AbortController | null = null;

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

// Длительность считается по всей цепочке: бэкенд уже сложил в Duration все попытки звена,
// и есть она только у звена с переводом.
const linksWithDuration = computed(() => chains.value.filter(link => link.translate));

const totalDuration = computed(() => {
  return linksWithDuration.value.reduce((sum, link) => sum + (link.duration ?? 0), 0);
});

const averageDuration = computed(() => {
  return linksWithDuration.value.length === 0 ? 0 : totalDuration.value / linksWithDuration.value.length;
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
  selectedSelection.value = null;
  rewriteDialog.value = false;
  savedLinkSnapshot.value = snapshotOf(chains.value.find(link => link.id === id)!);
}

// Выделение в поле перевода — тот кусок, для которого человек может попросить переделку.
interface ISelection {
  start: number;
  end: number;
  text: string;
}

const translateField = ref<InstanceType<typeof PsiTextarea> | null>(null);
const selectedSelection = ref<ISelection | null>(null);
const rewriteDialog = ref(false);

function onTranslationSelect(start: number, end: number) {
  const text = selectedLink.value?.translate ?? "";
  const from = Math.max(0, Math.min(start, end));
  const to = Math.min(text.length, Math.max(start, end));

  selectedSelection.value = to > from ? { start: from, end: to, text: text.slice(from, to) } : null;
}

// Находка знает, о каком месте перевода она говорит, и ведёт туда курсор. Кусок ищется заново каждый
// раз: перевод после находки мог быть правлен, и тогда указателя больше нет.
function showExcerpt(excerpt: string) {
  const text = selectedLink.value?.translate ?? "";
  const at = text.indexOf(excerpt);

  if (at < 0) {
    toaster.neutral("Это место уже изменено — находка больше не находится в переводе.");
    return;
  }

  translateField.value?.selectRange(at, at + excerpt.length);
}

// Принятый вариант становится переводом через обычную правку звена: вердикт пересчитывают проверки,
// а не диалог переделки.
function applyVariant(fragment: string) {
  const link = selectedLink.value;
  const selection = selectedSelection.value;

  if (!link || !selection) {
    return;
  }

  const text = link.translate ?? "";

  link.translate = text.slice(0, selection.start) + fragment + text.slice(selection.end);
  selectedSelection.value = null;

  void saveCurrentLink();
}

async function saveCurrentLink() {
  if (!selectedLinkId.value || !selectedLink.value) {
    return;
  }

  const link = selectedLink.value;
  await updateChainLink(link.id, {
    original: link.original ?? null,
    translate: link.translate ?? null,
    orderIndex: link.orderIndex
  });
}

async function updateChainLink(linkId: number, payload: IChainLinkUpdateRequest) {
  await Result.withLoading(() => projectsStore.updateChainLink(linkId, payload), chainsLoading, {
    success: (value) => {
      // Правка перевода — это новый перевод: бэкенд пересчитывает вердикт и сбрасывает его снятие.
      const link = chains.value.find(candidate => candidate.id === linkId);

      if (link) {
        link.verdict = value.verdict;
        link.isReviewed = value.isReviewed;
        link.reattempted = value.reattempted;
        link.updatedAt = value.updatedAt;

        // Сохранённое состояние снова совпадает с тем, что на экране.
        if (link.id === selectedLinkId.value) {
          savedLinkSnapshot.value = snapshotOf(link);
        }
      }

      toaster.success("Звено сохранено");
    },
    failure: error => toaster.error("Ошибка при изменении звена:", error.message)
  });
}

// Опрос во время Run перечитывает цепочку, но не должен затирать ручную правку: выбранное звено,
// изменённое со времени последнего сохранения, остаётся таким, каким его видит человек.
const savedLinkSnapshot = ref<{ original: string; translate: string } | null>(null);

function snapshotOf(link: IProjectChainLink) {
  return { original: link.original ?? "", translate: link.translate ?? "" };
}

function mergeChains(dbLinks: IProjectChainLink[]) {
  const localById = new Map(chains.value.map(link => [link.id, link]));

  chains.value = dbLinks.map((dbLink) => {
    const local = localById.get(dbLink.id);

    // Новые звенья и те, что сейчас заняты локальным переводом, приходят из бэкенда как есть.
    if (!local || local.isLoading) {
      return dbLink;
    }

    const editedLocally = dbLink.id === selectedLinkId.value
      && savedLinkSnapshot.value !== null
      && ((local.original ?? "") !== savedLinkSnapshot.value.original
        || (local.translate ?? "") !== savedLinkSnapshot.value.translate);

    if (editedLocally) {
      return local;
    }

    local.original = dbLink.original;
    local.translate = dbLink.translate;
    local.status = dbLink.status;
    local.duration = dbLink.duration;
    local.verdict = dbLink.verdict;
    local.isReviewed = dbLink.isReviewed;
    local.reattempted = dbLink.reattempted;
    local.updatedAt = dbLink.updatedAt;

    return local;
  });

  if (chains.value.length > 0 && !selectedLinkId.value) {
    selectLink(chains.value[0].id);
  }
}

async function loadChainsByProject(quiet = false) {
  if (!currentProjectId.value) return;

  await Result.withLoading(() => projectsStore.getChainLinksByProjectList(currentProjectId.value!), chainsLoading, {
    success: dbLinks => mergeChains(dbLinks),
    failure: (error) => {
      // Опрос не должен шуметь тостами, если бэкенд на миг оказался недоступен.
      if (!quiet) {
        toaster.error("Ошибка загрузки цепочки:", error.message);
      }
    }
  });
}

// Одно звено — один запрос: попытки, повторный проход и проверка живут на бэкенде. Не переведённое
// звено бэкенд возвращает в Pending, список показывает то же самое.
async function translateLink(link: IProjectChainLink, signal: AbortSignal): Promise<boolean> {
  if (!link.original || link.isLoading) {
    return false;
  }

  link.isLoading = true;
  link.status = ChainLinkStatus.Translating;

  const result = await projectsStore.translateChainLink(link.id, signal);

  link.isLoading = false;

  if (result.isSuccess()) {
    const translated = result.value;

    link.translate = translated.translate;
    link.status = translated.status;
    link.duration = translated.duration;
    link.verdict = translated.verdict;
    link.isReviewed = translated.isReviewed;
    link.reattempted = translated.reattempted;
    link.updatedAt = translated.updatedAt;

    return true;
  }

  link.status = ChainLinkStatus.Pending;

  // Обрыв по кнопке «Остановить» — не ошибка, сообщать о ней не нужно.
  if (!signal.aborted) {
    toaster.error("Не удалось перевести звено:", result.error.message);
  }

  return false;
}

// Перевод выбранного звена — по-прежнему локальный запрос, который можно оборвать.
async function onTranslateSingleClick() {
  if (!selectedLink.value || isRunActive.value || singleLinkController) return;

  const controller = new AbortController();
  singleLinkController = controller;

  await translateLink(selectedLink.value, controller.signal);

  singleLinkController = null;
}

// Одиночный перевод звена — локальный запрос, его можно оборвать на месте: увидев обрыв,
// бэкенд сам вернёт звено в Pending со старым переводом и ничего не потеряет.
function stopSingleTranslation() {
  singleLinkController?.abort();
}

// «Перевести всё» запускает серверной Run: дальше цепочку ведёт бэкенд, а страница смотрит.
async function onTranslateAllClick() {
  const projectId = currentProjectId.value;
  if (!projectId || isRunActive.value || runStarting.value) return;

  runStarting.value = true;

  (await projectsStore.startTranslationRun(projectId)).matchObjective({
    success: (run) => {
      currentRun.value = run;
      startPolling();
    },
    failure: error => toaster.error("Не удалось начать перевод цепочки:", error.message)
  });

  runStarting.value = false;
}

// Кнопка остановки: бэкенд пишет Run в Stopped и обрывает перевод текущего звена — оно
// возвращается в Pending.
async function stopRun() {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  (await projectsStore.stopTranslationRun(projectId)).matchObjective({
    success: (run) => {
      currentRun.value = run;
      stopPolling();
      toaster.neutral("Перевод остановлен");
      void loadChainsByProject(true);
    },
    failure: error => toaster.error("Не удалось остановить перевод цепочки:", error.message)
  });
}

// Пока Run идёт, страница перечитывает Run и цепочку по таймеру: без сокетов и push.
const pollIntervalMs = 2000;
let pollTimer: ReturnType<typeof setInterval> | null = null;

function startPolling() {
  if (pollTimer !== null) return;

  pollTimer = setInterval(() => void pollRun(), pollIntervalMs);
}

function stopPolling() {
  if (pollTimer === null) return;

  clearInterval(pollTimer);
  pollTimer = null;
}

async function pollRun() {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  (await projectsStore.getCurrentTranslationRun(projectId)).onSuccess((run) => {
    currentRun.value = run;

    if (run.status !== TranslationRunStatus.Running) {
      stopPolling();

      if (run.status === TranslationRunStatus.Completed) {
        toaster.success("Цепочка переведена");
      }
    }
  });

  await loadChainsByProject(true);
}

// Страница, открывшаяся посреди перевода, застав живущий Run, начинает за ним смотреть.
async function loadCurrentRun() {
  stopPolling();
  currentRun.value = null;

  const projectId = currentProjectId.value;
  if (!projectId) return;

  // У проекта, который никогда не переводили целиком, Run просто нет — это не ошибка.
  (await projectsStore.getCurrentTranslationRun(projectId))
    .onSuccess((run) => {
      currentRun.value = run;

      if (run.status === TranslationRunStatus.Running) {
        startPolling();
      }
    });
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
    await loadCurrentRun();
  }
});

// Инициализация
onMounted(async () => {
  await loadChainsByProject();
  await loadCurrentRun();
});

onUnmounted(() => {
  stopPolling();
});
</script>

<style scoped lang="scss" src="./TranslateChain.scss"></style>

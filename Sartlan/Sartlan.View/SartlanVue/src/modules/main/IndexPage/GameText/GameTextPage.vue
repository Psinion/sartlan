<template>
  <div class="game-text">
    <div class="gt-header">
      <div class="gt-title">
        <span>Игровые реплики</span>

        <span class="gt-stats hint-regular">
          {{ summary?.translated ?? translatedCount }}/{{ summary?.total ?? total }} переведено
        </span>

        <PsiToggle
          v-model="reviewOnly"
          :active-label="`На проверке: ${summary?.needsReview ?? needsReviewCount}`"
        />

        <!-- Переведённое с глаз долой: Run и так берёт только непереведённые, этот фильтр — про то,
             что человек видит в таблице. -->
        <PsiToggle
          v-model="pendingOnly"
          active-label="Только непереведённые"
        />
      </div>

      <div class="gt-actions">
        <!-- Формат общий для импорта и экспорта: faraway — файл игры, entries — наш контракт. -->
        <PsiSelect
          label=""
          class="format-select"
          :model-value="format"
          :options="formatOptions"
          @update:model-value="onFormatChange"
        />

        <PsiButton
          variant="secondary"
          size="small"
          @click="contractOpen = !contractOpen"
        >
          Контракт
        </PsiButton>

        <PsiButton
          variant="secondary"
          size="small"
          :disabled="isRunActive || importing"
          icon="left"
          @click="fileInput?.click()"
        >
          Импорт
        </PsiButton>

        <PsiButton
          variant="secondary"
          size="small"
          :disabled="total === 0"
          @click="onExportClick"
        >
          Экспорт
        </PsiButton>

        <!-- Режим у того же запуска: перевод ждёт Pending-строк, перепроверка читает готовые
             по оригиналу и пишет только находки (ADR 0019). -->
        <PsiToggle
          v-model="recheckMode"
          active-label="Перепроверка по оригиналу"
        />

        <PsiButton
          variant="primary"
          size="small"
          :loading="runStarting"
          :disabled="isRunActive || runStarting
            || (recheckMode
              ? (summary?.recheckPending ?? translatedCount) === 0
              : (summary?.untranslated ?? untranslatedCount) === 0)"
          @click="onTranslateAllClick"
        >
          {{ recheckMode ? "Перепроверить по оригиналу" : "Начать перевод" }}
        </PsiButton>

        <PsiButton
          v-if="isRunActive"
          variant="secondary"
          size="small"
          @click="stopRun"
        >
          Остановить
        </PsiButton>

        <!-- Файл выбирается сразу: игровую выгрузку правит скрипт, а не человек в текстовом поле. -->
        <input
          ref="fileInput"
          type="file"
          accept=".json,application/json"
          class="file-input"
          @change="onFileChosen"
        />
      </div>
    </div>

    <!-- Перепроверка без Reference Language молча теряет оригинал — человек должен видеть,
         что сверять она будет только по исходнику. -->
    <p
      v-if="recheckMode && !referenceLanguage"
      class="recheck-hint hint-regular"
    >
      Reference Language не задан — перепроверка сверяет перевод только с исходным текстом, оригинала
      в запросе не будет. Задайте его в настройках проекта.
    </p>

    <!-- Контракт открыт глазами: файл составляет скрипт или агент, и ему нужен образец. -->
    <div
      v-if="contractOpen"
      class="gt-contract"
    >
      <div class="contract-head">
        <span class="hint-bold">Формат «Контракт» — строки как их хранит сервис</span>

        <PsiButton
          variant="secondary"
          size="small"
          @click="copyContract"
        >
          Копировать
        </PsiButton>
      </div>

      <ul class="contract-rules hint-regular">
        <li>строки идут в порядке чтения — сервис их не переставляет;</li>
        <li><code>externalId</code> — ключ строки в игре, обязателен и уникален в файле;</li>
        <li><code>sources</code> — тексты строки по языкам, хотя бы один непустой;</li>
        <li><code>group</code> и <code>speaker</code> — метки сцены и говорящего, сервис их не трактует;</li>
        <li><code>translation</code> — уже готовый перевод, если он есть.</li>
      </ul>

      <pre class="contract-json">{{ CONTRACT_EXAMPLE }}</pre>

      <p class="hint-regular">
        Импорт — кнопка «Импорт» с этим файлом; экспорт возвращает ту же форму с переводом каждой строки.
      </p>
    </div>

    <!-- Run принадлежит серверу: страница только смотрит за ним и говорит, что он нашёл.
         Прогресс — по всей таблице, счётчики приходят с summary, а не со страницы. -->
    <p
      v-if="isRunActive"
      class="run-status hint-regular"
    >
      {{ currentRun?.lastError
        ? `Сервер ждёт перед повтором: ${currentRun.lastError}`
        : runProgressLine }}
    </p>

    <div class="gt-filters">
      <PsiSelect
        v-model="groupFilter"
        label="Группа"
        :options="groupOptions"
      />

      <PsiInput
        v-model="search"
        label="Поиск по загруженной странице"
      />
    </div>

    <div class="gt-scroll">
      <table class="gt-table">
        <thead>
          <tr>
            <th class="col-num">
              №
            </th>
            <th class="col-ext">
              Ключ
            </th>
            <th class="col-speaker">
              Говорящий
            </th>
            <th>Оригинал</th>
            <th>Перевод</th>
            <th class="col-status">
              Состояние
            </th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="{ entry, position } in visibleEntries"
            :key="entry.id"
            :class="{
              'selected': selectedEntryId === entry.id,
              'loading': entry.isLoading,
              'duplicate': entry.duplicateOfId !== null
            }"
            @click="selectEntry(entry)"
          >
            <td class="col-num">
              {{ position }}
            </td>
            <td
              class="col-ext hint-regular"
              :title="entry.externalId"
            >
              {{ entry.externalId }}
            </td>
            <td>{{ entry.speaker || '—' }}</td>
            <td class="cell-src">
              {{ truncate(sourceText(entry), 120) || 'Нет текста' }}

              <!-- Китайский оригинал чанка живёт под основным исходником: если он приехал,
                   он виден прямо в таблице. -->
              <div
                v-if="entry.sources['zh']"
                class="cell-zh hint-regular"
              >
                {{ truncate(entry.sources['zh'], 100) }}
              </div>
            </td>
            <td class="cell-tr">
              {{ truncate(entry.translation ?? '', 120) || 'Ожидает перевода' }}
            </td>
            <td class="col-status">
              <div
                v-if="entry.isLoading"
                class="status-chip translating"
              >
                <span class="spinner" />
                Переводится…
              </div>
              <div
                v-else-if="entry.translation"
                class="status-chip"
                :class="needsReview(entry) ? 'review' : 'done'"
                :title="entry.duration ? `Переведено за ${formatDuration(entry.duration)}` : ''"
              >
                {{ needsReview(entry) ? 'На проверке' : 'Переведено' }}
              </div>
              <div
                v-else
                class="status-chip pending"
              >
                Ждёт перевода
              </div>
            </td>
          </tr>
        </tbody>
      </table>

      <div
        v-if="!loading && visibleEntries.length === 0"
        class="empty-state"
      >
        {{ total === 0 ? 'Таблица пуста — импортируйте файл игры.' : 'На этой странице ничего не подошло фильтрам.' }}
      </div>
    </div>

    <PsiPagination
      v-model:current-page="page"
      :limit="pageSize"
      :total="total"
      @select-page="onPageSelect"
    />

    <div
      v-if="selectedEntry"
      class="entry-editor"
    >
      <div class="editor-header">
        <h4>
          Строка #{{ selectedEntryPosition }}
          <span class="hint-regular">{{ selectedEntry.externalId }}</span>

          <span
            v-if="selectedEntry.duplicateOfId !== null"
            class="hint-regular"
          >
            повтор другой строки, заполнен из неё
          </span>
        </h4>

        <div class="actions">
          <PsiButton
            variant="secondary"
            size="small"
            @click="closeEditor"
          >
            Закрыть
          </PsiButton>

          <PsiButton
            variant="primary"
            size="small"
            :loading="saving"
            :disabled="saving || selectedEntry.isLoading"
            @click="saveCurrentEntry"
          >
            Сохранить
          </PsiButton>

          <PsiButton
            v-if="selectedEntry.isLoading"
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
            :disabled="isRunActive || sourceText(selectedEntry) === ''"
            @click="onTranslateSingleClick"
          >
            Перевести строку
          </PsiButton>
        </div>
      </div>

      <div class="fields">
        <!-- Оригинал — текст игры, его не правят руками: по нему экспорт находит строку обратно. -->
        <div class="source-fields">
          <PsiTextarea
            v-for="(text, language) in selectedEntry.sources"
            :key="language"
            :model-value="text"
            :label="`Оригинал (${language})`"
            disabled
            height="200px"
          />
        </div>

        <PsiTextarea
          ref="translateField"
          v-model="draftTranslation"
          label="Перевод"
          :disabled="selectedEntry.isLoading"
          height="200px"
        />

        <PsiInput
          v-model="draftSpeaker"
          label="Говорящий"
          :disabled="selectedEntry.isLoading"
        />
      </div>

      <p
        v-if="selectedEntry.reattempted"
        class="reattempted hint-regular"
      >
        Переведено не с первой попытки: перевод переписывался по находкам проверок.
      </p>

      <div
        v-if="selectedEntry.verdict && selectedEntry.verdict.length > 0"
        class="verdict"
        :class="{ dismissed: selectedEntry.isReviewed }"
      >
        <div class="verdict-header">
          <span class="caption-regular">Проверки нашли:</span>

          <PsiButton
            variant="secondary"
            size="small"
            @click="onDismissVerdictClick(selectedEntry)"
          >
            {{ selectedEntry.isReviewed ? "Вернуть на проверку" : "Снять с проверки" }}
          </PsiButton>
        </div>

        <ul class="verdict-findings">
          <li
            v-for="finding in selectedEntry.verdict"
            :key="finding.code"
            :class="finding.severity === TranslationCheckSeverity.Violation ? 'violation' : 'warning'"
          >
            {{ finding.message }}

            <!-- Находка знает, о каком месте перевода она говорит, и ведёт курсор туда. -->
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
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import PsiPagination from "@/shared/PsiUI/components/PsiPagination/PsiPagination.vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import {
  TextEntryStatus,
  TranslationCheckSeverity,
  TranslationRunKind,
  TranslationRunStatus,
  type IGametextImportResult,
  type IGametextSummary,
  type ITextEntry,
  type ITranslationRun
} from "@/shared/types";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { formatDuration } from "@/shared/utils/duration.ts";

const toaster = useToaster();
const projectsStore = useProjectsStore();

// Страница таблицы — столько же, сколько отдаёт бэкенд по умолчанию: фильтры и поиск живут
// на загруженной странице, целиком таблица игры в браузер не просится.
const pageSize = 500;

const page = ref(1);
const total = ref(0);
const entries = ref<ITextEntry[]>([]);
const loading = ref(false);
const saving = ref(false);
const importing = ref(false);

const fileInput = ref<HTMLInputElement | null>(null);

// Формат файла игры: faraway — выгрузка Far Away, entries — нейтральный контракт, который
// составляет скрипт-экстрактор под любую игру.
const format = ref<string>("faraway");
const contractOpen = ref(false);

const formatOptions = [{
  id: "faraway",
  label: "Far Away"
}, {
  id: "entries",
  label: "Контракт"
}];

const CONTRACT_EXAMPLE = `{
  "entries": [
    {
      "externalId": "ch1|0001",
      "group": "chapter1",
      "speaker": "Gein",
      "sources": {
        "en": "This password is too strange and hard to remember.",
        "zh": "这个密码太奇怪了，很难记住。"
      },
      "translation": "Пароль слишком странный — не запомнить."
    }
  ]
}`;

function onFormatChange(value: string | number | undefined): void {
  if (value !== undefined) {
    format.value = String(value);
  }
}

async function copyContract(): Promise<void> {
  try {
    await navigator.clipboard.writeText(CONTRACT_EXAMPLE);
    toaster.success("Контракт скопирован — вставьте его в задание агенту.");
  }
  catch {
    toaster.error("Браузер не дал скопировать.");
  }
}

const groupFilter = ref<string>("");
const search = ref("");
const reviewOnly = ref(false);
const pendingOnly = ref(false);

// Состояние всей таблицы, а не загруженной страницы: только оно может честно показать прогресс,
// пока Run переводит строки за спиной у читателя.
const summary = ref<IGametextSummary | null>(null);

const referenceLanguage = computed(() => projectsStore.selectedProject?.referenceLanguage ?? "");

// Что говорит строка статуса живого Run: сколько строк он ещё должен прогнать.
const runProgressLine = computed(() => {
  if (summary.value === null) {
    return "Таблицу переводит сервер — вкладку можно закрыть, перевод не остановится.";
  }

  const left = currentRun.value?.kind === TranslationRunKind.Recheck
    ? `осталось перепроверить ${summary.value.recheckPending} строк`
    : `осталось перевести ${summary.value.untranslated} строк из ${summary.value.total}`;

  return `Таблицу переводит сервер, ${left} — вкладку можно закрыть, перевод не остановится.`;
});

const selectedEntryId = ref<number | null>(null);
const draftTranslation = ref("");
const draftSpeaker = ref("");

const translateField = ref<InstanceType<typeof PsiTextarea> | null>(null);

// Один ручной запрос перевода единственной строки — вот у него контроллер есть.
let singleEntryController: AbortController | null = null;

const currentProjectId = computed(() => projectsStore.selectedProject?.id);

const selectedEntry = computed(() =>
  entries.value.find(entry => entry.id === selectedEntryId.value) ?? null);

// Строка идёт в проверку, когда проверки что-то нашли или когда перевод достался не с первой
// попытки: ответ, который модель переделывала по находкам, стоит перечитать глазами.
function needsReview(entry: ITextEntry): boolean {
  return ((entry.verdict?.length ?? 0) > 0 || entry.reattempted) && !entry.isReviewed;
}

const needsReviewCount = computed(() => entries.value.filter(needsReview).length);

const translatedCount = computed(() => entries.value.filter(entry => entry.translation).length);

// «Начать перевод» стоит запускать, когда в таблице есть что переводить; бэкенд сам проходит
// по всей таблице батчами, счётчики показывают только загруженную страницу.
const untranslatedCount = computed(() => entries.value.filter(entry => !entry.translation).length);

// В таблице у строки несколько исходных языков; на вид первое место занимает основной.
function sourceText(entry: ITextEntry): string {
  return Object.values(entry.sources)[0] ?? "";
}

// Группы видны только те, что попали на загруженную страницу: фильтрует страница, а не база.
const groupOptions = computed(() => {
  const labels = [...new Set(entries.value.map(entry => entry.groupLabel).filter((label): label is string => !!label))].sort();

  return [
    { id: "", label: "Все группы" },
    ...labels.map(label => ({ id: label, label }))
  ];
});

const visibleEntries = computed(() => {
  // Номер строки — её место в порядке чтения на загруженной странице: у OrderIndex есть
  // разрывы для ручных вставок, человеку они ни к чему.
  const offset = (page.value - 1) * pageSize;

  return entries.value
    .map((entry, index) => ({ entry, position: index + 1 + offset }))
    .filter(({ entry }) => {
      if (reviewOnly.value && !needsReview(entry)) return false;
      if (pendingOnly.value && entry.translation) return false;
      if (groupFilter.value && entry.groupLabel !== groupFilter.value) return false;

      if (search.value) {
        const needle = search.value.toLowerCase();
        const haystack = [
          entry.externalId,
          entry.speaker ?? "",
          entry.translation ?? "",
          ...Object.values(entry.sources)
        ].join("\n").toLowerCase();

        if (!haystack.includes(needle)) return false;
      }

      return true;
    });
});

function truncate(text: string, limit: number): string {
  return text.length > limit ? `${text.slice(0, limit)}…` : text;
}

function selectEntry(entry: ITextEntry) {
  if (entry.isLoading) return;

  selectedEntryId.value = entry.id;
  draftTranslation.value = entry.translation ?? "";
  draftSpeaker.value = entry.speaker ?? "";
  savedSnapshot.value = snapshotOf(entry);
}

// Тот же номер строки, что показывает таблица, — место в порядке чтения, а не OrderIndex с
// разрывами.
const selectedEntryPosition = computed(() => {
  const at = entries.value.findIndex(entry => entry.id === selectedEntryId.value);

  return at < 0 ? 0 : at + 1 + (page.value - 1) * pageSize;
});

function closeEditor(): void {
  selectedEntryId.value = null;
  savedSnapshot.value = null;
}

// Ручная правка перевода и говорящего живёт в черновиках полей; слияние опроса не должно её затирать.
interface IEntrySnapshot {
  translation: string;
  speaker: string;
}

const savedSnapshot = ref<IEntrySnapshot | null>(null);

function snapshotOf(entry: ITextEntry): IEntrySnapshot {
  return { translation: entry.translation ?? "", speaker: entry.speaker ?? "" };
}

function mergeEntries(dbEntries: ITextEntry[]) {
  const localById = new Map(entries.value.map(entry => [entry.id, entry]));

  entries.value = dbEntries.map((dbEntry) => {
    const local = localById.get(dbEntry.id);

    // Новые строки и те, что сейчас заняты локальным переводом, приходят из бэкенда как есть.
    if (!local || local.isLoading) {
      return dbEntry;
    }

    const editedLocally = dbEntry.id === selectedEntryId.value
      && savedSnapshot.value !== null
      && ((local.translation ?? "") !== savedSnapshot.value.translation
        || (local.speaker ?? "") !== savedSnapshot.value.speaker);

    if (editedLocally) {
      return local;
    }

    local.translation = dbEntry.translation;
    local.speaker = dbEntry.speaker;
    local.status = dbEntry.status;
    local.duration = dbEntry.duration;
    local.verdict = dbEntry.verdict;
    local.isReviewed = dbEntry.isReviewed;
    local.reattempted = dbEntry.reattempted;
    local.duplicateOfId = dbEntry.duplicateOfId;
    local.updatedAt = dbEntry.updatedAt;

    return local;
  });
}

async function loadEntries(quiet = false) {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  await Result.withLoading(
    () => projectsStore.getGametextEntries(projectId, (page.value - 1) * pageSize, pageSize),
    loading,
    {
      success: (dbPage) => {
        total.value = dbPage.total;
        mergeEntries(dbPage.items);
        void loadSummary();
      },
      failure: (error) => {
        // Опрос не должен шуметь тостами, если бэкенд на миг оказался недоступен.
        if (!quiet) {
          toaster.error("Ошибка загрузки таблицы:", error.message);
        }
      }
    }
  );
}

// Счётчики всей таблицы: страница их не видит, когда таблица больше страницы.
async function loadSummary() {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  (await projectsStore.getGametextSummary(projectId)).onSuccess((value) => {
    summary.value = value;
  });
}

function onPageSelect(newPage: number) {
  page.value = newPage;
  selectedEntryId.value = null;
  void loadEntries();
}

// Импорт: файл игры уходит на бэкенд как есть, целиком; формат выбирается рядом.
async function onFileChosen(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];

  if (!file) return;

  importing.value = true;

  const text = await file.text();
  const projectId = currentProjectId.value!;

  (await projectsStore.importGametext(projectId, text, format.value)).matchObjective({
    success: (result) => {
      toastImport(result);
      page.value = 1;
      void loadEntries();
    },
    failure: error => toaster.error("Не удалось импортировать файл:", error.message)
  });

  importing.value = false;
  input.value = "";
}

function toastImport(result: IGametextImportResult) {
  toaster.success(
    `Импорт: добавлено ${result.added}, обновлено ${result.updated}, `
    + `схлопнуто в дубликаты ${result.duplicates}, устарело ${result.stale}`
  );
}

async function onExportClick() {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  (await projectsStore.exportGametext(projectId, format.value)).matchObjective({
    success: fileName => toaster.success(`Файл сохранён: ${fileName}`),
    failure: error => toaster.error("Не удалось выгрузить файл:", error.message)
  });
}

async function saveCurrentEntry() {
  const entry = selectedEntry.value;
  if (!entry) return;

  saving.value = true;

  await Result.withLoading(
    () => projectsStore.updateTextEntry(entry.id, {
      translation: draftTranslation.value,
      speaker: draftSpeaker.value,
      reviewed: null
    }),
    saving,
    {
      success: (value) => {
        applyServerState(entry, value);
        entry.translation = draftTranslation.value;
        entry.speaker = draftSpeaker.value || null;

        // Сохранённое состояние снова совпадает с тем, что на экране.
        savedSnapshot.value = snapshotOf(entry);
        toaster.success("Строка сохранена");
      },
      failure: error => toaster.error("Ошибка при изменении строки:", error.message)
    }
  );

  saving.value = false;
}

// Одно поле вердикта и состояния на строке — те же поля, что и у звена цепочки.
function applyServerState(entry: ITextEntry, value: ITextEntry) {
  entry.status = value.status;
  entry.duration = value.duration;
  entry.verdict = value.verdict;
  entry.isReviewed = value.isReviewed;
  entry.reattempted = value.reattempted;
  entry.duplicateOfId = value.duplicateOfId;
  entry.updatedAt = value.updatedAt;
}

// Снять вердикт — признать находки и убрать строку из проверки; текст перевода не меняется.
async function onDismissVerdictClick(entry: ITextEntry) {
  const result = await projectsStore.updateTextEntry(entry.id, {
    // Тот же перевод — правки нет, проверки его не пересчитывают; меняется только снятие вердикта.
    translation: entry.translation ?? "",
    speaker: null,
    reviewed: !entry.isReviewed
  });

  result.matchObjective({
    success: (value) => {
      entry.isReviewed = value.isReviewed;
      entry.updatedAt = value.updatedAt;
    },
    failure: error => toaster.error("Не удалось изменить статус проверки:", error.message)
  });
}

// Находка знает, о каком месте перевода она говорит, и ведёт туда курсор.
function showExcerpt(excerpt: string) {
  const text = draftTranslation.value;
  const at = text.indexOf(excerpt);

  if (at < 0) {
    toaster.neutral("Это место уже изменено — находка больше не находится в переводе.");
    return;
  }

  translateField.value?.selectRange(at, at + excerpt.length);
}

// Одна строка — один запрос батчем из одной строки: тот же путь, что и у Run, только заметно
// и сразу. Обрыв по кнопке «Стоп» — не ошибка, сообщать о ней не нужно.
async function onTranslateSingleClick() {
  const entry = selectedEntry.value;
  if (!entry || isRunActive.value || singleEntryController) return;

  const controller = new AbortController();
  singleEntryController = controller;

  entry.isLoading = true;
  entry.status = TextEntryStatus.Translating;

  const result = await projectsStore.translateTextEntry(entry.id, controller.signal);

  entry.isLoading = false;

  if (result.isSuccess()) {
    const translated = result.value[0];

    if (translated) {
      entry.translation = translated.translation;
      applyServerState(entry, translated);

      // Перевод модели лёг в поле перевода — черновик и снимок идут за ним.
      draftTranslation.value = entry.translation ?? "";
      savedSnapshot.value = snapshotOf(entry);
    }
  }
  else {
    entry.status = TextEntryStatus.Pending;

    if (!controller.signal.aborted) {
      toaster.error("Не удалось перевести строку:", result.error.message);
    }
  }

  singleEntryController = null;
}

function stopSingleTranslation() {
  singleEntryController?.abort();
}

// «Перевести всё» — тот же серверной Run, что и у цепочки: батчи строк ведёт бэкенд.
const currentRun = ref<ITranslationRun | null>(null);
const runStarting = ref(false);
// Режим перепроверки: тот же запуск, но Run читает готовые переводы по оригиналу (ADR 0019).
const recheckMode = ref(false);

const isRunActive = computed(() => currentRun.value?.status === TranslationRunStatus.Running);

async function onTranslateAllClick() {
  const projectId = currentProjectId.value;
  if (!projectId || isRunActive.value || runStarting.value) return;

  runStarting.value = true;

  const kind = recheckMode.value ? TranslationRunKind.Recheck : TranslationRunKind.Translate;

  (await projectsStore.startTranslationRun(projectId, kind)).matchObjective({
    success: (run) => {
      currentRun.value = run;
      startPolling();
    },
    failure: error => toaster.error(
      recheckMode.value
        ? "Не удалось начать перепроверку таблицы:"
        : "Не удалось начать перевод таблицы:",
      error.message
    )
  });

  runStarting.value = false;
}

async function stopRun() {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  (await projectsStore.stopTranslationRun(projectId)).matchObjective({
    success: (run) => {
      currentRun.value = run;
      stopPolling();
      toaster.neutral("Перевод остановлен");
      void loadEntries(true);
    },
    failure: error => toaster.error("Не удалось остановить перевод таблицы:", error.message)
  });
}

// Пока Run идёт, страница перечитывает Run и страницу таблицы по таймеру: без сокетов и push.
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
        toaster.success(
          run.kind === TranslationRunKind.Recheck
            ? "Готовые строки перепроверены"
            : "Таблица переведена"
        );
      }
    }
  });

  await loadEntries(true);
}

// Страница, открывшаяся посреди перевода, застав живущий Run, начинает за ним смотреть.
async function loadCurrentRun() {
  const projectId = currentProjectId.value;
  if (!projectId) return;

  (await projectsStore.getCurrentTranslationRun(projectId)).onSuccess((run) => {
    currentRun.value = run;

    if (run.status === TranslationRunStatus.Running) {
      startPolling();
    }
  });
}

// Новый проект — новая таблица: страница обязана перечитать её с первой страницы.
watch(currentProjectId, () => {
  stopPolling();
  currentRun.value = null;
  selectedEntryId.value = null;
  page.value = 1;
  total.value = 0;
  entries.value = [];
  summary.value = null;

  void loadEntries();
  void loadCurrentRun();
});

onMounted(() => {
  void loadEntries();
  void loadCurrentRun();
});

onUnmounted(() => {
  stopPolling();
});
</script>

<style scoped lang="scss" src="./GameTextPage.scss"></style>

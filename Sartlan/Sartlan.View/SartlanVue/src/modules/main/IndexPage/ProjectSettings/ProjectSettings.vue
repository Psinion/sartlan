<template>
  <section class="project-settings">
    <div
      v-if="settingsLoading"
      class="header"
    >
      <div class="left-part">
        <PsiButton
          icon="left"
          @click="onBackButtonClick"
        />

        <h3>Настройки «{{ selectedProject?.title }}»</h3>
      </div>
    </div>

    <div
      v-if="settingsLoading"
      class="skeleton"
    >
      <PsiSkeleton
        height="20px"
        width="100%"
      />
      <PsiSkeleton
        height="20px"
        width="100%"
      />
      <PsiSkeleton
        height="20px"
        width="100%"
      />
      <PsiSkeleton
        height="20px"
        width="100%"
      />
    </div>
    <PsiForm
      v-else
      v-slot="{ valid }"
    >
      <div class="header">
        <div class="left-part">
          <PsiButton
            icon="left"
            @click="onBackButtonClick"
          />

          <h3>Настройки «{{ selectedProject?.title }}»</h3>
        </div>

        <PsiTransitionFade :visible="valid">
          <PsiButton
            native-type="submit"
            @click="onSaveSettings"
          >
            Сохранить
          </PsiButton>
        </PsiTransitionFade>
      </div>

      <div class="content">
        <PsiInput
          v-model="title"
          class="title-input"
          label="Название"
        ></PsiInput>

        <div class="prompts">
          <PsiTextarea
            v-model="systemPrompt"
            label="Промпт"
          />
          <div class="glossary-field">
            <PsiTextarea
              v-model="glossary"
              label="Глоссарий"
            />
            <p
              v-if="glossaryParsing.unparsable.length"
              class="glossary-hint error hint-regular"
            >
              Не распознаны строки: {{ glossaryParsing.unparsable.join(", ") }}
            </p>
            <p
              v-else
              class="glossary-hint hint-regular"
            >
              Терминов: {{ glossaryParsing.entries.length }} — термин @форма_из_языка_оригинала = вариант | вариант # оговорка
              для модели
            </p>

            <div class="proposals">
              <div class="proposals-header">
                <span class="caption-regular">Предложенные термины</span>

                <div class="proposals-actions">
                  <template v-if="proposed.length">
                    <PsiButton
                      variant="primary"
                      size="small"
                      @click="onApproveAllClick"
                    >
                      Подтвердить все
                    </PsiButton>
                    <PsiButton
                      variant="secondary"
                      size="small"
                      @click="onDiscardAllClick"
                    >
                      Убрать все
                    </PsiButton>
                  </template>

                  <PsiButton
                    v-if="!proposing"
                    variant="secondary"
                    size="small"
                    @click="onProposeClick"
                  >
                    Предложить термины
                  </PsiButton>
                  <template v-else>
                    <span class="proposals-progress caption-regular">
                      Сканирую: просканировано {{ scanScanned }} из {{ scanTotal }}
                    </span>
                    <PsiButton
                      variant="secondary"
                      size="small"
                      @click="onProposeCancelClick"
                    >
                      Отмена
                    </PsiButton>
                  </template>
                </div>
              </div>

              <ul
                v-if="proposed.length"
                class="proposals-list"
              >
                <li
                  v-for="entry in proposed"
                  :key="entry.term"
                >
                  <span class="proposal-term">{{ entry.term }}</span>
                  <span class="proposal-variants">{{ entry.renderings.join(" | ") }}</span>
                  <span class="proposal-actions">
                    <PsiButton
                      variant="primary"
                      size="small"
                      @click="onApproveClick(entry)"
                    >
                      Подтвердить
                    </PsiButton>
                    <PsiButton
                      variant="secondary"
                      size="small"
                      @click="onDiscardClick(entry)"
                    >
                      Убрать
                    </PsiButton>
                  </span>
                </li>
              </ul>

              <p
                v-else
                class="hint-regular"
              >
                Пока нечего подтверждать. Термины, которые часто повторяются в тексте, можно
                предложить кнопкой выше.
              </p>

              <p class="hint-regular">
                Предложенный термин не действует, пока вы его не подтвердите; подтверждённый попадёт
                в список выше. Решение по предложению сохраняется сразу, чтобы ни реимпорт текста,
                ни перезагрузка страницы не вернули убранное и не забыли подтверждённое.
              </p>
            </div>
          </div>
        </div>

        <!-- Языки задаются до первого импорта: исходные тексты кладутся в строки по коду языка,
             а дубликаты схлопываются с учётом оригинала и потом не переключуются (ADR 0017). -->
        <div
          v-if="isGameText"
          class="languages"
        >
          <h4>Языки</h4>

          <div class="language-fields">
            <PsiInput
              v-model="sourceLanguage"
              label="Исходный язык (код)"
              :max-length="8"
            />
            <PsiInput
              v-model="referenceLanguage"
              label="Язык оригинала (пусто — нет)"
              :max-length="8"
            />
          </div>

          <p class="languages-hint hint-regular">
            Задавайте языки до первого импорта: пустой исходный означает «en», а схлопнутые
            дубликаты по новому языку оригинала заново не переключуются.
          </p>
        </div>

        <div class="passes">
          <h4>Проходы перевода</h4>

          <div class="pass">
            <PsiToggle
              v-model="usesEditingPass"
              active-label="Слепой редактор"
            />

            <p class="pass-hint hint-regular">
              После перевода звена модель один раз перечитывает русский текст, не видя оригинала:
              правит род, переходы «ты»/«вы» и кальки. Если проверки найдут в правке ошибку, звено
              останется с первым переводом. Это второй запрос к модели на каждое звено.
            </p>
          </div>
        </div>
        <div class="synopsis">
          <div class="synopsis-header">
            <h4>Краткое содержание</h4>

            <div class="synopsis-actions">
              <PsiButton
                v-if="!composing"
                variant="secondary"
                size="small"
                @click="onComposeClick"
              >
                Составить
              </PsiButton>
              <template v-else>
                <span class="synopsis-progress caption-regular">
                  Читаю: обработано {{ synopsisScanned }} из {{ synopsisTotal }}
                </span>
                <PsiButton
                  variant="secondary"
                  size="small"
                  @click="onComposeCancelClick"
                >
                  Отмена
                </PsiButton>
              </template>
            </div>
          </div>

          <p class="synopsis-hint hint-regular">
            Модель прочитывает оригинал целиком и составляет карточку о книге: сюжет, действующие
            лица, ключевые сцены. Карточку можно править руками; «Составить» переписывает её заново.
          </p>

          <PsiTextarea
            v-model="synopsisPrompt"
            label="Задание для составления"
            height="120px"
          />

          <p class="synopsis-hint hint-regular">
            Пустое задание — модель составляет карточку по шаблону по умолчанию.
          </p>

          <PsiTextarea
            v-model="synopsis"
            label="Краткое содержание"
            height="300px"
          />
        </div>

        <div class="checks">
          <h4>Проверки перевода</h4>

          <p class="checks-hint hint-regular">
            Выключенная проверка перестаёт находить проблемы в новых переводах. Уже записанные
            вердикты звеньев она не переписывает.
          </p>

          <ul class="checks-list">
            <li
              v-for="check in translationChecks"
              :key="check.code"
            >
              <PsiToggle
                :model-value="!switchedOffChecks.includes(check.code)"
                :active-label="check.label"
                @update:model-value="onCheckToggle(check.code, $event)"
              />
            </li>
          </ul>
        </div>
      </div>
    </PsiForm>
  </section>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from "vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { type IProjectBase } from "@/shared/types";
import { ProjectKind } from "@/shared/types";
import { glossaryEntryToLine, glossaryToJson, glossaryToText, parseGlossary, type IGlossaryEntry } from "@/shared/utils/glossary.ts";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import PsiForm from "@/shared/PsiUI/components/PsiForm/PsiForm.vue";
import PsiTransitionFade from "@/shared/PsiUI/components/PsiTransitionFade/PsiTransitionFade.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import { TRANSLATION_CHECKS } from "@/shared/utils/translationChecks.ts";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { Result } from "@/shared/PsiUI/utils/operationResults.ts";
import PsiSkeleton from "@/shared/PsiUI/components/PsiSkeleton/PsiSkeleton.vue";

const toaster = useToaster();
const projectsStore = useProjectsStore();

const selectedProject = computed<IProjectBase | undefined>(() => projectsStore.selectedProject);

const settingsLoading = ref(false);
const savingLoading = ref(false);
const title = ref("");
const systemPrompt = ref("");
const glossary = ref("");

// Whether this Project lets a model reread every finished Translation blind.
const usesEditingPass = ref(false);

// The card about the story and the instruction the Synopsis Pass follows; empty instruction means the
// built-in template, which lives on the backend.
const synopsis = ref("");
const synopsisPrompt = ref("");
const composing = ref(false);

// A running Synopsis Pass: how far the read got, plus the handles to poll its progress and to cancel
// it. synopsisTotal is the ChainLinks the pass is reading, not model requests.
const synopsisScanned = ref(0);
const synopsisTotal = ref(0);
let synopsisController: AbortController | null = null;
let synopsisProgressTimer: ReturnType<typeof setInterval> | null = null;
let synopsisAwaitingSave = false;

// Terms found in the Chain and rendered by the model, waiting for a person. They live in the same
// column as the agreed terms, but not in the textarea: a line there is something a person agreed to.
const proposed = ref<IGlossaryEntry[]>([]);
const proposing = ref(false);

// A running Glossary Map pass: how far the scan got, plus the handles to poll its progress and to
// cancel it. scanTotal is the ChainLinks the pass is scanning, not model requests.
const scanScanned = ref(0);
const scanTotal = ref(0);
let proposeController: AbortController | null = null;
let progressTimer: ReturnType<typeof setInterval> | null = null;
let passAwaitingSave = false;

// The textarea holds lines; the column holds entries. Parsing runs on every keystroke so a person
// sees which lines were not read as terms before pressing Сохранить.
const glossaryParsing = computed(() => parseGlossary(glossary.value));

// The checks a Project switches off, by their code.
const translationChecks = TRANSLATION_CHECKS;
const switchedOffChecks = ref<string[]>([]);

// Языки — только у игрового проекта: у цепочки один язык задан адаптером издревле.
const isGameText = computed(() => projectsStore.selectedProject?.kind === ProjectKind.GameText);
const sourceLanguage = ref("en");
const referenceLanguage = ref("");

function onCheckToggle(code: string, enabled: boolean) {
  switchedOffChecks.value = enabled
    ? switchedOffChecks.value.filter(switched => switched !== code)
    : [...switchedOffChecks.value, code];
}

watch(() => selectedProject.value, async (project) => {
  if (!project?.id) {
    return;
  }

  await Result.withLoading(() => projectsStore.getProject(project.id), settingsLoading, {
    success: (p) => {
      title.value = p?.title;
      systemPrompt.value = p?.systemPrompt;
      glossary.value = glossaryToText(p?.glossary);
      switchedOffChecks.value = p?.switchedOffChecks ?? [];
      usesEditingPass.value = p?.usesEditingPass ?? false;
      synopsis.value = p?.synopsis ?? "";
      synopsisPrompt.value = p?.synopsisPrompt ?? "";
      sourceLanguage.value = p?.sourceLanguage ?? "en";
      referenceLanguage.value = p?.referenceLanguage ?? "";
      proposed.value = unapprovedOf(p?.glossary);
    },
    failure: error => toaster.error("Произошла ошибка при получении проекта", error.message)
  });
}, { immediate: true });

function unapprovedOf(stored: string | null | undefined): IGlossaryEntry[] {
  return parseGlossary(stored).entries.filter(entry => !entry.approved);
}

function onBackButtonClick() {
  projectsStore.projectSettingsVisible = false;
}

async function onSaveSettings() {
  await persistSettings();
}

// Writes the settings as they stand. Every answer to a proposal runs through it too: a decision that
// lives only in this page's memory dies when the reader leaves for a text reimport or a reload, and
// the next Propose pass brings an unremoved proposal back from the column as though it were new.
async function persistSettings() {
  const project = selectedProject.value;
  if (!project) {
    return;
  }

  if (glossaryParsing.value.unparsable.length > 0) {
    toaster.error("Глоссарий: строки не распознаны", glossaryParsing.value.unparsable.join("; "));
    return;
  }

  await Result.withLoading(() => (projectsStore.updateProject(project.id, {
    title: title.value,
    systemPrompt: systemPrompt.value,
    // The agreed lines and the proposals a person left alone: saving the textarea alone would quietly
    // delete every term nobody has answered yet.
    glossary: glossaryToJson([...glossaryParsing.value.entries, ...proposed.value]),
    switchedOffChecks: switchedOffChecks.value,
    usesEditingPass: usesEditingPass.value,
    synopsis: synopsis.value,
    synopsisPrompt: synopsisPrompt.value,
    sourceLanguage: sourceLanguage.value.trim(),
    referenceLanguage: referenceLanguage.value.trim() || null
  })), savingLoading, {
    success: (value) => {
      projectsStore.selectedProject!.title = value.title;
      projectsStore.selectedProject!.systemPrompt = value.systemPrompt;
      projectsStore.selectedProject!.glossary = value.glossary;
      projectsStore.selectedProject!.switchedOffChecks = value.switchedOffChecks;
      projectsStore.selectedProject!.usesEditingPass = value.usesEditingPass;
      projectsStore.selectedProject!.synopsis = value.synopsis;
      projectsStore.selectedProject!.synopsisPrompt = value.synopsisPrompt;
      projectsStore.selectedProject!.sourceLanguage = value.sourceLanguage;
      projectsStore.selectedProject!.referenceLanguage = value.referenceLanguage;
      sourceLanguage.value = value.sourceLanguage;
      referenceLanguage.value = value.referenceLanguage ?? "";
      switchedOffChecks.value = value.switchedOffChecks;
      usesEditingPass.value = value.usesEditingPass;
      glossary.value = glossaryToText(value.glossary);
      proposed.value = unapprovedOf(value.glossary);
      toaster.success("Проект сохранён");
    },
    failure: error => toaster.error("Произошла ошибка при сохранении проекта", error.message)
  });
}

// Terms the Chain repeats, asked of the model a batch of ChainLinks at a time. The backend stores them
// as proposals; nothing here changes until a person answers them below. The reader can cancel: the
// scan stops where it is, and the backend still renders and saves the terms it had already reached.
async function onProposeClick() {
  const project = selectedProject.value;
  if (!project) {
    return;
  }

  proposeController = new AbortController();
  const signal = proposeController.signal;

  scanScanned.value = 0;
  scanTotal.value = 0;
  passAwaitingSave = false;
  startProgressPolling(project.id);

  await Result.withLoading(() => projectsStore.proposeGlossary(project.id, signal), proposing, {
    success: (value) => {
      stopProgressPolling();
      projectsStore.selectedProject!.glossary = value.glossary;
      proposed.value = unapprovedOf(value.glossary);

      toaster.success(proposed.value.length > 0
        ? `Глоссарий: предложений ${proposed.value.length}`
        : "Новых терминов не нашлось");
    },
    failure: (error) => {
      // Отмена is not a failure. The pass keeps running the cheap render + save behind the stopped
      // scan; keep polling until it reports over, then show the proposals it saved.
      if (signal.aborted) {
        passAwaitingSave = true;
      }
      else {
        stopProgressPolling();
        toaster.error("Произошла ошибка при предложении терминов", error.message);
      }
    }
  });

  proposeController = null;
}

function onProposeCancelClick() {
  proposeController?.abort();
}

function startProgressPolling(projectId: number) {
  stopProgressPolling();
  progressTimer = setInterval(() => void pollScanProgress(projectId), 2000);
}

function stopProgressPolling() {
  if (progressTimer !== null) {
    clearInterval(progressTimer);
    progressTimer = null;
  }
}

async function pollScanProgress(projectId: number) {
  const progress = await projectsStore.getGlossaryScanProgress(projectId);

  progress.onSuccess((state) => {
    scanTotal.value = state.total;
    scanScanned.value = state.scanned;

    if (passAwaitingSave && !state.running) {
      passAwaitingSave = false;
      stopProgressPolling();
      void reloadProposed(projectId);
      toaster.success("Проход остановлен — сохранены уже найденные термины");
    }
  });
}

async function reloadProposed(projectId: number) {
  const project = await projectsStore.getProject(projectId);

  project.onSuccess((value) => {
    if (projectsStore.selectedProject) {
      projectsStore.selectedProject.glossary = value.glossary;
    }

    proposed.value = unapprovedOf(value.glossary);
  });
}

onBeforeUnmount(() => {
  stopProgressPolling();
  stopSynopsisPolling();
});

// The Synopsis Pass: the model reads the Chain a batch at a time, leaves notes, and one reduce
// request writes the card from them. The reader can cancel the reading; the backend still composes
// and saves the card from the notes it had already reached.
async function onComposeClick() {
  const project = selectedProject.value;
  if (!project) {
    return;
  }

  synopsisController = new AbortController();
  const signal = synopsisController.signal;

  synopsisScanned.value = 0;
  synopsisTotal.value = 0;
  synopsisAwaitingSave = false;
  startSynopsisPolling(project.id);

  await Result.withLoading(() => projectsStore.composeSynopsis(project.id, signal), composing, {
    success: (value) => {
      stopSynopsisPolling();
      projectsStore.selectedProject!.synopsis = value.synopsis;
      synopsis.value = value.synopsis ?? "";
      toaster.success("Краткое содержание составлено");
    },
    failure: (error) => {
      // Отмена is not a failure. The pass keeps running the cheap reduce + save behind the stopped
      // read; keep polling until it reports over, then show the card it saved.
      if (signal.aborted) {
        synopsisAwaitingSave = true;
      }
      else {
        stopSynopsisPolling();
        toaster.error("Произошла ошибка при составлении краткого содержания", error.message);
      }
    }
  });

  synopsisController = null;
}

function onComposeCancelClick() {
  synopsisController?.abort();
}

function startSynopsisPolling(projectId: number) {
  stopSynopsisPolling();
  synopsisProgressTimer = setInterval(() => void pollSynopsisProgress(projectId), 2000);
}

function stopSynopsisPolling() {
  if (synopsisProgressTimer !== null) {
    clearInterval(synopsisProgressTimer);
    synopsisProgressTimer = null;
  }
}

async function pollSynopsisProgress(projectId: number) {
  const progress = await projectsStore.getSynopsisProgress(projectId);

  progress.onSuccess((state) => {
    synopsisTotal.value = state.total;
    synopsisScanned.value = state.scanned;

    if (synopsisAwaitingSave && !state.running) {
      synopsisAwaitingSave = false;
      stopSynopsisPolling();
      void reloadSynopsis(projectId);
      toaster.success("Проход остановлен — сохранено уже составленное");
    }
  });
}

async function reloadSynopsis(projectId: number) {
  const project = await projectsStore.getProject(projectId);

  project.onSuccess((value) => {
    if (projectsStore.selectedProject) {
      projectsStore.selectedProject.synopsis = value.synopsis;
    }

    synopsis.value = value.synopsis ?? "";
  });
}

// Confirming a term moves it into the lines a person edits, where it can be corrected later, and is
// stored at once. The line carries the оговорка too: the note a scan earned is the whole reason to
// confirm the term, and losing it at the moment of approval would throw the Extraction Pass away.
async function onApproveClick(entry: IGlossaryEntry) {
  const line = glossaryEntryToLine(entry);

  glossary.value = glossary.value.trim().length > 0
    ? [glossary.value.trim(), line].join("\n")
    : line;

  proposed.value = proposed.value.filter(candidate => candidate.term !== entry.term);
  await persistSettings();
}

// A fresh run offers dozens of proposals at once. Approving them one click each is the toil this
// replaces: the backend already lists them most-frequent-first, so the ones worth confirming sit on
// top. Nothing is approved on its own - this only moves them into the editable lines, still unsaved.
function onApproveAllClick() {
  if (proposed.value.length === 0) {
    return;
  }

  const lines = proposed.value.map(glossaryEntryToLine);
  const existing = glossary.value.trim();

  glossary.value = existing.length > 0 ? [existing, ...lines].join("\n") : lines.join("\n");
  proposed.value = [];
  void persistSettings();
}

// Removing a proposal leaves the term to the model, as it was before it was suggested, and is stored
// at once — otherwise the term simply comes back with the next pass.
async function onDiscardClick(entry: IGlossaryEntry) {
  proposed.value = proposed.value.filter(candidate => candidate.term !== entry.term);
  await persistSettings();
}

// Clears every unanswered proposal at once. The terms already in the lines above are untouched - only
// what nobody has confirmed yet is let go, exactly as the individual Убрать does for one term.
function onDiscardAllClick() {
  proposed.value = [];
  void persistSettings();
}
</script>

<style scoped lang="scss" src="./ProjectSettings.scss"></style>

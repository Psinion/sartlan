<template>
  <section class="llm-log">
    <div class="header">
      <div class="left-part">
        <PsiButton
          icon="left"
          @click="emit('close')"
        />

        <h3>Журнал модели</h3>

        <span class="hint-regular">
          {{ entries.length }} из {{ journalCapacity }} обращений помнит сервер
        </span>
      </div>

      <div class="right-part">
        <PsiToggle
          v-model="watching"
          active-label="Следить"
        />

        <PsiButton
          variant="secondary"
          size="small"
          @click="load()"
        >
          Обновить
        </PsiButton>

        <PsiButton
          variant="secondary"
          size="small"
          :disabled="entries.length === 0"
          @click="clearLog"
        >
          Очистить
        </PsiButton>
      </div>
    </div>

    <p class="intro hint-regular">
      Каждое обращение к модельному серверу: какой запрос ушёл, что вернулось, сколько модель
      думала. Журнал живёт в памяти сервера и очищается перезапуском — он ничего не хранит.
    </p>

    <div class="filters">
      <PsiSelect
        v-model="projectFilter"
        label="Проект"
        :options="projectOptions"
      />
    </div>

    <div class="entries">
      <div
        v-for="entry in entries"
        :key="entryKey(entry)"
        class="entry"
        :class="{ failed: !entry.success, expanded: expandedKey === entryKey(entry) }"
      >
        <div
          class="entry-line"
          @click="toggle(entry)"
        >
          <span class="at">{{ formatAt(entry.at) }}</span>

          <span class="label caption-bold">{{ llmCallLabel(entry.label) }}</span>

          <span class="project hint-regular">{{ projectName(entry.projectId) }}</span>

          <span
            class="model hint-regular"
            :title="entry.model ?? ''"
          >
            {{ entry.model ?? "—" }}
          </span>

          <span class="duration hint-regular">{{ formatDuration(entry.durationMs) }}</span>

          <span
            v-if="entry.finishReason === 'length'"
            class="chip truncated"
            title="Ответ обрезан на потолке токенов"
          >
            обрезан
          </span>

          <span
            class="chip"
            :class="entry.success ? 'ok' : 'fail'"
            :title="entry.errorDescription ?? ''"
          >
            {{ entry.success ? "ok" : entry.errorCode ?? "ошибка" }}
          </span>
        </div>

        <div
          v-if="expandedKey === entryKey(entry)"
          class="entry-body"
        >
          <div
            v-for="(message, index) in entry.messages"
            :key="index"
            class="block"
          >
            <span class="caption-regular">{{ message.role }}</span>

            <pre>{{ message.content }}</pre>
          </div>

          <div class="block">
            <span class="caption-regular">{{ entry.success ? "ответ" : "ошибка" }}</span>

            <pre>{{ entry.success ? entry.response : (entry.errorDescription ?? entry.errorCode) }}</pre>
          </div>
        </div>
      </div>

      <div
        v-if="entries.length === 0"
        class="empty hint-regular"
      >
        Пусто — сервер ещё ничего не отправлял модели с последнего запуска, или журнал очищен.
      </div>
    </div>
  </section>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import LlmLogService from "@/shared/services/LlmLogService.ts";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { llmCallLabel } from "@/shared/utils/llmLogLabels.ts";
import { formatDuration } from "@/shared/utils/duration.ts";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import type { ILlmCallEntry } from "@/shared/types";

const emit = defineEmits<{ close: [] }>();
const toaster = useToaster();
const projectsStore = useProjectsStore();

// The backend keeps a ring of exactly this many calls; the page mirrors the number in its words.
const journalCapacity = 100;
const pollIntervalMs = 2000;

const entries = ref<ILlmCallEntry[]>([]);
const projectFilter = ref<string>("");
const watching = ref(true);
const expandedKey = ref<string | null>(null);

let pollTimer: ReturnType<typeof setInterval> | null = null;

const projectOptions = computed(() => [
  { id: "", label: "Все проекты" },
  ...projectsStore.projectsList.map(project => ({ id: String(project.id), label: project.title }))
]);

function projectName(projectId: number | null): string {
  if (projectId === null) return "—";

  return projectsStore.projectsList.find(project => project.id === projectId)?.title ?? `#${projectId}`;
}

function entryKey(entry: ILlmCallEntry): string {
  return `${entry.at}|${entry.label}|${entry.durationMs}`;
}

function formatAt(at: string): string {
  return new Date(at).toLocaleTimeString("ru-RU");
}

async function load() {
  const projectId = projectFilter.value === "" ? undefined : Number(projectFilter.value);

  (await LlmLogService.getLog(journalCapacity, projectId)).matchObjective({
    success: (value) => {
      entries.value = value;
    },
    failure: error => toaster.error("Не удалось прочитать журнал:", error.message)
  });
}

async function clearLog() {
  (await LlmLogService.clear()).matchObjective({
    success: (removed) => {
      entries.value = [];
      toaster.neutral(`Журнал очищен: ${removed} записей.`);
    },
    failure: error => toaster.error("Не удалось очистить журнал:", error.message)
  });
}

function toggle(entry: ILlmCallEntry): void {
  const key = entryKey(entry);

  expandedKey.value = expandedKey.value === key ? null : key;
}

function startPolling(): void {
  if (pollTimer !== null) return;

  pollTimer = setInterval(() => void load(), pollIntervalMs);
}

function stopPolling(): void {
  if (pollTimer === null) return;

  clearInterval(pollTimer);
  pollTimer = null;
}

watch(watching, (on) => {
  if (on) {
    startPolling();
    void load();
  }
  else {
    stopPolling();
  }
});

watch(projectFilter, () => void load());

onMounted(() => {
  void load();

  if (watching.value) {
    startPolling();
  }
});

onUnmounted(() => {
  stopPolling();
});
</script>

<style scoped lang="scss" src="./LlmLogPage.scss"></style>

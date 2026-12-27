<template>
  <section class="service-update">
    <div class="header">
      <div class="left-part">
        <PsiButton
          icon="left"
          @click="emit('close')"
        />

        <h3>Обновление сервиса</h3>
      </div>
    </div>

    <p class="hint-regular">
      Сервер сравнивает свою сборку с основной веткой на GitVerse и
      пересобирается по кнопке — сам, отдельным контейнером, который переживает его перезапуск.
      На время пересборки сервис недоступен около минуты.
    </p>

    <div
      v-if="status && !status.configured"
      class="notice"
    >
      Интеграция не включена. Нужен примонтированный docker.sock и
      <span class="mono">GITVERSE_REPO</span>
      в
      <span class="mono">.env</span>
      рядом с compose.yaml — всё это уже там; в dev-режиме обновлений нет. Для публичного
      репозитория токены не нужны: и проверка, и обновление идут через git.
    </div>

    <template v-else-if="status">
      <div class="version-line">
        <span>Сервер на коммите</span>
        <span class="mono version-sha">{{ shortSha(status.currentSha) }}</span>
        <span
          v-if="status.commitsBehind === 0"
          class="up-to-date"
        >— обновлений нет, это самый свежий код.</span>
        <span
          v-else-if="status.commitsBehind"
          class="behind"
        >— есть {{ status.commitsBehind }}
          {{ plural(status.commitsBehind) }} свежее.</span>
        <span
          v-else-if="status.currentSha === 'unknown'"
          class="behind"
        >— версия сборки неизвестна, ниже последние коммиты.</span>
      </div>

      <ul
        v-if="status.newCommits.length"
        class="commits"
      >
        <li
          v-for="commit in status.newCommits"
          :key="commit.sha"
        >
          <span class="mono commit-sha">{{ shortSha(commit.sha) }}</span>
          <span class="commit-message">{{ firstLine(commit.message) }}</span>
          <span class="commit-author">{{ commit.author }}</span>
          <span class="commit-date">{{ formatDate(commit.date) }}</span>
        </li>
      </ul>

      <div class="actions">
        <PsiButton
          v-if="!running"
          :disabled="checking"
          @click="runCheck"
        >
          {{ checking ? "Проверяю ветку…" : "Проверить" }}
        </PsiButton>

        <span
          v-if="status.checkedAt"
          class="checked-at"
        >проверено {{ formatDate(status.checkedAt) }}</span>

        <span
          v-else-if="!checking"
          class="checked-at"
        >ветку ещё не проверяли</span>
      </div>

      <div class="actions">
        <PsiButton
          v-if="!running"
          :disabled="status.commitsBehind === 0 || status.checkedAt === null"
          @click="onUpdateClick"
        >
          {{ confirmation ? "Подтвердить обновление" : "Обновить сервис" }}
        </PsiButton>

        <PsiButton
          v-if="confirmation"
          @click="confirmation = false"
        >
          Отмена
        </PsiButton>

        <span
          v-if="running"
          class="running"
        >Обновление идёт — сервис вот-вот перезапустится…</span>
      </div>

      <div
        v-if="status.update && status.update.state === 'failed'"
        class="last-run"
      >
        <p>
          Последнее обновление сорвалось (код {{ status.update.exitCode ?? "?" }}). Лог
          контейнера-обновлятора:
        </p>
        <pre>{{ status.update.logTail }}</pre>
      </div>

      <div
        v-else-if="justUpdated"
        class="last-run ok"
      >
        <p>
          Сервис пересобран на
          <span class="mono">{{ shortSha(status.currentSha) }}</span>
          — вот он, новый.
        </p>
      </div>
    </template>

    <div
      v-else
      class="notice"
    >
      Не удалось прочитать состояние обновления.
    </div>
  </section>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import UpdateService from "@/shared/services/UpdateService.ts";
import { type IUpdateStatus } from "@/shared/types/update.ts";

const emit = defineEmits<{ close: [] }>();

const toaster = useToaster();

const status = ref<IUpdateStatus | null>(null);
const confirmation = ref(false);
const checking = ref(false);
// Коммит, на котором сервер стоял до запуска обновления: по его смене понимаем об успехе.
let shaBeforeUpdate = "";
// Автопроверка при загрузке страницы — одна на просмотр, неудачу не долбит.
let autoChecked = false;

let timer: ReturnType<typeof setInterval> | undefined;

const running = computed(() => status.value?.update?.state === "running");
const justUpdated = computed(() =>
  shaBeforeUpdate !== ""
  && status.value !== null
  && status.value.currentSha !== "unknown"
  && status.value.currentSha !== shaBeforeUpdate
  && status.value.update?.state === "succeeded");

async function refresh(): Promise<void> {
  const loaded = await UpdateService.getStatus();

  // Во время пересборки API лежит — прошлый статус остаётся на экране, опрос его дочитает.
  loaded.onSuccess((value) => {
    status.value = value;
  });

  keepPolling();
  maybeAutoCheck();
}

// Открытая страница без результата проверки за ней не смотрит: гоняем check сами, один раз.
function maybeAutoCheck(): void {
  if (status.value?.configured
    && status.value.checkedAt === null
    && !running.value
    && !checking.value
    && !autoChecked) {
    void runCheck();
  }
}

async function runCheck(): Promise<void> {
  if (checking.value) {
    return;
  }

  autoChecked = true;
  checking.value = true;

  const checked = await UpdateService.checkUpdate();
  checked.matchObjective({
    success: (value) => {
      status.value = value;
    },
    failure: error => toaster.error("Не удалось проверить обновления:", error.message)
  });

  checking.value = false;
}

// Poll only while an update run is going; a finished one is read once.
function keepPolling(): void {
  if (running.value && timer === undefined) {
    timer = setInterval(refresh, 2000);
  }

  if (!running.value && timer !== undefined) {
    clearInterval(timer);
    timer = undefined;
  }
}

async function onUpdateClick(): Promise<void> {
  if (!confirmation.value) {
    confirmation.value = true;
    return;
  }

  confirmation.value = false;
  shaBeforeUpdate = status.value?.currentSha ?? "";

  const started = await UpdateService.startUpdate();
  started.matchObjective({
    success: () => {
      // Новый процесс после пересборки проверки ещё не делал — страница проверит заново.
      autoChecked = false;
      void refresh();
    },
    failure: error => toaster.error("Не удалось запустить обновление:", error.message)
  });
}

function shortSha(sha: string): string {
  return sha === "unknown" ? "???" : sha.slice(0, 7);
}

function firstLine(message: string): string {
  return message.split("\n")[0];
}

function plural(count: number): string {
  if (count % 10 === 1 && count % 100 !== 11) return "коммит";
  if ([2, 3, 4].includes(count % 10) && ![12, 13, 14].includes(count % 100)) return "коммита";
  return "коммитов";
}

function formatDate(date: string): string {
  const parsed = new Date(date);
  return Number.isNaN(parsed.getTime()) ? "" : parsed.toLocaleString("ru-RU", { day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit" });
}

onMounted(refresh);
onBeforeUnmount(() => {
  if (timer !== undefined) {
    clearInterval(timer);
  }
});
</script>

<style scoped lang="scss" src="./UpdatePage.scss"></style>

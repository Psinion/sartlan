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
      Интеграция не включена. Нужны токен GitVerse на чтение репозитория в
      <span class="mono">.env</span>
      рядом с compose.yaml
      (<span class="mono">GITVERSE_TOKEN=...</span>) и примонтированный docker.sock — оба уже в
      compose.yaml; в dev-режиме обновления нет.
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
          :disabled="status.commitsBehind === 0"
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
// Коммит, на котором сервер стоял до запуска обновления: по его смене понимаем об успехе.
let shaBeforeUpdate = "";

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
    success: () => void refresh(),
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

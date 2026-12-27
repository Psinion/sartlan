// Зеркало Sartlan.Application.DTOs.Updates — страницу обновления кормит именно этот контракт.

export interface IUpdateCommit {
  sha: string;
  message: string;
  author: string;
  date: string;
}

export interface IUpdateRun {
  name: string;
  // "created" | "running" | "succeeded" | "failed" — как докладывает контейнер-обновлятор.
  state: string;
  exitCode: number | null;
  startedAt: string | null;
  logTail: string;
}

export interface IUpdateStatus {
  // Токен задан и докер примонтирован: вне контейнера страница только показывает, что включать.
  configured: boolean;
  currentSha: string;
  latestSha: string | null;
  // null — не посчитать (версия сборки неизвестна или её нет в fetched-истории).
  commitsBehind: number | null;
  newCommits: IUpdateCommit[];
  update: IUpdateRun | null;
}

// Зеркало Sartlan.Application.DTOs.Updates — страницу обновления кормит именно этот контракт.
// Проверка ветки идёт через git в updater-контейнере, поэтому токен публичному репо не нужен.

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
  // Репозиторий задан и докер примонтирован: вне контейнера страница только показывает, что включать.
  configured: boolean;
  currentSha: string;
  // Новый коммит ветки на момент последней проверки; null — проверка ещё не отвечала.
  latestSha: string | null;
  // Когда проверка отвечала последней; null — с момента запуска сервиса проверки не было.
  checkedAt: string | null;
  // null — не посчитать (версия сборки неизвестна или её нет в fetched-истории).
  commitsBehind: number | null;
  newCommits: IUpdateCommit[];
  update: IUpdateRun | null;
}

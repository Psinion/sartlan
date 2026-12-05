import { ChainLinkStatus } from "@/shared/types";

export interface IChainLinkCreateRequest {
  projectId: number;
  orderIndex: number;
  original?: string;
  translate?: string;
  status?: ChainLinkStatus;
}

// Что правит человек. Перевод-состояние и длительность принадлежат бэкенду: правка их двигает,
// но не задаётся снаружи.
export interface IChainLinkUpdateRequest {
  orderIndex: number;
  original?: string;
  translate?: string;
}

// Переделка выделенного куска перевода. translation — то, что человек видит на экране (там уже может
// быть несохранённая правка), selection — ровно тот кусок, который он выделил.
export interface IChainLinkRewriteRequest {
  translation: string;
  selection: string;
  selectionStart?: number;
  direction?: string | null;
  alreadyTried: string[];
}

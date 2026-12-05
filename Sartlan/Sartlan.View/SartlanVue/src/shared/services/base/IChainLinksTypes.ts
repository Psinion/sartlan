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

export interface IProjectBase {
  id: number;
  title: string;
}

export interface IProject extends IProjectBase {
  systemPrompt: string;
  glossary: string;
  createdAt: Date;
  updatedAt: Date;
}

export enum ChainLinkStatus
{
  Pending = 0,
  Translating = 1,
  Completed = 2,
  Error = 3
}

export interface IProjectChainLink {
  id: number;
  projectId: string;
  original: string;
  translate: string;
  orderIndex: number;
  status: ChainLinkStatus;
  duration: number | null | undefined;
  createdAt: Date;
  updatedAt: Date;

  // VM fields
  isLoading: boolean;
}

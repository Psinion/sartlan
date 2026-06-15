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

export interface IProjectChain {
  id: string;
  projectId: string;
  original: string;
  translate: string;
  orderIndex: number;
  status: "pending" | "translating" | "completed" | "error";
  duration: number;
  createdAt: Date;
  updatedAt: Date;
}

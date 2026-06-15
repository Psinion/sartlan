export interface IProject {
  id: string;
  title: string;
  systemPrompt: string;
  glossary: string;
  createdAt: Date;
  updatedAt: Date;
}

export interface IProjectCompact {
	id: string;
	title: string;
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

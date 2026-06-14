import { Database } from "better-sqlite3";
import { IProject, IProjectChain } from "./shared/types";

declare global {
  interface Window {
    ipcRenderer: {
      on(channel: string, listener: (...args: any[]) => void): void;
      off(channel: string, listener: (...args: any[]) => void): void;
      send(channel: string, ...args: any[]): void;
      invoke(channel: string, ...args: any[]): Promise<any>;
    };
    filesProvider: {
      createDatabase(): Promise<Database>;
      getProjects(): Promise<IProject[]>;
      createProject(project: IProject): Promise<void>;
      updateProject(project: IProject): Promise<string>;

      createChainLink(chainLink: IProjectChain): Promise<IProjectChain>;
      updateChainLink(linkId: string, updates: Partial<Omit<IProjectChain, "id" | "projectId" | "createdAt" | "updatedAt">>): Promise<IProjectChain>;
      getChainLinksByProject(projectId: string): Promise<IProjectChain[]>;
      deleteChainLink(linkId: string): Promise<void>;
      deleteChainLinksByProject(projectId: string): Promise<void>;
    };
  }
}

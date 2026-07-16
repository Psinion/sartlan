import { Database } from "better-sqlite3";
import { IProject, IProjectChainLink } from "./shared/types";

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

      createChainLink(chainLink: IProjectChainLink): Promise<IProjectChainLink>;
      updateChainLink(linkId: string, updates: Partial<Omit<IProjectChainLink, "id" | "projectId" | "createdAt" | "updatedAt">>): Promise<IProjectChainLink>;
      getChainLinksByProject(projectId: string): Promise<IProjectChainLink[]>;
      deleteChainLink(linkId: string): Promise<void>;
      deleteChainLinksByProject(projectId: string): Promise<void>;
    };
  }
}

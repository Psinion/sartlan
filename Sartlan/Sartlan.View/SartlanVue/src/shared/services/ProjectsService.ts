import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { IGlossaryScanProgress, IProject, IProjectBase, ISynopsisProgress, ITranslationRun } from "@/shared/types";
import { TranslationRunKind } from "@/shared/types";
import type { IProjectCreateRequest, IProjectUpdateRequest } from "@/shared/services/base";

class ProjectsService extends ServiceBase {
  async getProjectsList(): Promise<OperationResult<IProjectBase[]>> {
    try {
      const result = await this.requestor.get("api/projects/list") as IProjectBase[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async getProject(projectId: number): Promise<OperationResult<IProject>> {
    try {
      const result = await this.requestor.get(`api/projects/${projectId}`) as IProject;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async createProject(params: IProjectCreateRequest): Promise<OperationResult<IProject>> {
    try {
      const result = await this.requestor.post("api/projects", params) as IProject;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async updateProject(projectId: number, params: IProjectUpdateRequest): Promise<OperationResult<IProject>> {
    try {
      const result = await this.requestor.put(`api/projects/${projectId}`, params) as IProject;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // Terms the Chain keeps repeating, offered back as proposals: the backend finds them, the model only
  // says how they should read. The signal lets a reader stop waiting for the model.
  async proposeGlossary(projectId: number, signal?: AbortSignal): Promise<OperationResult<IProject>> {
    try {
      const result = await this.requestor.post(`api/projects/${projectId}/glossary/propose`, null, signal) as IProject;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // How far the running Glossary Map pass has got — read-only, polled while the pass runs in another
  // request so the settings UI can show «просканировано X из Y» and know when a stopped pass has saved.
  async getGlossaryScanProgress(projectId: number, signal?: AbortSignal): Promise<OperationResult<IGlossaryScanProgress>> {
    try {
      const result = await this.requestor.get(`api/projects/${projectId}/glossary/progress`, undefined, signal) as IGlossaryScanProgress;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // The card about the story: the model reads the Chain a batch at a time, leaves notes, and one
  // reduce request writes the Synopsis from them. The signal stops the reading; the card is still
  // composed from the notes already read.
  async composeSynopsis(projectId: number, signal?: AbortSignal): Promise<OperationResult<IProject>> {
    try {
      const result = await this.requestor.post(`api/projects/${projectId}/synopsis`, null, signal) as IProject;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // How far the running Synopsis Pass has got — read-only, polled while the pass runs in another
  // request so the settings UI can show «обработано X из Y» and know when a stopped pass has saved.
  async getSynopsisProgress(projectId: number, signal?: AbortSignal): Promise<OperationResult<ISynopsisProgress>> {
    try {
      const result = await this.requestor.get(`api/projects/${projectId}/synopsis/progress`, undefined, signal) as ISynopsisProgress;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // «Перевести всё» — это Run на сервере: один запрос запускает его, и дальше цепочку ведёт бэкенд.
  // kind=Recheck запускает перепроверку готовых строк по оригиналу (ADR 0019).
  async startTranslationRun(
    projectId: number,
    kind: TranslationRunKind = TranslationRunKind.Translate
  ): Promise<OperationResult<ITranslationRun>> {
    try {
      const result = await this.requestor.post(`api/projects/${projectId}/run?kind=${kind}`, null) as ITranslationRun;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // Остановка пишет решение в базу и обрывает текущий запрос перевода: звено возвращается в Pending.
  async stopTranslationRun(projectId: number): Promise<OperationResult<ITranslationRun>> {
    try {
      const result = await this.requestor.post(`api/projects/${projectId}/run/stop`, null) as ITranslationRun;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // Последний Run проекта — идущий или уже законченный: так страница, открывшаяся посреди перевода,
  // узнаёт о нём.
  async getCurrentTranslationRun(projectId: number): Promise<OperationResult<ITranslationRun>> {
    try {
      const result = await this.requestor.get(`api/projects/${projectId}/run`) as ITranslationRun;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

const ProjectsServiceInstance = new ProjectsService();

export default ProjectsServiceInstance;

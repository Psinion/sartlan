import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { IProject, IProjectBase } from "@/shared/types";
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
}

const ProjectsServiceInstance = new ProjectsService();

export default ProjectsServiceInstance;

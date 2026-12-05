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
}

const ProjectsServiceInstance = new ProjectsService();

export default ProjectsServiceInstance;

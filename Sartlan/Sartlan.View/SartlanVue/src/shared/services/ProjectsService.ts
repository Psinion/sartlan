import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { IProjectCompact } from '@/shared/types'

class ProjectsService extends ServiceBase {
  async getProjectsList(): Promise<OperationResult<IProjectCompact[]>> {
    try {
      const result = await this.requestor.get("api/projects/list") as IProjectCompact[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

const ProjectsServiceInstance = new ProjectsService();

export default ProjectsServiceInstance;

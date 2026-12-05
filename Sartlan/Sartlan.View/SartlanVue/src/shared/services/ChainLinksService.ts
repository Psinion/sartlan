import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { IProjectChainLink } from "@/shared/types";
import type { IChainLinkCreateRequest, IChainLinkUpdateRequest } from "@/shared/services/base/IChainLinksTypes.ts";

class ChainLinksService extends ServiceBase {
  async getChainLinksByProjectList(projectId: number): Promise<OperationResult<IProjectChainLink[]>> {
    try {
      const result = await this.requestor.get(`api/chainLinks/by_project/${projectId}`) as IProjectChainLink[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async divideTextToChainLinksList(projectId: number, text: string): Promise<OperationResult<IProjectChainLink[]>> {
    try {
      const result = await this.requestor.post(`api/chainLinks/divide_text/${projectId}`, { text: text }) as IProjectChainLink[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async createChainLink(params: IChainLinkCreateRequest): Promise<OperationResult<IProjectChainLink>> {
    try {
      const result = await this.requestor.post("api/chainLinks", params) as IProjectChainLink;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async updateChainLink(chainLinkId: number, params: IChainLinkUpdateRequest): Promise<OperationResult<IProjectChainLink>> {
    try {
      const result = await this.requestor.put(`api/chainLinks/${chainLinkId}`, params) as IProjectChainLink;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // The backend reaches the model server, stores the translation and its duration.
  async translateChainLink(chainLinkId: number): Promise<OperationResult<IProjectChainLink>> {
    try {
      const result = await this.requestor.post(`api/chainLinks/${chainLinkId}/translate`, null) as IProjectChainLink;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

const ChainLinksServiceInstance = new ChainLinksService();

export default ChainLinksServiceInstance;

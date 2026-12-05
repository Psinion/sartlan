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

  // The backend reaches the model server, repeats a failed request and stores the translation with
  // its duration. The signal lets a reader stop the run — the link goes back to Pending there.
  async translateChainLink(chainLinkId: number, signal?: AbortSignal): Promise<OperationResult<IProjectChainLink>> {
    try {
      const result = await this.requestor.post(`api/chainLinks/${chainLinkId}/translate`, null, signal) as IProjectChainLink;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // A person has read the Verdict and accepts the Translation: the link leaves Review, its text and
  // its findings stay as they are. Deleting the dismissal brings the link back into Review.
  async dismissVerdict(chainLinkId: number): Promise<OperationResult<IProjectChainLink>> {
    try {
      const result = await this.requestor.post(`api/chainLinks/${chainLinkId}/dismiss`, null) as IProjectChainLink;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async restoreVerdict(chainLinkId: number): Promise<OperationResult<IProjectChainLink>> {
    try {
      const result = await this.requestor.delete(`api/chainLinks/${chainLinkId}/dismiss`) as IProjectChainLink;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

const ChainLinksServiceInstance = new ChainLinksService();

export default ChainLinksServiceInstance;

import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { type IProvider, type LlmProviderType } from "@/shared/types/providers.ts";
import type { IProviderUpdateRequest } from "@/shared/services/base/IProvidersTypes.ts";

class ProvidersService extends ServiceBase {
  async getProviders(): Promise<OperationResult<IProvider[]>> {
    try {
      const result = await this.requestor.get("api/providers") as IProvider[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // The provider kind comes from the route, so the body carries only its settings.
  async updateProvider(type: LlmProviderType, params: IProviderUpdateRequest): Promise<OperationResult<IProvider>> {
    try {
      const result = await this.requestor.put(`api/providers/${type}`, params) as IProvider;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async setCurrentProvider(type: LlmProviderType): Promise<OperationResult<IProvider>> {
    try {
      const result = await this.requestor.put(`api/providers/${type}/current`) as IProvider;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // apiUrl asks a server whose address has not been saved yet.
  async getProviderModels(type: LlmProviderType, apiUrl?: string): Promise<OperationResult<string[]>> {
    try {
      const result = await this.requestor.get(
        `api/providers/${type}/models`,
        apiUrl ? { apiUrl } : undefined
      ) as string[];

      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

const ProvidersServiceInstance = new ProvidersService();

export default ProvidersServiceInstance;

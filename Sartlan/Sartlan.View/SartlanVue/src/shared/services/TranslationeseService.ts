import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import {
  type ITranslationeseCandidate,
  type ITranslationeseEntry,
  type ITranslationeseEntryRequest
} from "@/shared/types/translationese.ts";

// Реестр канцелярита глобален: он не принадлежит книге, поэтому у сервиса нет projectId.
class TranslationeseService extends ServiceBase {
  async getEntries(): Promise<OperationResult<ITranslationeseEntry[]>> {
    try {
      const result = await this.requestor.get("api/translationese") as ITranslationeseEntry[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // Кандидатов не хранят: их всякий раз считает заново по черновикам под ручными правками.
  async getCandidates(): Promise<OperationResult<ITranslationeseCandidate[]>> {
    try {
      const result = await this.requestor.get("api/translationese/candidates") as ITranslationeseCandidate[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async createEntry(request: ITranslationeseEntryRequest): Promise<OperationResult<ITranslationeseEntry>> {
    try {
      const result = await this.requestor.post("api/translationese", request) as ITranslationeseEntry;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async updateEntry(id: number, request: ITranslationeseEntryRequest): Promise<OperationResult<ITranslationeseEntry>> {
    try {
      const result = await this.requestor.put(`api/translationese/${id}`, request) as ITranslationeseEntry;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async deleteEntry(id: number): Promise<OperationResult<void>> {
    try {
      await this.requestor.delete(`api/translationese/${id}`);
      return Result.success(undefined);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

export default new TranslationeseService();

import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { type IUpdateStatus } from "@/shared/types/update.ts";

// Обновление сервиса из GitVerse (docs/adr/0018): статус читает, проверка гоняет контейнер с
// git fetch, запуск даёт команду.
class UpdateService extends ServiceBase {
  async getStatus(): Promise<OperationResult<IUpdateStatus>> {
    try {
      const result = await this.requestor.get("api/update") as IUpdateStatus;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // Updater-контейнер в режиме проверки: git fetch + git log, несколько секунд.
  async checkUpdate(): Promise<OperationResult<IUpdateStatus>> {
    try {
      const result = await this.requestor.post("api/update/check", {}) as IUpdateStatus;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // Стартует контейнер-обновлятор; сам он переживёт перезапуск этого сервиса.
  async startUpdate(): Promise<OperationResult<void>> {
    try {
      await this.requestor.post("api/update", {});
      return Result.success(undefined);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

export default new UpdateService();

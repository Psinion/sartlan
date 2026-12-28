import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { ILlmCallEntry } from "@/shared/types";

// The journal of model calls the process remembers: read it, clear it. Nothing here is stored —
// the server forgets everything at a restart.
class LlmLogService extends ServiceBase {
  async getLog(limit = 100, projectId?: number): Promise<OperationResult<ILlmCallEntry[]>> {
    try {
      const params: Record<string, number> = { limit };

      if (projectId !== undefined) {
        params.projectId = projectId;
      }

      const result = await this.requestor.get("api/llm-log", params) as ILlmCallEntry[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async clear(): Promise<OperationResult<number>> {
    try {
      const result = await this.requestor.delete("api/llm-log") as unknown as number;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

const LlmLogServiceInstance = new LlmLogService();

export default LlmLogServiceInstance;

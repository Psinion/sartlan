import ServiceBase from "@/shared/services/ServiceBase.ts";
import { type OperationResult, Result } from "@/shared/PsiUI/utils/operationResults.ts";
import type { IGametextImportResult, IGametextSummary, ITextEntry, ITextEntryPage } from "@/shared/types";
import type { ITextEntryUpdateRequest } from "@/shared/services/base/IGametextTypes.ts";
import { mainConfig } from "@/main.config.ts";

// A game file arrives and leaves as it is on disk: the body of an import is the raw file, not a
// JSON-wrapped copy of it, and an export is a file to save — so these two calls go through fetch
// directly, where the requestor only ever sends and reads parsed JSON.
class GametextService extends ServiceBase {
  // One page of the Game Text table in reading order.
  async getEntries(projectId: number, skip: number, take: number): Promise<OperationResult<ITextEntryPage>> {
    try {
      const result = await this.requestor.get(`api/projects/${projectId}/gametext`, { skip, take }) as ITextEntryPage;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // The whole table counted, for the progress line and the buttons.
  async getSummary(projectId: number): Promise<OperationResult<IGametextSummary>> {
    try {
      const result = await this.requestor.get(`api/projects/${projectId}/gametext/summary`) as IGametextSummary;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async importEntries(
    projectId: number,
    fileText: string,
    format = "faraway",
    signal?: AbortSignal
  ): Promise<OperationResult<IGametextImportResult>> {
    try {
      const raw = await fetch(`${mainConfig.appUrl}api/projects/${projectId}/gametext/import?format=${format}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: fileText,
        signal
      });

      return Result.success(await readOk<IGametextImportResult>(raw));
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // The whole table written back in the game's own file order, saved straight to disk.
  async exportEntries(projectId: number, format = "faraway"): Promise<OperationResult<string>> {
    try {
      const raw = await fetch(`${mainConfig.appUrl}api/projects/${projectId}/gametext/export?format=${format}`);

      if (!raw.ok) {
        throw await readApiError(raw);
      }

      const fileName = readFileName(raw) ?? `gametext_${projectId}.json`;
      downloadBlob(await raw.blob(), fileName);

      return Result.success(fileName);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  // One line on its own — a single-entry batch, the same command the Run drives over many. The
  // signal stops the waiting; the entry goes back to Pending there.
  async translateEntry(entryId: number, signal?: AbortSignal): Promise<OperationResult<ITextEntry[]>> {
    try {
      const result = await this.requestor.post(`api/gametext/entries/${entryId}/translate`, null, signal) as ITextEntry[];
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }

  async updateEntry(entryId: number, params: ITextEntryUpdateRequest): Promise<OperationResult<ITextEntry>> {
    try {
      const result = await this.requestor.put(`api/gametext/entries/${entryId}`, params) as ITextEntry;
      return Result.success(result);
    }
    catch (error) {
      return this.handleError(error);
    }
  }
}

// A successful raw call answers with its JSON body; a failed one carries the backend's
// OperationError, whose description is the only part that tells the user what went wrong.
async function readOk<T>(raw: Response): Promise<T> {
  if (!raw.ok) {
    throw await readApiError(raw);
  }

  return await raw.json() as T;
}

async function readApiError(raw: Response): Promise<Error> {
  let description: string | undefined;

  try {
    const data = await raw.json() as { description?: unknown };
    description = typeof data?.description === "string" ? data.description : undefined;
  }
  catch {
    // A body that is not JSON says nothing beyond its status.
  }

  return new Error(description ?? `${raw.status} ${raw.statusText}`);
}

// The backend names the file in Content-Disposition; fall back to its own pattern.
function readFileName(raw: Response): string | null {
  const disposition = raw.headers.get("Content-Disposition");
  const match = disposition?.match(/filename="?([^"]+)"?/);

  return match?.[1] ?? null;
}

function downloadBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");

  link.href = url;
  link.download = fileName;
  link.click();

  URL.revokeObjectURL(url);
}

const GametextServiceInstance = new GametextService();

export default GametextServiceInstance;

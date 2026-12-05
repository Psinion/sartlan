import type { IResponseData } from "@/shared/PsiUI/utils/requests/requestor.ts";

// Failed requests carry the backend's OperationError: { code, codeNumber, description }.
// Only the description tells the user what actually went wrong, the status text never does.
export async function toApiError(response: IResponseData): Promise<Error> {
  // The requestor leaves the body of a failed response untouched.
  const data = response.data ?? await readBody(response.raw);
  const description = readDescription(data);

  return new Error(description ?? `${response.raw.status} ${response.raw.statusText}`);
}

async function readBody(raw: Response): Promise<unknown> {
  try {
    return await raw.json();
  }
  catch {
    return undefined;
  }
}

function readDescription(data: unknown): string | undefined {
  if (!data || typeof data !== "object" || data instanceof Array) {
    return undefined;
  }

  const { description } = data as { description?: unknown };

  return typeof description === "string" && description.trim().length > 0
    ? description
    : undefined;
}

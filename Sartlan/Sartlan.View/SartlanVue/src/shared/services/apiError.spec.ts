import { describe, expect, it } from "vitest";
import { toApiError } from "./apiError.ts";
import type { IResponseData } from "@/shared/PsiUI/utils/requests/requestor.ts";

function failedResponse(status: number, statusText: string, body: unknown): IResponseData {
  return {
    raw: {
      status,
      statusText,
      json: async () => {
        if (body === undefined) {
          throw new Error("no json body");
        }

        return body;
      }
    } as unknown as Response,
    data: null,
    error: null
  };
}

describe("toApiError", () => {
  it("prefers the description of the backend OperationError", async () => {
    const error = await toApiError(
      failedResponse(400, "Bad Request", { code: "model_server_error", description: "Сервер модели недоступен" })
    );

    expect(error.message).toBe("Сервер модели недоступен");
  });

  it("falls back to the status line when the body carries no description", async () => {
    const error = await toApiError(failedResponse(500, "Server Error", undefined));

    expect(error.message).toBe("500 Server Error");
  });
});

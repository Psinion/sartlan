import { describe, expect, it } from "vitest";
import { Result, TResultErrorType } from "@/shared/PsiUI/utils/operationResults.ts";

describe("OperationResults", () => {
  describe("Success", () => {
    it("should create success result without value", () => {
      const result = Result.success();

      expect(result.success).toBe(true);
      expect(result.error).toBe(undefined);
      expect(result.value).toBeUndefined();
    });

    it("should create success result with value", () => {
      const testValue = { data: "test" };
      const result = Result.success(testValue);

      expect(result.success).toBe(true);
      expect(result.value).toEqual(testValue);
      expect(result.error).toBe(undefined);
    });

    it("should handle different value types", () => {
      const numberResult = Result.success(42);
      const stringResult = Result.success("hello");
      const arrayResult = Result.success([1, 2, 3]);

      expect(numberResult.value).toBe(42);
      expect(stringResult.value).toBe("hello");
      expect(arrayResult.value).toEqual([1, 2, 3]);
    });
  });

  describe("Failure", () => {
    it("should create failure result", () => {
      const errorMessage = "Something went wrong";
      const result = Result.failure(errorMessage);

      expect(result.success).toBe(false);
      expect(result.error.errorType).toBe(TResultErrorType.Failure);
      expect(result.error.message).toBe(errorMessage);
    });

    it("should handle empty message", () => {
      const result = Result.failure("");
      expect(result.error.message).toBe("");
    });
  });

  describe("NotFound", () => {
    it("should create not-found result", () => {
      const errorMessage = "Item not found";
      const result = Result.notFound(errorMessage);

      expect(result.success).toBe(false);
      expect(result.error.errorType).toBe(TResultErrorType.NotFound);
      expect(result.error.message).toBe(errorMessage);
    });
  });
});

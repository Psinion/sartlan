import { useRequestor } from "@/shared/PsiUI/utils/requests/requestor.ts";

export default class ServiceBase {
  protected requestor = useRequestor();

  protected handleError(error: unknown): never {
    if (error instanceof Error) {
      throw new Error(error.message);
    }
    throw new Error("Произошла исключительная ситуация, напишите в поддержку, пожалуйста.");
  }
}

import type { Ref } from "vue";

export enum TResultErrorType {
  None,
  Multiple,
  Failure,
  NotFound,
  Forbidden,
  Timeout,
  Aborted
}

export interface IOperationError {
  errorType: TResultErrorType;
  errorCode?: number | string;
  message: string;
  errors?: IOperationError[];
}

export type OperationResult<T> = SuccessResult<T> | FailureResult<T>;

interface IBaseResult<T> {
  readonly success: boolean;
  readonly error?: IOperationError;

  isSuccess(): this is SuccessResult<T>;
  isFailure(): this is FailureResult<T>;

  onSuccess(callback: (value: T) => void): this;
  onFailure(callback: (error: IOperationError) => void): this;

  match(success: (value: T) => void, failure: (error: IOperationError) => void): this;
  matchObjective(handlers: {
    success?: (value: T) => void;
    failure?: (error: IOperationError) => void;
  }): this;
}

class SuccessResult<T> implements IBaseResult<T> {
  readonly success = true;
  readonly error = undefined;

  constructor(public readonly value: T) {}

  isSuccess(): this is SuccessResult<T> {
    return true;
  }

  isFailure(): this is FailureResult<T> {
    return false;
  }

  onSuccess(callback: (value: T) => void): this {
    callback(this.value);
    return this;
  }

  onFailure(callback: (error: IOperationError) => void): this {
    return this;
  }

  match(success: (value: T) => void, failure?: (error: IOperationError) => void): this {
    if (success !== null) {
      success(this.value);
    }
    return this;
  }

  matchObjective(handlers: {
    success?: (value: T) => void;
    failure?: (error: IOperationError) => void;
  }): this {
    handlers.success?.(this.value);
    return this;
  }
}

class FailureResult<T> implements IBaseResult<T> {
  readonly success = false;

  constructor(public readonly error: IOperationError) {}

  isSuccess(): this is SuccessResult<T> {
    return false;
  }

  isFailure(): this is FailureResult<T> {
    return true;
  }

  onSuccess(callback: (value: T) => void): this {
    return this;
  }

  onFailure(callback: (error: IOperationError) => void): this {
    callback(this.error);
    return this;
  }

  match(success: (value: T) => void, failure?: (error: IOperationError) => void): this {
    if (failure) {
      failure(this.error);
    }
    return this;
  }

  matchObjective(handlers: {
    success?: (value: T) => void;
    failure?: (error: IOperationError) => void;
  }): this {
    handlers.failure?.(this.error);
    return this;
  }
}

export abstract class Result {
  public static success(): SuccessResult<void>;
  public static success<T>(value: T): SuccessResult<T>;
  public static success<T = void>(value?: T): SuccessResult<T> {
    return new SuccessResult(value as T);
  }

  public static fromError<T = never>(error: IOperationError): FailureResult<T> {
    return new FailureResult({
      errorType: error.errorType,
      errorCode: error.errorCode,
      message: error.message,
      errors: error.errors ? [...error.errors] : undefined
    });
  }

  public static failure<T = never>(message: string, errorCode?: number | string): FailureResult<T> {
    return new FailureResult({
      errorType: TResultErrorType.Failure,
      errorCode: errorCode,
      message: message
    });
  }

  public static timeout<T = never>(message: string, errorCode?: number | string): FailureResult<T> {
    return new FailureResult({
      errorType: TResultErrorType.Timeout,
      errorCode: errorCode,
      message: message
    });
  }

  public static forbidden<T = never>(message: string, errorCode?: number | string): FailureResult<T> {
    return new FailureResult({
      errorType: TResultErrorType.Forbidden,
      errorCode: errorCode,
      message: message
    });
  }

  public static notFound<T = never>(message: string, errorCode?: number | string): FailureResult<T> {
    return new FailureResult({
      errorType: TResultErrorType.NotFound,
      errorCode: errorCode,
      message: message
    });
  }

  public static aborted<T = never>(message: string, errorCode?: number | string): FailureResult<T> {
    return new FailureResult({
      errorType: TResultErrorType.Aborted,
      errorCode: errorCode,
      message: message
    });
  }

  public static async withLoading<T>(
    action: () => Promise<OperationResult<T>>,
    loading: Ref<boolean>,
    handlers?: {
      success?: (value: T) => void;
      failure?: (error: IOperationError) => void;
    }
  ): Promise<OperationResult<T>> {
    loading.value = true;
    try {
      const result = await action();

      result.match(
        value => handlers?.success?.(value),
        error => handlers?.failure?.(error)
      );

      return result;
    }
    catch (e) {
      const error = Result.unexpectedError(e);
      handlers?.failure?.(error);
      return new FailureResult(error);
    }
    finally {
      loading.value = false;
    }
  }

  public static async withTimeout<T>(
    promise: Promise<OperationResult<T>>,
    timeoutMs: number,
    timeoutMessage: string = "Operation timeout"
  ): Promise<OperationResult<T>> {
    const abortController = new AbortController();

    const timeoutPromise = new Promise<OperationResult<T>>((resolve) => {
      const timeoutId = setTimeout(() => {
        abortController.abort();
        resolve(Result.timeout(timeoutMessage));
      }, timeoutMs);

      promise.finally(() => clearTimeout(timeoutId));
    });

    try {
      return await Promise.race([promise, timeoutPromise]);
    }
    catch (e) {
      const error = Result.unexpectedError(e);
      return new FailureResult(error);
    }
  }

  public static async all<T extends unknown[]>(
    promises: [...{ [K in keyof T]: Promise<OperationResult<T[K]>> }]
  ): Promise<OperationResult<T>> {
    try {
      const results = await Promise.all(promises);

      const errors = results
        .filter(r => !r.success)
        .map(r => r.error)
        .filter((error): error is IOperationError => error !== undefined);

      if (errors.length > 0) {
        return new FailureResult({
          errorType: TResultErrorType.Multiple,
          message: "Multiple errors occurred",
          errors: errors
        }) as OperationResult<T>;
      }

      const values = results.map(r => (r as SuccessResult<unknown>).value) as T;

      return Result.success(values) as OperationResult<T>;
    }
    catch (e) {
      return Result.failure(e instanceof Error ? e.message : String(e));
    }
  }

  private static unexpectedError(e: unknown): IOperationError {
    return {
      errorType: TResultErrorType.Failure,
      message: e instanceof Error ? e.message : "Unknown error"
    };
  }
}

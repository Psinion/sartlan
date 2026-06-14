import type { ProviderType } from "./providerSettings";

export type TLocalStorageValues = {
  providerSettings: string;
  currentProvider: ProviderType;
};

export type TLocalStorageKeys = keyof TLocalStorageValues;

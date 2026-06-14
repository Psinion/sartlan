import type { TLocalStorageKeys, TLocalStorageValues } from "@/shared/types";

// alexop.dev/posts/how-to-persist-user-data-with-localstorage-in-vue/
export class LocalStorageHandler {
  static getItem<K extends TLocalStorageKeys>(key: K): TLocalStorageValues[K] | null {
    try {
      const item = localStorage.getItem(key);
      return item ? (JSON.parse(item) as TLocalStorageValues[K]) : null;
    }
    catch (error) {
      console.error(`Error retrieving item from localStorage: ${error}`);
      return null;
    }
  }

  static setItem<K extends TLocalStorageKeys>(key: K, value: TLocalStorageValues[K]): void {
    try {
      const item = JSON.stringify(value);
      localStorage.setItem(key, item);
    }
    catch (error) {
      console.error(`Error setting item in localStorage: ${error}`);
    }
  }

  static removeItem(key: TLocalStorageKeys): void {
    localStorage.removeItem(key);
  }

  static clear(): void {
    localStorage.clear();
  }
}

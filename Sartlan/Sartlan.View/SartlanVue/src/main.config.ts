import type { App } from "vue";
import { version } from "../package.json";

interface Config {
  appUrl: string;
  version: string;
}

export const mainConfig: Config = {
  // The API is served by the same process as the page: requests go to our own origin, in dev
  // through the Vite proxy.
  appUrl: "/",
  version: version as string
};

export const MainConfigPlugin = {
  install: (Vue: App) => {
    Vue.config.globalProperties.$mainConfig = mainConfig;
  }
};

// Declaration for typescript intellisense.
declare module "@vue/runtime-core" {
  interface ComponentCustomProperties {
    $mainConfig: Config;
  }
}

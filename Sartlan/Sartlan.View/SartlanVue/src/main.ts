import { createApp } from "vue";
import "@/assets/styles/index.scss";
import App from "./App.vue";
import i18n from "@/setup/i18n.ts";
import { OhVueIcon } from "oh-vue-icons";
import importIcons from "./setup/icons-import.ts";
import { createPinia } from "pinia";
import { tooltipDirective } from "./shared/PsiUI/directives";
import Vue3Toastify from "vue3-toastify";
import { toasterDefaultGlobalOptions } from "./shared/PsiUI/utils/toaster.ts";

const app = createApp(App);

app.component("VIcon", OhVueIcon);

importIcons();

app.directive("tooltip", tooltipDirective);

app.use(createPinia());

app.use(i18n);

app.use(Vue3Toastify, toasterDefaultGlobalOptions);

app.mount("#app").$nextTick(() => {
  // Use contextBridge
  window.ipcRenderer.on("main-process-message", (_event, message) => {
    console.log(message);
  });
});

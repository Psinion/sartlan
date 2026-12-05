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
import { PsiRequestorPlugin } from "@/shared/PsiUI/utils/requests/requestor.ts";
import { toApiError } from "@/shared/services/apiError.ts";
import { mainConfig } from "@/main.config.ts";

const app = createApp(App);

app.component("VIcon", OhVueIcon);

importIcons();

app.directive("tooltip", tooltipDirective);

app.use(createPinia());

app.use(i18n);

app.use(Vue3Toastify, toasterDefaultGlobalOptions);

app.use(PsiRequestorPlugin, {
  baseUrl: mainConfig.appUrl,
  handleError: toApiError
});

app.mount("#app");

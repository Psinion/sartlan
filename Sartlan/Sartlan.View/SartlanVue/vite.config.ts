import { execSync } from "node:child_process";
import { fileURLToPath, URL } from "node:url";

import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
import vueJsx from "@vitejs/plugin-vue-jsx";

// Which commit this build is. The Docker build passes the very GIT_SHA the backend stamps into
// version.txt, so the page and the API agree; the Update page compares the backend copy against
// GitVerse. Locally there is no stamp, so the current checkout's HEAD stands in — a local page then
// reports the same short sha `git rev-parse --short HEAD` would print.
function resolveBuildVersion(): string {
  const fromBuild = process.env.GIT_SHA ?? process.env.VITE_APP_VERSION;

  if (fromBuild && fromBuild !== "unknown") {
    return fromBuild;
  }

  try {
    return execSync("git rev-parse HEAD", { cwd: fileURLToPath(new URL(".", import.meta.url)) })
      .toString()
      .trim();
  }
  catch {
    return "unknown";
  }
}

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [
    vue(),
    vueJsx()
  ],
  define: {
    __APP_VERSION__: JSON.stringify(resolveBuildVersion())
  },
  server: {
    // The API lives in the .NET process; the page always talks to its own origin, in dev too.
    proxy: {
      "/api": {
        target: "http://localhost:5000",
        changeOrigin: true
      }
    }
  },
  resolve: {
    alias: {
      "@": fileURLToPath(new URL("./src", import.meta.url)),
      "@scss-mixins": fileURLToPath(new URL("./src/assets/styles/mixins/", import.meta.url))
    }
  }
});

import js from "@eslint/js";
import ts from "typescript-eslint";
import pluginVue from "eslint-plugin-vue";
import stylistic from "@stylistic/eslint-plugin";

export default [
  {
    // Flat config has no --ignore-path; ignored folders live here.
    ignores: ["dist/**", "wwwroot/**", "coverage/**", "node_modules/**"]
  },
  js.configs.recommended,
  ...ts.configs.recommended,
  ...pluginVue.configs["flat/recommended"],
  {
    files: ["src/**/*.{js,ts}", "*.vue", "**/*.vue"],
    languageOptions: {
      parserOptions: {
        parser: "@typescript-eslint/parser"
      },
      globals: {
        // The build stamp Vite injects (vite.config.ts `define`).
        "__APP_VERSION__": "readonly"
      }
    },
    rules: {
      // Unused arguments are structural here: Vue emit validators and the no-op branches
      // of Result must declare them. Unused variables still are reported.
      "@typescript-eslint/no-unused-vars": ["warn", { args: "none" }],
      "vue/html-self-closing": ["error", {
        html: {
          void: "always",
          normal: "any",
          component: "any"
        },
        svg: "always",
        math: "always"
      }]
    }
  },
  stylistic.configs["disable-legacy"],
  stylistic.configs.customize({
    indent: 2,
    quotes: "double",
    semi: true,
    commaDangle: "never"
  })
];

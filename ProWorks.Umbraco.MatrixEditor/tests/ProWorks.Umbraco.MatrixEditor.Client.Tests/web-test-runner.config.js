import { playwrightLauncher } from "@web/test-runner-playwright";
import { esbuildPlugin } from "@web/dev-server-esbuild";
import { fileURLToPath } from "node:url";

// Tests import the real sources from src/ProWorks.Umbraco.MatrixEditor/Client/src, so the dev server
// root is the repo root. Test discovery (`files`) stays relative to this folder.
// Bare imports resolve from this package's node_modules so the client and tests share one copy.
// Set PLAYWRIGHT_CHROMIUM_PATH to use a preinstalled Chromium instead of Playwright's download.
export default {
  files: "src/**/*.test.ts",
  rootDir: "../..",
  nodeResolve: {
    rootDir: fileURLToPath(new URL(".", import.meta.url)),
    dedupe: (importee) => !importee.startsWith(".") && !importee.startsWith("/"),
  },
  plugins: [esbuildPlugin({ ts: true, tsconfig: "./tsconfig.json" })],
  browsers: [
    playwrightLauncher({
      product: "chromium",
      launchOptions: process.env.PLAYWRIGHT_CHROMIUM_PATH ? { executablePath: process.env.PLAYWRIGHT_CHROMIUM_PATH } : {},
    }),
  ],
};

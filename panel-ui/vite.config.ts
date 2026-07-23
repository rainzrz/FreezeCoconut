import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Build gera os assets diretamente em FreezeCoconut/WebUI (servido pelo WebView2).
// base "./" garante paths relativos que funcionam sob o host virtual https://app.local/
export default defineConfig({
  plugins: [react()],
  base: "./",
  build: {
    outDir: "../FreezeCoconut/WebUI",
    emptyOutDir: true,
    chunkSizeWarningLimit: 1500,
  },
});

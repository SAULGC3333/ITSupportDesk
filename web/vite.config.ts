import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    // En desarrollo, las llamadas a /api van a la API de .NET (misma "origin" para la cookie)
    proxy: { "/api": "http://localhost:5251" },
  },
  build: {
    // La API sirve la interfaz compilada desde su carpeta wwwroot
    outDir: "../api/wwwroot",
    emptyOutDir: true,
  },
  test: {
    environment: "jsdom",
    globals: true,
    setupFiles: ["./src/test/setup.ts"],
  },
});

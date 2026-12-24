import { defineConfig } from 'vite';

export default defineConfig({
  // The API serves the built page (docs/DEPLOYMENT.md).
  build: { outDir: '../src/VirtualArboretum.Api/wwwroot', emptyOutDir: true, assetsInlineLimit: 0 },
  // While developing, Vite serves the page and passes requests on to the API.
  server: { proxy: { '/api': 'http://localhost:5000' } },
});

import { defineConfig, loadEnv } from 'vite';

export default defineConfig(({ mode }) => ({
  // The API serves the built page (docs/DEPLOYMENT.md).
  build: {
    outDir: '../src/VirtualArboretum.Api/wwwroot',
    emptyOutDir: true,
    assetsInlineLimit: 0,
    chunkSizeWarningLimit: 600, // the map and h3-js, loaded only to set a place
    rolldownOptions: {
      input: { page: 'index.html', worker: 'worker/worker.ts' },
      // Browsers look for a new worker at the address of the old one, so its name must stay the same.
      output: { entryFileNames: (entry) => (entry.name === 'worker' ? 'worker.js' : 'assets/[name]-[hash].js') },
    },
  },
  // While developing, Vite serves the page and passes requests on to the API. ARBORETUM_API names another one, such as one
  // on a scratch database (web/docs/WORKING-ON-THE-PAGE.md).
  server: { proxy: { '/api': loadEnv(mode, '.', 'ARBORETUM_')['ARBORETUM_API'] ?? 'http://localhost:5000' } },
}));

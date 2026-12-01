import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
import pkg from './package.json' with { type: 'json' };

export default defineConfig({
  plugins: [react(), tailwindcss()],
  define: {
    __APP_VERSION__: JSON.stringify(process.env.BEAMDECK_VERSION || pkg.version)
  },
  build: {
    outDir: '../desktop/wwwroot',
    emptyOutDir: true
  },
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5177',
      '/ws': {
        target: 'ws://localhost:5177',
        ws: true
      }
    }
  }
});

import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  return {
    plugins: [react()],
    server: {
      port: 5173,
      strictPort: true,
      proxy: {
        // API'nin geliştirme sertifikası kendinden imzalı olduğu için secure: false
        '/api': { target: env.VITE_VEKIL_HEDEF || 'https://localhost:7256', changeOrigin: true, secure: false }
      }
    },
    build: { sourcemap: false },
    test: {
      environment: 'jsdom',
      globals: true,
      setupFiles: './src/testler/kurulum.js'
    }
  };
});

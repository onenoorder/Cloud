import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/grpc': { target: 'http://localhost:8081', changeOrigin: true, rewrite: (path) => path.replace(/^\/grpc/, '') } },
  },
});

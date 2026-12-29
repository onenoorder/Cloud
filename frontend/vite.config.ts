import react from '@vitejs/plugin-react';
import { defineConfig, loadEnv } from 'vite';
import { VitePWA } from 'vite-plugin-pwa';

const DEFAULT_BACKEND_URL = 'http://localhost:8080';

export default defineConfig(({ mode }) => {
  const backendUrl = loadEnv(mode, '.', 'VITE_').VITE_BACKEND_URL || DEFAULT_BACKEND_URL;
  return {
    plugins: [
      react(),
      VitePWA({
        registerType: 'autoUpdate',
        includeAssets: ['favicon.svg', 'apple-touch-icon.png'],
        manifest: {
          name: 'EpicCloud',
          short_name: 'EpicCloud',
          description: 'Self-hosted file storage',
          theme_color: '#1565C0',
          background_color: '#E3F2FD',
          display: 'standalone',
          start_url: '/',
          icons: [
            { src: 'pwa-192.png', sizes: '192x192', type: 'image/png' },
            { src: 'pwa-512.png', sizes: '512x512', type: 'image/png' },
            { src: 'pwa-maskable-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
          ],
        },
        workbox: {
          globPatterns: ['**/*.{js,css,html,svg,png,ico,webmanifest}'],
          navigateFallbackDenylist: [/^\/grpc/],
          runtimeCaching: [],
        },
      }),
    ],
    server: {
      port: 5173,
      proxy: { '/grpc': { target: backendUrl, changeOrigin: true, rewrite: (path) => path.replace(/^\/grpc/, '') } },
    },
  };
});

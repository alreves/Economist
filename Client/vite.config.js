import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
      // Auth server (OpenIddict) endpoints
      '/login': {
        target: 'http://localhost:5034',
        changeOrigin: true,
      },
      '/connect': {
        target: 'http://localhost:5034',
        changeOrigin: true,
      },
      '/api/account': {
        target: 'http://localhost:5034',
        changeOrigin: true,
      },
      '/api': {
        target: 'http://localhost:5033',
        changeOrigin: true,
      },
      '/health': {
        target: 'http://localhost:5033',
        changeOrigin: true,
      },
    },
  },
})


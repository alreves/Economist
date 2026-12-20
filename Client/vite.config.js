import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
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

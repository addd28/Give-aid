import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import { loadEnv } from 'vite'
import { publicDocuments } from './publicDocuments'

export default defineConfig(({ mode }) => {
  const api = (loadEnv(mode, process.cwd(), '').VITE_API_BASE_URL || 'http://localhost:5080').replace(/\/+$/, '')
  return {
  plugins: [react(), tailwindcss(), publicDocuments(api)],
  build: { rollupOptions: { output: { manualChunks: { 'react-vendor': ['react', 'react-dom', 'react-router-dom'], 'motion-vendor': ['framer-motion'] } } } },
  server: { host: 'localhost', port: 5173, strictPort: true, proxy: { '/api': api } },
  preview: { host: 'localhost', port: 4173, strictPort: true, proxy: { '/api': api } },
  test: { environment: 'jsdom', setupFiles: './src/test/setup.ts', clearMocks: true },
}})

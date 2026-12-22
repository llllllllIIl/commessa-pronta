import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import { serverFinto } from './finto/server.ts'

export default defineConfig(({ mode }) => ({
  plugins: [react(), mode === 'finto' && serverFinto()],
  server: {
    port: 5181,
    strictPort: true,
    // In modalità "finto" le risposte arrivano dal server finto, quindi niente proxy.
    proxy: mode === 'finto' ? undefined : { '/api': 'http://localhost:5081' },
  },
  build: {
    outDir: '../server/wwwroot',
    emptyOutDir: true,
  },
}))

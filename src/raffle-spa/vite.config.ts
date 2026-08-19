import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Dev: proxy API and hub calls to the Raffle API (launchSettings http profile).
// Build: emit straight into the API's wwwroot so one process serves everything (L2-001).
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': 'http://localhost:5038',
      '/hub': { target: 'http://localhost:5038', ws: true },
    },
  },
  build: {
    outDir: '../Raffle.Api/wwwroot',
    emptyOutDir: true,
  },
})

import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    headers: {
      'X-Frame-Options': 'DENY',
      'X-Content-Type-Options': 'nosniff',
       'Content-Security-Policy': "default-src 'self'; connect-src 'self' https://demo-instance-hqely2.eu1.zitadel.cloud; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; form-action 'none'; frame-ancestors 'none';",
    },
    proxy: {
      '/api': {
        target: 'http://localhost:5290', // must match the API port in Api/Properties/launchSettings.json
        changeOrigin: true,
        secure: false,
      }
    }
  }
})

import { readFileSync } from 'node:fs'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The API's local URL comes from its launch settings, so it is defined in one place.
function apiUrl(): string {
  const file = new URL('../src/ParkingGarage.Api/Properties/launchSettings.json', import.meta.url)
  const settings = JSON.parse(readFileSync(file, 'utf8'))
  return settings.profiles.http.applicationUrl
}

// https://vite.dev/config/
export default defineConfig(({ command }) => ({
  plugins: [react(), tailwindcss()],
  // The proxy is only needed by the dev server. In Docker the API serves the built files.
  server:
    command === 'serve'
      ? { proxy: Object.fromEntries(['/entries', '/exits', '/status'].map((path) => [path, apiUrl()])) }
      : undefined,
}))

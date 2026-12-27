import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    // The browser talks to one address only; Vite passes the API calls on.
    proxy: { '/api': 'http://localhost:5200' },
  },
  test: {
    environment: 'jsdom',
    env: { TZ: 'Europe/Brussels' },
  },
});

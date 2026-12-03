import { defineConfig } from '@playwright/test';
import { fileURLToPath } from 'node:url';

const evidence = new URL('../../.lead/evidence/t1/', import.meta.url);

export default defineConfig({
  testDir: './specs',
  outputDir: fileURLToPath(new URL('test-results/', evidence)),
  reporter: [
    ['list'],
    ['json', { outputFile: fileURLToPath(new URL('results.json', evidence)) }],
    ['html', { outputFolder: fileURLToPath(new URL('playwright-report/', evidence)), open: 'never' }],
  ],
  // The tests share a database and a proxy with mutable scenario state.
  workers: 1,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  use: {
    baseURL: process.env.E2E_ADMIN_URL,
    browserName: 'chromium',
    colorScheme: 'light',
    video: 'retain-on-failure',
    screenshot: { mode: 'only-on-failure', fullPage: true },
  },
  projects: [
    { name: 'phone', testIgnore: '**/demo.spec.ts', use: { viewport: { width: 375, height: 812 }, hasTouch: true, isMobile: true } },
    { name: 'laptop', use: { viewport: { width: 1280, height: 800 } } },
  ],
});

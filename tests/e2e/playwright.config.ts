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
  timeout: 90_000,
  expect: { timeout: 15_000 },
  // Use the retry to diagnose intermittent failures without passing them in CI.
  failOnFlakyTests: true,
  use: {
    baseURL: process.env.E2E_ADMIN_URL,
    browserName: 'chromium',
    colorScheme: 'light',
    video: 'retain-on-failure',
    screenshot: { mode: 'only-on-failure', fullPage: true },
  },
  projects: [
    {
      name: 'phone',
      testIgnore: '**/demo.spec.ts',
      retries: process.env.CI ? 1 : 0,
      use: { viewport: { width: 375, height: 812 }, hasTouch: true, isMobile: true },
    },
    { name: 'laptop', use: { viewport: { width: 1280, height: 800 } } },
  ],
});

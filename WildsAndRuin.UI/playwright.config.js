import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: 'tests',
  use: {
    baseURL: 'http://127.0.0.1:5148',
    channel: process.platform === 'win32' ? 'msedge' : undefined,
    launchOptions: { args: ['--enable-unsafe-swiftshader'] }
  },
  webServer: {
    command: 'dotnet run --project ../WildsAndRuin.API --no-build --urls http://127.0.0.1:5148',
    url: 'http://127.0.0.1:5148/health'
  }
});

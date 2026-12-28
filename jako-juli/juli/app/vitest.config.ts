import os from 'node:os';
import { defineConfig } from 'vitest/config';

// The tests run beside the user's own work: at the lowest priority (the worker processes inherit it)
// and, unless the command line says otherwise, in no more than four processes (22 Dec 2026).
os.setPriority(0, os.constants.priority.PRIORITY_LOW);

export default defineConfig({
  test: {
    include: ['tests/unit/**/*.test.ts', 'tests/integration/**/*.test.ts'],
    environment: 'node',
    testTimeout: 120_000,
    pool: 'forks',
    poolOptions: { forks: { minForks: 1, maxForks: 4 } },
  },
});

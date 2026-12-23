import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

// Vitest globals are not enabled, so Testing Library cannot register its own
// automatic cleanup. Unmount rendered components after every test.
afterEach(() => {
  cleanup();
});

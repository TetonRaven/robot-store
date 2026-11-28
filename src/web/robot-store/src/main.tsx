import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import App from './App.tsx';
import { initializeConfig } from './config/env';

async function bootstrap(): Promise<void> {
  await initializeConfig();

  const root = document.getElementById('root');

  if (!root) {
    throw new Error('Root element not found');
  }

  createRoot(root).render(
    <StrictMode>
      <App />
    </StrictMode>
  );
}

bootstrap().catch((error: unknown) => {
  console.error('Application startup failed:', error);

  const root = document.getElementById('root');

  if (root) {
    root.textContent = 'Application initialization failed.';
  }
});

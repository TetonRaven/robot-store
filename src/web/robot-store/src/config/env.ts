interface AppConfig {
  readonly apiBaseUrl: string;
}

let config: AppConfig | undefined;

export async function initializeConfig(): Promise<void> {
  const response = await fetch('/config.json', {
    cache: 'no-store',
  });

  if (!response.ok) {
    throw new Error(
      `Failed to load configuration: ${response.status.toString()}`
    );
  }

  const data: unknown = await response.json();

  if (
    typeof data !== 'object' ||
    data === null ||
    !('apiBaseUrl' in data) ||
    typeof data.apiBaseUrl !== 'string' ||
    !data.apiBaseUrl.trim()
  ) {
    throw new Error('Invalid application configuration.');
  }

  config = Object.freeze({
    apiBaseUrl: data.apiBaseUrl.replace(/\/+$/, ''),
  });
}

export function getConfig(): AppConfig {
  if (!config) {
    throw new Error('Application configuration not initialized.');
  }

  return config;
}
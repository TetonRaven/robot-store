import { getConfig } from '../config/env';

export class ApiError extends Error {
  readonly status: number;
  
  constructor(status: number, message: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

export async function apiGet<T>(path: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch(`${getConfig().apiBaseUrl}${path}`, {
    headers: { Accept: 'application/json' },
    signal,
  });

  if (!response.ok) {
    throw new ApiError(response.status, `Request to ${path} failed with status ${String(response.status)}`);
  }

  return (await response.json()) as T;
}

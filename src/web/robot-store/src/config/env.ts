const apiBaseUrl = import.meta.env.VITE_API_BASE_URL
  ?? 'http://localhost:5158/api';

if (!apiBaseUrl) {
  throw new Error('VITE_API_BASE_URL is not configured. See .env.example.');
}

export const config = {
  apiBaseUrl: apiBaseUrl.replace(/\/+$/, ''),
} as const;

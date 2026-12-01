import type { AuthResponse, ProblemSummary, ReviewResult } from './types';

export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

interface ApiClientConfig {
  getToken: () => string | null;
  onUnauthorized: () => void;
}

let config: ApiClientConfig = {
  getToken: () => null,
  onUnauthorized: () => {},
};

export function configureApiClient(nextConfig: ApiClientConfig): void {
  config = nextConfig;
}

const BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/+$/, '') ?? '';

async function request<T>(path: string, init: RequestInit = {}, includeAuth = true): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  if (includeAuth) {
    const token = config.getToken();
    if (token) {
      headers.set('Authorization', `Bearer ${token}`);
    }
  }

  const response = await fetch(`${BASE_URL}${path}`, {
    ...init,
    headers,
  });

  if (response.status === 401 && includeAuth) {
    config.onUnauthorized();
    throw new ApiError(401, 'Session expired. Please log in again.');
  }

  if (!response.ok) {
    const message = await extractErrorMessage(response);
    throw new ApiError(response.status, message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

async function extractErrorMessage(response: Response): Promise<string> {
  try {
    const data = (await response.json()) as { message?: string; errors?: string[] | Record<string, string[]>; title?: string };
    if (data.message) {
      return data.message;
    }
    if (Array.isArray(data.errors) && data.errors.length > 0) {
      return data.errors.join(' ');
    }
    if (data.errors && typeof data.errors === 'object') {
      const flat = Object.values(data.errors).flat();
      if (flat.length > 0) {
        return flat.join(' ');
      }
    }
    if (data.title) {
      return data.title;
    }
  } catch {
    // Non-JSON response body
  }
  if (response.status === 429) {
    return 'Too many attempts. Please wait a minute and try again.';
  }

  return `Request failed (${response.status})`;
}

export const api = {
  register(email: string, password: string): Promise<AuthResponse> {
    return request<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }, false);
  },

  login(email: string, password: string): Promise<AuthResponse> {
    return request<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }, false);
  },

  getActiveProblems(): Promise<ProblemSummary[]> {
    return request<ProblemSummary[]>('/api/problems');
  },

  getArchivedProblems(): Promise<ProblemSummary[]> {
    return request<ProblemSummary[]>('/api/problems/archived');
  },

  createProblem(payload: { name: string; source: string; url: string | null; localDate: string }): Promise<ProblemSummary> {
    return request<ProblemSummary>('/api/problems', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  updateProblem(id: number, payload: { name: string; source: string; url: string | null }): Promise<ProblemSummary> {
    return request<ProblemSummary>(`/api/problems/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    });
  },

  archiveProblem(id: number): Promise<ProblemSummary> {
    return request<ProblemSummary>(`/api/problems/${id}/archive`, {
      method: 'POST',
    });
  },

  restoreProblem(id: number): Promise<ProblemSummary> {
    return request<ProblemSummary>(`/api/problems/${id}/restore`, {
      method: 'POST',
    });
  },

  getReviewQueue(localDate: string): Promise<ProblemSummary[]> {
    return request<ProblemSummary[]>(`/api/review?date=${encodeURIComponent(localDate)}`);
  },

  submitReview(id: number, result: ReviewResult, localDate: string): Promise<ProblemSummary> {
    return request<ProblemSummary>(`/api/review/${id}/result`, {
      method: 'POST',
      body: JSON.stringify({ result, localDate }),
    });
  },

  snoozeProblem(id: number, postponeDays: number, localDate: string): Promise<ProblemSummary> {
    return request<ProblemSummary>(`/api/review/${id}/snooze`, {
      method: 'POST',
      body: JSON.stringify({ postponeDays, localDate }),
    });
  },

  undoLastReview(id: number): Promise<ProblemSummary> {
    return request<ProblemSummary>(`/api/review/${id}/undo`, {
      method: 'POST',
    });
  },
};

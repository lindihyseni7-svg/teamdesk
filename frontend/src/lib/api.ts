// A small wrapper around fetch for talking to the TeamDesk API.
//
// - Adds "Authorization: Bearer <token>" to every request.
// - When the access token has expired (401), it gets a new one with the refresh cookie and retries once.
// - Turns error responses (ProblemDetails) into an ApiError with a readable message.

import type { AuthResponse } from "./types";

let accessToken: string | null = null;
let onSessionExpired: (() => void) | null = null;

export function setAccessToken(token: string | null) {
  accessToken = token;
}

/** Called by AuthProvider: what to do when the session cannot be refreshed any more. */
export function setSessionExpiredHandler(handler: () => void) {
  onSessionExpired = handler;
}

export class ApiError extends Error {
  constructor(
    message: string,
    public status: number,
    public fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
  }
}

// ── Refreshing the access token ──────────────────────────────────────────────

let refreshPromise: Promise<AuthResponse | null> | null = null;

/**
 * Asks for a new access token using the httpOnly refresh cookie.
 * If several requests fail at the same time, they all wait for the same single refresh.
 */
export function refreshSession(): Promise<AuthResponse | null> {
  refreshPromise ??= fetch("/api/auth/refresh", { method: "POST" })
    .then(async (response) => {
      if (!response.ok) return null;
      const session = (await response.json()) as AuthResponse;
      setAccessToken(session.accessToken);
      return session;
    })
    .catch(() => null)
    .finally(() => {
      refreshPromise = null;
    });

  return refreshPromise;
}

// ── Requests ─────────────────────────────────────────────────────────────────

async function request<T>(path: string, init: RequestInit = {}, canRetry = true): Promise<T> {
  const headers = new Headers(init.headers);
  if (accessToken) headers.set("Authorization", `Bearer ${accessToken}`);
  if (init.body && !(init.body instanceof FormData)) headers.set("Content-Type", "application/json");

  const response = await fetch(`/api${path}`, { ...init, headers });

  if (response.status === 401 && canRetry && !path.startsWith("/auth/")) {
    const session = await refreshSession();
    if (session) return request<T>(path, init, false);
    onSessionExpired?.();
  }

  if (!response.ok) throw await toApiError(response);
  if (response.status === 204) return undefined as T;

  const contentType = response.headers.get("Content-Type") ?? "";
  return (contentType.includes("json") ? response.json() : response.blob()) as Promise<T>;
}

async function toApiError(response: Response): Promise<ApiError> {
  if (response.status === 429) {
    return new ApiError("Too many attempts. Please wait a minute and try again.", 429);
  }

  try {
    const problem = await response.json();
    const fieldErrors: Record<string, string[]> = problem.errors ?? {};
    const firstFieldError = Object.values(fieldErrors)[0]?.[0];
    const message = problem.detail ?? firstFieldError ?? problem.title ?? "Something went wrong.";
    return new ApiError(message, response.status, fieldErrors);
  } catch {
    return new ApiError("Something went wrong. Please try again.", response.status);
  }
}

const json = (body: unknown) => JSON.stringify(body);

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown) => request<T>(path, { method: "POST", body: body === undefined ? undefined : json(body) }),
  put: <T>(path: string, body: unknown) => request<T>(path, { method: "PUT", body: json(body) }),
  patch: <T>(path: string, body?: unknown) => request<T>(path, { method: "PATCH", body: body === undefined ? undefined : json(body) }),
  delete: <T = void>(path: string) => request<T>(path, { method: "DELETE" }),
  upload: <T>(path: string, form: FormData) => request<T>(path, { method: "POST", body: form }),
};

/** Builds "?a=1&b=2" from an object, skipping empty values. */
export function toQueryString(params: Record<string, string | number | boolean | null | undefined>) {
  const query = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "" && value !== false) {
      query.set(key, String(value));
    }
  }
  const text = query.toString();
  return text ? `?${text}` : "";
}

/** Downloads a protected file (it needs the Bearer token, so a plain <a href> would not work). */
export async function downloadFile(path: string, fileName: string) {
  const blob = await api.get<Blob>(path);
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}

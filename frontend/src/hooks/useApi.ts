"use client";

import { useCallback, useEffect, useState } from "react";
import { api } from "@/lib/api";

interface Result<T> {
  key: string | null; // which request this result belongs to
  data: T | null;
  error: string | null;
}

/**
 * Loads data from the API when the component appears (and again when `path` changes).
 *
 *   const { data, isLoading, error, reload } = useApi<Ticket[]>("/tickets");
 *
 * Pass `null` as the path to wait (for example until you know the ticket id).
 * While new data loads, the old data stays on screen, so lists do not flicker.
 */
export function useApi<T>(path: string | null) {
  const [version, setVersion] = useState(0);
  const [result, setResult] = useState<Result<T>>({ key: null, data: null, error: null });

  const key = path === null ? null : `${path}#${version}`;

  useEffect(() => {
    if (path === null || key === null) return;

    let ignore = false; // the user may navigate away before the response arrives

    api
      .get<T>(path)
      .then((data) => !ignore && setResult({ key, data, error: null }))
      .catch((err: Error) => !ignore && setResult((old) => ({ key, data: old.data, error: err.message })));

    return () => {
      ignore = true;
    };
  }, [path, key]);

  const reload = useCallback(() => setVersion((v) => v + 1), []);
  const setData = useCallback((data: T) => setResult((old) => ({ ...old, data })), []);

  return {
    data: result.data,
    error: result.error,
    isLoading: key !== null && result.key !== key, // still waiting for the newest request
    reload,
    setData,
  };
}

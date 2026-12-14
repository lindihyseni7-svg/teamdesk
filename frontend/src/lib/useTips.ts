"use client";

import { useState } from "react";

const STORAGE_KEY = "td_hide_tips";

/**
 * Remembers (in the browser) if the user has hidden the help tips.
 * The pages behind the login only render in the browser, so reading localStorage here is safe.
 */
export function useTips() {
  const [hidden, setHidden] = useState(() => typeof window !== "undefined" && localStorage.getItem(STORAGE_KEY) === "1");

  const setTipsHidden = (value: boolean) => {
    localStorage.setItem(STORAGE_KEY, value ? "1" : "0");
    setHidden(value);
  };

  return { tipsHidden: hidden, setTipsHidden };
}

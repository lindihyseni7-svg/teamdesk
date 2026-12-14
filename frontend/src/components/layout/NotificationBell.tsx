"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { api } from "@/lib/api";

const REFRESH_EVERY_MS = 30_000;

/** The bell in the header. Asks the API for the unread count every 30 seconds. */
export function NotificationBell() {
  const [unread, setUnread] = useState(0);

  useEffect(() => {
    const load = () =>
      api
        .get<{ count: number }>("/notifications/unread-count")
        .then((result) => setUnread(result.count))
        .catch(() => undefined); // a failed poll is not important, we try again later

    load();
    const timer = setInterval(load, REFRESH_EVERY_MS);
    return () => clearInterval(timer);
  }, []);

  return (
    <Link
      href="/notifications"
      className="relative rounded-lg p-2 text-slate-500 hover:bg-slate-100 hover:text-slate-900"
      aria-label={`Notifications (${unread} unread)`}
    >
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} className="size-5">
        <path strokeLinecap="round" strokeLinejoin="round" d="M15 17h5l-1.4-1.4A2 2 0 0 1 18 14.2V11a6 6 0 1 0-12 0v3.2a2 2 0 0 1-.6 1.4L4 17h5m6 0a3 3 0 1 1-6 0" />
      </svg>
      {unread > 0 && (
        <span className="absolute -right-0.5 -top-0.5 flex h-4.5 min-w-4.5 items-center justify-center rounded-full bg-red-500 px-1 text-[10px] font-semibold text-white">
          {unread > 99 ? "99+" : unread}
        </span>
      )}
    </Link>
  );
}

"use client";

import Link from "next/link";
import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { EmptyState, ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Card, PageHeader } from "@/components/ui/Layout";
import { Pagination } from "@/components/ui/Pagination";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { api } from "@/lib/api";
import { timeAgo } from "@/lib/format";
import type { Notification, PagedResult } from "@/lib/types";

export default function NotificationsPage() {
  const [page, setPage] = useState(1);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const { data, error, isLoading, reload } = useApi<PagedResult<Notification>>(
    `/notifications?page=${page}&unreadOnly=${unreadOnly}`,
  );

  const markAllRead = async () => {
    await api.patch("/notifications/read-all");
    reload();
  };

  const markRead = (notification: Notification) => {
    if (!notification.isRead) api.patch(`/notifications/${notification.id}/read`).catch(() => undefined);
  };

  return (
    <>
      <PageHeader
        title="Notifications"
        actions={
          <>
            <Button variant="secondary" onClick={() => { setUnreadOnly(!unreadOnly); setPage(1); }}>
              {unreadOnly ? "Show all" : "Unread only"}
            </Button>
            <Button onClick={markAllRead}>Mark all as read</Button>
          </>
        }
      />
      <PageTip page="notifications" />

      <ErrorMessage message={error} />
      {isLoading && !data ? (
        <Spinner />
      ) : data?.items.length === 0 ? (
        <EmptyState title="You are all caught up" description="New updates about your tickets will show up here." />
      ) : (
        data && (
          <Card padded={false}>
            <ul className="divide-y divide-slate-100">
              {data.items.map((n) => (
                <li key={n.id}>
                  <Link
                    href={n.ticketId ? `/tickets/${n.ticketId}` : "#"}
                    onClick={() => markRead(n)}
                    className="flex items-start gap-3 px-5 py-4 hover:bg-slate-50"
                  >
                    <span className={`mt-1.5 size-2 shrink-0 rounded-full ${n.isRead ? "bg-transparent" : "bg-brand-500"}`} />
                    <div className="flex-1">
                      <p className={`text-sm ${n.isRead ? "text-slate-600" : "font-medium text-slate-900"}`}>{n.message}</p>
                      <p className="mt-0.5 text-xs text-slate-400">
                        {n.ticketNumber && `${n.ticketNumber} · `}
                        {timeAgo(n.createdAt)}
                      </p>
                    </div>
                  </Link>
                </li>
              ))}
            </ul>
            <div className="border-t border-slate-100">
              <Pagination page={data.page} totalPages={data.totalPages} totalCount={data.totalCount} onChange={setPage} />
            </div>
          </Card>
        )
      )}
    </>
  );
}

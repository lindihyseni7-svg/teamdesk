"use client";

import Link from "next/link";
import { useState } from "react";
import { describeActivity } from "@/components/tickets/ActivityTimeline";
import { ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Select } from "@/components/ui/Form";
import { Card, PageHeader } from "@/components/ui/Layout";
import { Pagination } from "@/components/ui/Pagination";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { toQueryString } from "@/lib/api";
import { formatDate, humanize } from "@/lib/format";
import type { Activity, PagedResult } from "@/lib/types";

const ACTIONS = ["Created", "Updated", "StatusChanged", "PriorityChanged", "Assigned", "Unassigned", "Commented", "AttachmentAdded", "Escalated"];

/** Everything that happened in the system, newest first (admins only). */
export default function ActivityPage() {
  const [action, setAction] = useState("");
  const [page, setPage] = useState(1);
  const { data, error } = useApi<PagedResult<Activity>>(`/activity${toQueryString({ action, page })}`);

  return (
    <>
      <PageHeader
        title="Activity log"
        description="Every change on every ticket."
        actions={
          <Select className="w-auto" value={action} onChange={(e) => { setAction(e.target.value); setPage(1); }}>
            <option value="">All actions</option>
            {ACTIONS.map((a) => <option key={a} value={a}>{humanize(a)}</option>)}
          </Select>
        }
      />
      <PageTip page="activity" />

      <ErrorMessage message={error} />
      {!data ? (
        <Spinner />
      ) : (
        <Card padded={false}>
          <ul className="divide-y divide-slate-100">
            {data.items.map((item) => (
              <li key={item.id} className="flex flex-wrap items-baseline justify-between gap-2 px-5 py-3 text-sm">
                <p className="text-slate-700">
                  <span className="font-medium text-slate-900">{item.actorName}</span> {describeActivity(item)}
                  {item.ticketId && (
                    <>
                      {" on "}
                      <Link href={`/tickets/${item.ticketId}`} className="font-medium text-brand-600 hover:text-brand-700">
                        {item.ticketNumber}
                      </Link>
                    </>
                  )}
                </p>
                <span className="text-xs text-slate-400">{formatDate(item.createdAt)}</span>
              </li>
            ))}
          </ul>
          <div className="border-t border-slate-100">
            <Pagination page={data.page} totalPages={data.totalPages} totalCount={data.totalCount} onChange={setPage} />
          </div>
        </Card>
      )}
    </>
  );
}

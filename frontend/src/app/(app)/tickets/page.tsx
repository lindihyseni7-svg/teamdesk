"use client";

import Link from "next/link";
import { Suspense, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { OverdueBadge, PriorityBadge, StatusBadge } from "@/components/tickets/TicketBadges";
import { ButtonLink } from "@/components/ui/Button";
import { EmptyState, ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Input, Select } from "@/components/ui/Form";
import { Card, PageHeader } from "@/components/ui/Layout";
import { Pagination } from "@/components/ui/Pagination";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { useAuth } from "@/lib/auth";
import { timeAgo, humanize } from "@/lib/format";
import { Permissions } from "@/lib/permissions";
import { PRIORITIES, STATUSES, type Category, type PagedResult, type TicketListItem } from "@/lib/types";

// The filters live in the URL (?status=Open&page=2), so a filtered list can be
// bookmarked and the browser back button works. useSearchParams needs <Suspense>.
export default function TicketsPage() {
  return (
    <Suspense fallback={<Spinner />}>
      <TicketList />
    </Suspense>
  );
}

const FILTER_KEYS = ["status", "priority", "categoryId", "assigneeId", "unassigned", "overdue", "search", "sort", "page"];

function TicketList() {
  const { can } = useAuth();
  const router = useRouter();
  const params = useSearchParams();
  const [search, setSearch] = useState(params.get("search") ?? "");

  // Build the API URL from the same query string.
  const query = new URLSearchParams();
  FILTER_KEYS.forEach((key) => params.get(key) && query.set(key, params.get(key)!));
  const { data, error, isLoading } = useApi<PagedResult<TicketListItem>>(`/tickets?${query}`);
  const categories = useApi<Category[]>("/categories");

  /** Changes one filter and goes back to page 1. */
  const setFilter = (key: string, value: string) => {
    const next = new URLSearchParams(params);
    if (value) next.set(key, value);
    else next.delete(key);
    if (key !== "page") next.delete("page");
    router.replace(`/tickets?${next}`);
  };

  const isStaff = can(Permissions.TicketsViewTeam);
  const hasFilters = FILTER_KEYS.some((key) => key !== "page" && params.get(key));

  return (
    <>
      <PageHeader
        title="Tickets"
        description={isStaff ? "All tickets you can work on." : "Your support requests."}
        actions={can(Permissions.TicketsCreate) && <ButtonLink href="/tickets/new">New ticket</ButtonLink>}
      />
      <PageTip page="tickets" />

      <Card padded={false}>
        {/* Filters */}
        <div className="flex flex-wrap gap-3 border-b border-slate-100 p-4">
          <form
            className="min-w-48 flex-1"
            onSubmit={(e) => {
              e.preventDefault();
              setFilter("search", search.trim());
            }}
          >
            <Input placeholder="Search by number or title…" value={search} onChange={(e) => setSearch(e.target.value)} />
          </form>

          <Select className="w-auto" value={params.get("status") ?? ""} onChange={(e) => setFilter("status", e.target.value)}>
            <option value="">All statuses</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>{humanize(s)}</option>
            ))}
          </Select>

          <Select className="w-auto" value={params.get("priority") ?? ""} onChange={(e) => setFilter("priority", e.target.value)}>
            <option value="">All priorities</option>
            {PRIORITIES.map((p) => (
              <option key={p}>{p}</option>
            ))}
          </Select>

          <Select className="w-auto" value={params.get("categoryId") ?? ""} onChange={(e) => setFilter("categoryId", e.target.value)}>
            <option value="">All categories</option>
            {categories.data?.map((c) => (
              <option key={c.id} value={c.id}>{c.name}</option>
            ))}
          </Select>

          <Select className="w-auto" value={params.get("sort") ?? ""} onChange={(e) => setFilter("sort", e.target.value)}>
            <option value="">Newest first</option>
            <option value="Oldest">Oldest first</option>
            <option value="Priority">Priority</option>
            <option value="DueDate">Due date</option>
          </Select>

          {isStaff && (
            <Select
              className="w-auto"
              value={params.get("overdue") ? "overdue" : params.get("unassigned") ? "unassigned" : ""}
              onChange={(e) => {
                const next = new URLSearchParams(params);
                next.delete("overdue");
                next.delete("unassigned");
                next.delete("page");
                if (e.target.value) next.set(e.target.value, "true");
                router.replace(`/tickets?${next}`);
              }}
            >
              <option value="">Any</option>
              <option value="unassigned">Unassigned</option>
              <option value="overdue">Overdue</option>
            </Select>
          )}

          {hasFilters && (
            <button
              className="text-sm text-slate-500 hover:text-slate-900"
              onClick={() => {
                setSearch("");
                router.replace("/tickets");
              }}
            >
              Clear filters
            </button>
          )}
        </div>

        <ErrorMessage message={error} />
        {isLoading && !data ? (
          <Spinner />
        ) : data && data.items.length === 0 ? (
          <div className="p-4">
            <EmptyState title="No tickets found" description={hasFilters ? "Try other filters." : "Nothing here yet."} />
          </div>
        ) : (
          data && (
            <>
              <TicketTable tickets={data.items} showCustomer={isStaff} />
              <div className="border-t border-slate-100">
                <Pagination
                  page={data.page}
                  totalPages={data.totalPages}
                  totalCount={data.totalCount}
                  onChange={(page) => setFilter("page", String(page))}
                />
              </div>
            </>
          )
        )}
      </Card>
    </>
  );
}

function TicketTable({ tickets, showCustomer }: { tickets: TicketListItem[]; showCustomer: boolean }) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead className="text-xs uppercase text-slate-500">
          <tr className="border-b border-slate-100">
            <th className="px-5 py-3 font-medium">Ticket</th>
            <th className="px-5 py-3 font-medium">Status</th>
            <th className="px-5 py-3 font-medium">Priority</th>
            {showCustomer && <th className="px-5 py-3 font-medium">Customer</th>}
            <th className="px-5 py-3 font-medium">Assignee</th>
            <th className="px-5 py-3 font-medium">Updated</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100">
          {tickets.map((ticket) => (
            <tr key={ticket.id} className="hover:bg-slate-50">
              <td className="px-5 py-3">
                <Link href={`/tickets/${ticket.id}`} className="font-medium text-slate-900 hover:text-brand-700">
                  {ticket.title}
                </Link>
                <div className="mt-0.5 flex items-center gap-2 text-xs text-slate-500">
                  {ticket.number} · {ticket.categoryName}
                  <OverdueBadge isOverdue={ticket.isOverdue} isEscalated={ticket.isEscalated} />
                </div>
              </td>
              <td className="px-5 py-3"><StatusBadge status={ticket.status} /></td>
              <td className="px-5 py-3"><PriorityBadge priority={ticket.priority} /></td>
              {showCustomer && <td className="px-5 py-3 text-slate-600">{ticket.customerName}</td>}
              <td className="px-5 py-3 text-slate-600">{ticket.assigneeName ?? <span className="text-slate-400">—</span>}</td>
              <td className="whitespace-nowrap px-5 py-3 text-slate-500">{timeAgo(ticket.updatedAt)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

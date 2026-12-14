"use client";

import Link from "next/link";
import { Suspense } from "react";
import { useParams } from "next/navigation";
import { PageTip } from "@/components/guide/PageTip";
import { ActivityTimeline } from "@/components/tickets/ActivityTimeline";
import { AttachmentList } from "@/components/tickets/AttachmentList";
import { CommentThread } from "@/components/tickets/CommentThread";
import { SlaTimer } from "@/components/tickets/SlaTimer";
import { TicketActions } from "@/components/tickets/TicketActions";
import { OverdueBadge, PriorityBadge, StatusBadge } from "@/components/tickets/TicketBadges";
import { ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Card } from "@/components/ui/Layout";
import { useApi } from "@/lib/useApi";
import { useAuth } from "@/lib/auth";
import { formatDate } from "@/lib/format";
import { Permissions } from "@/lib/permissions";
import type { Activity, Attachment, Comment, TicketDetails } from "@/lib/types";

export default function TicketPage() {
  return (
    <Suspense fallback={<Spinner />}>
      <TicketView />
    </Suspense>
  );
}

function TicketView() {
  const { id } = useParams<{ id: string }>();
  const { can } = useAuth();

  // Four small requests. When something changes we reload only what is needed.
  const ticket = useApi<TicketDetails>(`/tickets/${id}`);
  const comments = useApi<Comment[]>(`/tickets/${id}/comments`);
  const attachments = useApi<Attachment[]>(`/tickets/${id}/attachments`);
  const activity = useApi<Activity[]>(can(Permissions.ActivityView) ? `/tickets/${id}/activity` : null);

  const reloadAll = () => {
    ticket.reload();
    comments.reload();
    attachments.reload();
    activity.reload();
  };

  if (ticket.isLoading && !ticket.data) return <Spinner />;
  if (!ticket.data) return <ErrorMessage message={ticket.error ?? "Ticket not found."} />;

  const t = ticket.data;
  // Files added with the ticket itself (not inside a comment).
  const ticketFiles = attachments.data?.filter((file) => file.commentId === null) ?? [];

  return (
    <>
      <Link href="/tickets" className="text-sm text-slate-500 hover:text-slate-900">
        ← Back to tickets
      </Link>

      <div className="mb-6 mt-3">
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-sm font-medium text-slate-500">{t.number}</span>
          <StatusBadge status={t.status} />
          <PriorityBadge priority={t.priority} />
          <OverdueBadge isOverdue={t.isOverdue} isEscalated={t.isEscalated} />
        </div>
        <h1 className="mt-2 text-2xl font-semibold tracking-tight text-slate-900">{t.title}</h1>
      </div>

      <PageTip page="ticket" />

      <div className="grid gap-6 lg:grid-cols-3">
        {/* Left: description and conversation */}
        <div className="space-y-6 lg:col-span-2">
          <Card>
            <p className="mb-3 text-sm text-slate-500">
              <span className="font-medium text-slate-900">{t.customerName}</span> opened this ticket on {formatDate(t.createdAt)}
            </p>
            <p className="whitespace-pre-wrap text-sm text-slate-700">{t.description}</p>
            <AttachmentList attachments={ticketFiles} />
            {t.closeReason && (
              <p className="mt-4 rounded-lg bg-slate-50 p-3 text-sm text-slate-600">
                <span className="font-medium">Closed because:</span> {t.closeReason}
              </p>
            )}
          </Card>

          <div>
            <h2 className="mb-3 text-sm font-semibold text-slate-900">Conversation</h2>
            <CommentThread
              ticketId={t.id}
              comments={comments.data ?? []}
              canReply={t.status !== "Closed"}
              onChanged={reloadAll}
            />
          </div>
        </div>

        {/* Right: actions, details, SLA, activity */}
        <div className="space-y-6">
          <Card title="Actions">
            <TicketActions
              ticket={t}
              onChanged={(updated) => {
                ticket.setData(updated);
                activity.reload();
              }}
            />
          </Card>

          <Card title="Details">
            <dl className="space-y-2 text-sm">
              <Detail label="Category" value={t.categoryName} />
              <Detail label="Team" value={t.teamName} />
              <Detail label="Assignee" value={t.assigneeName ?? "Unassigned"} />
              <Detail label="Last update" value={formatDate(t.updatedAt)} />
              {t.resolvedAt && <Detail label="Resolved" value={formatDate(t.resolvedAt)} />}
              {t.closedAt && <Detail label="Closed" value={formatDate(t.closedAt)} />}
            </dl>
          </Card>

          <Card title="SLA">
            <SlaTimer ticket={t} />
          </Card>

          {activity.data && (
            <Card title="Activity">
              <ActivityTimeline items={activity.data} />
            </Card>
          )}
        </div>
      </div>
    </>
  );
}

function Detail({ label, value }: { label: string; value: string | null }) {
  return (
    <div className="flex justify-between gap-4">
      <dt className="text-slate-500">{label}</dt>
      <dd className="text-right text-slate-900">{value ?? "—"}</dd>
    </div>
  );
}

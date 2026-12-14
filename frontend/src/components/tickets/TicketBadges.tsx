import { Badge, type BadgeColor } from "../ui/Layout";
import { humanize } from "@/lib/format";
import type { TicketPriority, TicketStatus } from "@/lib/types";

const statusColors: Record<TicketStatus, BadgeColor> = {
  Open: "blue",
  InProgress: "indigo",
  Resolved: "green",
  Closed: "gray",
};

const priorityColors: Record<TicketPriority, BadgeColor> = {
  Low: "gray",
  Medium: "yellow",
  High: "orange",
  Urgent: "red",
};

export function StatusBadge({ status }: { status: TicketStatus }) {
  return <Badge color={statusColors[status]}>{humanize(status)}</Badge>;
}

export function PriorityBadge({ priority }: { priority: TicketPriority }) {
  return <Badge color={priorityColors[priority]}>{priority}</Badge>;
}

export function OverdueBadge({ isOverdue, isEscalated }: { isOverdue: boolean; isEscalated: boolean }) {
  if (isEscalated) return <Badge color="red">Escalated</Badge>;
  if (isOverdue) return <Badge color="red">Overdue</Badge>;
  return null;
}

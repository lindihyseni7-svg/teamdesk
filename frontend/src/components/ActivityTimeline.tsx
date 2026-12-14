import { humanize, timeAgo } from "@/lib/format";
import type { Activity } from "@/lib/types";

/** "Dren Berisha changed status from Open to In progress" */
export function describeActivity(item: Activity) {
  const from = item.oldValue ? humanize(item.oldValue) : null;
  const to = item.newValue ? humanize(item.newValue) : null;

  switch (item.action) {
    case "Created":
      return "created the ticket";
    case "Updated":
      return "edited the ticket";
    case "StatusChanged":
      return `changed status from ${from} to ${to}`;
    case "PriorityChanged":
      return `changed priority from ${from} to ${to}`;
    case "Assigned":
      return `assigned the ticket to ${item.newValue}`;
    case "Unassigned":
      return "removed the assignee";
    case "Commented":
      return "added a comment";
    case "AttachmentAdded":
      return `attached ${item.newValue}`;
    case "Escalated":
      return "escalated the ticket (SLA missed)";
    default:
      return humanize(item.action).toLowerCase();
  }
}

export function ActivityTimeline({ items }: { items: Activity[] }) {
  if (items.length === 0) return <p className="text-sm text-slate-500">No activity yet.</p>;

  return (
    <ol className="space-y-4 border-l border-slate-200 pl-4">
      {items.map((item) => (
        <li key={item.id} className="relative">
          <span className="absolute -left-[21px] top-1.5 size-2.5 rounded-full border-2 border-white bg-brand-500" />
          <p className="text-sm text-slate-700">
            <span className="font-medium text-slate-900">{item.actorName}</span> {describeActivity(item)}
          </p>
          <p className="text-xs text-slate-400">{timeAgo(item.createdAt)}</p>
        </li>
      ))}
    </ol>
  );
}

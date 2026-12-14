import { humanize } from "@/lib/format";
import type { CountByKey } from "@/lib/types";

/** Horizontal bars, e.g. tickets per status. */
export function BreakdownList({ items }: { items: CountByKey[] }) {
  const total = items.reduce((sum, item) => sum + item.count, 0);
  if (total === 0) return <p className="text-sm text-slate-500">No tickets.</p>;

  return (
    <ul className="space-y-3">
      {items.map((item) => (
        <li key={item.key}>
          <div className="mb-1 flex justify-between text-sm">
            <span className="text-slate-700">{humanize(item.key)}</span>
            <span className="font-medium text-slate-900">{item.count}</span>
          </div>
          <div className="h-2 rounded-full bg-slate-100">
            <div className="h-2 rounded-full bg-brand-500" style={{ width: `${(item.count / total) * 100}%` }} />
          </div>
        </li>
      ))}
    </ul>
  );
}

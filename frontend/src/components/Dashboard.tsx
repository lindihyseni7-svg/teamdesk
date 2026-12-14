import Link from "next/link";
import { humanize } from "@/lib/format";
import type { CountByKey } from "@/lib/types";
import { formatShortDate } from "@/lib/format";
import type { DailyCount } from "@/lib/types";

const tones = {
  default: "text-slate-900",
  brand: "text-brand-700",
  green: "text-emerald-700",
  red: "text-red-600",
};

/** A small card with a big number, e.g. "Open tickets: 12". Clickable when `href` is given. */
export function StatCard({ label, value, hint, href, tone = "default" }: {
  label: string;
  value: string | number;
  hint?: string;
  href?: string;
  tone?: keyof typeof tones;
}) {
  const content = (
    <>
      <p className="text-sm text-slate-500">{label}</p>
      <p className={`mt-1 text-3xl font-semibold tracking-tight ${tones[tone]}`}>{value}</p>
      {hint && <p className="mt-1 text-xs text-slate-400">{hint}</p>}
    </>
  );

  const style = "block rounded-xl border border-slate-200 bg-white p-5 shadow-xs";
  return href ? (
    <Link href={href} className={`${style} transition-colors hover:border-brand-300`}>
      {content}
    </Link>
  ) : (
    <div className={style}>{content}</div>
  );
}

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

/**
 * Bar chart of tickets created vs resolved per day.
 * Made with plain divs (no chart library): each bar height is a percent of the biggest day.
 */
export function DailyChart({ days }: { days: DailyCount[] }) {
  const max = Math.max(1, ...days.map((d) => Math.max(d.created, d.resolved)));
  const labelEvery = Math.ceil(days.length / 8); // show at most ~8 date labels

  return (
    <div>
      <div className="mb-3 flex gap-4 text-xs text-slate-500">
        <Legend className="bg-brand-500" label="Created" />
        <Legend className="bg-emerald-400" label="Resolved" />
      </div>

      <div className="flex h-48 items-end gap-1 border-b border-slate-200">
        {days.map((day) => (
          <div
            key={day.date}
            className="flex h-full flex-1 items-end justify-center gap-px"
            title={`${formatShortDate(day.date)}: ${day.created} created, ${day.resolved} resolved`}
          >
            <div className="w-full max-w-3 rounded-t-sm bg-brand-500" style={{ height: `${(day.created / max) * 100}%` }} />
            <div className="w-full max-w-3 rounded-t-sm bg-emerald-400" style={{ height: `${(day.resolved / max) * 100}%` }} />
          </div>
        ))}
      </div>

      <div className="mt-1 flex gap-1">
        {days.map((day, index) => (
          <span key={day.date} className="flex-1 text-center text-[10px] text-slate-400">
            {index % labelEvery === 0 ? formatShortDate(day.date) : ""}
          </span>
        ))}
      </div>
    </div>
  );
}

function Legend({ className, label }: { className: string; label: string }) {
  return (
    <span className="inline-flex items-center gap-1.5">
      <span className={`size-2.5 rounded-sm ${className}`} />
      {label}
    </span>
  );
}

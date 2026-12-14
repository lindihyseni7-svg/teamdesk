import { formatShortDate } from "@/lib/format";
import type { DailyCount } from "@/lib/types";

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

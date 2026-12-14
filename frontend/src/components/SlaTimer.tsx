"use client";

import { useEffect, useState } from "react";
import { formatMinutes } from "@/lib/format";
import type { TicketDetails } from "@/lib/types";

/** Shows how much time is left until the SLA deadline (or how late the ticket is). */
export function SlaTimer({ ticket }: { ticket: TicketDetails }) {
  const [now, setNow] = useState(() => Date.now());

  // Update once a minute so the countdown moves.
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 60_000);
    return () => clearInterval(timer);
  }, []);

  if (ticket.status === "Resolved" || ticket.status === "Closed") {
    return <SlaRow label="Resolution" text="Done" tone="ok" />;
  }

  const firstResponse = ticket.firstRespondedAt
    ? { text: "Done", tone: "ok" as const }
    : describe(ticket.firstResponseDueAt, now);

  return (
    <div className="space-y-2">
      <SlaRow label="First response" {...firstResponse} />
      <SlaRow label="Resolution" {...describe(ticket.resolutionDueAt, now)} />
    </div>
  );
}

type Tone = "ok" | "warning" | "late";

function describe(dueAt: string, now: number): { text: string; tone: Tone } {
  const minutesLeft = (new Date(dueAt).getTime() - now) / 60000;
  if (minutesLeft < 0) return { text: `${formatMinutes(minutesLeft)} late`, tone: "late" };
  return { text: `${formatMinutes(minutesLeft)} left`, tone: minutesLeft < 60 ? "warning" : "ok" };
}

const toneColors: Record<Tone, string> = {
  ok: "text-emerald-700",
  warning: "text-amber-700",
  late: "text-red-600 font-semibold",
};

function SlaRow({ label, text, tone }: { label: string; text: string; tone: Tone }) {
  return (
    <div className="flex items-center justify-between text-sm">
      <span className="text-slate-500">{label}</span>
      <span className={toneColors[tone]}>{text}</span>
    </div>
  );
}

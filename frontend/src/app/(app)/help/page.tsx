"use client";

import Link from "next/link";
import { PriorityBadge, StatusBadge } from "@/components/tickets/TicketBadges";
import { Button } from "@/components/ui/Button";
import { Card, PageHeader } from "@/components/ui/Layout";
import { useAuth } from "@/lib/auth";
import { roleGuides } from "@/lib/guide";
import { useTips } from "@/lib/useTips";
import { ROLES, type TicketPriority } from "@/lib/types";

// The default deadlines (an admin can change them on the SLA page).
const slaDefaults: { priority: TicketPriority; firstReply: string; solution: string; example: string }[] = [
  { priority: "Urgent", firstReply: "1 hour", solution: "8 hours", example: "Nobody can log in" },
  { priority: "High", firstReply: "4 hours", solution: "1 day", example: "An important feature is broken" },
  { priority: "Medium", firstReply: "8 hours", solution: "3 days", example: "Something works, but wrong" },
  { priority: "Low", firstReply: "1 day", solution: "7 days", example: "A question or a small wish" },
];

const words = [
  ["Ticket", "One problem or question from a customer, with its own number like TD-1042."],
  ["Claim", "An agent takes an unassigned ticket of their team and becomes responsible for it."],
  ["Internal note", "A comment only staff can see (shown in yellow). Customers never see it."],
  ["SLA", "Service Level Agreement: the deadline for the first reply and for the solution."],
  ["Overdue", "The ticket is past its SLA deadline."],
  ["Escalated", "The ticket was late, so TeamDesk told the agent and the team manager."],
  ["Category", "The type of problem. It decides which team gets the ticket."],
];

export default function HelpPage() {
  const { user } = useAuth();
  const { tipsHidden, setTipsHidden } = useTips();

  return (
    <>
      <PageHeader
        title="How TeamDesk works"
        description="A short guide for everyone who uses TeamDesk for the first time."
        actions={
          <Button variant="secondary" onClick={() => setTipsHidden(!tipsHidden)}>
            {tipsHidden ? "Show tips on every page" : "Hide tips on every page"}
          </Button>
        }
      />

      <div className="space-y-6">
        <Card title="What is TeamDesk?">
          <p className="text-sm text-slate-700">
            TeamDesk is a help desk. When customers have a problem, they open a <b>ticket</b>. The ticket goes to the
            right support <b>team</b>, an <b>agent</b> solves it, and the customer confirms the fix. Managers make sure
            nothing is forgotten and that every ticket is solved on time.
          </p>
        </Card>

        <Card title="Who does what" padded={false}>
          <div className="divide-y divide-slate-100">
            {ROLES.map((role) => (
              <div key={role} className={`p-5 ${role === user?.role ? "bg-brand-50/60" : ""}`}>
                <p className="text-sm font-semibold text-slate-900">
                  {role} {role === user?.role && <span className="ml-1 text-xs font-medium text-brand-600">(this is you)</span>}
                </p>
                <p className="mt-1 text-sm text-slate-600">{roleGuides[role].summary}</p>
                <ul className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-sm text-slate-500">
                  {roleGuides[role].steps.map((step) => (
                    <li key={step.title}>• {step.title}</li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </Card>

        <Card title="The life of a ticket">
          <div className="flex flex-wrap items-center gap-2 text-sm text-slate-500">
            <StatusBadge status="Open" /> → <StatusBadge status="InProgress" /> → <StatusBadge status="Resolved" /> →{" "}
            <StatusBadge status="Closed" />
          </div>
          <ol className="mt-4 list-decimal space-y-1.5 pl-5 text-sm text-slate-700">
            <li><b>Open</b>: the customer created the ticket. It waits for an agent.</li>
            <li><b>In progress</b>: an agent claimed it (or a manager assigned it) and is working on it.</li>
            <li><b>Resolved</b>: the agent thinks it is fixed. The customer confirms or reopens it.</li>
            <li><b>Closed</b>: finished. Resolved tickets close by themselves after 3 days without an answer.</li>
          </ol>
        </Card>

        <Card title="Priorities and deadlines (SLA)" padded={false}>
          <table className="w-full text-left text-sm">
            <thead className="border-b border-slate-100 text-xs uppercase text-slate-500">
              <tr>
                <th className="px-5 py-3 font-medium">Priority</th>
                <th className="px-5 py-3 font-medium">First reply within</th>
                <th className="px-5 py-3 font-medium">Solved within</th>
                <th className="hidden px-5 py-3 font-medium sm:table-cell">Example</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {slaDefaults.map((row) => (
                <tr key={row.priority}>
                  <td className="px-5 py-3"><PriorityBadge priority={row.priority} /></td>
                  <td className="px-5 py-3">{row.firstReply}</td>
                  <td className="px-5 py-3">{row.solution}</td>
                  <td className="hidden px-5 py-3 text-slate-500 sm:table-cell">{row.example}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </Card>

        <Card title="Words you will see">
          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
            {words.map(([word, meaning]) => (
              <div key={word}>
                <dt className="text-sm font-semibold text-slate-900">{word}</dt>
                <dd className="text-sm text-slate-600">{meaning}</dd>
              </div>
            ))}
          </dl>
        </Card>

        <Card title="Try it with the demo accounts">
          <p className="text-sm text-slate-700">
            Sign out and log in with another role to see TeamDesk from their side (password <code>Demo123!</code>). A
            good tour: as <b>Customer</b> create a ticket, as <b>Agent</b> claim and resolve it, as <b>Customer</b>{" "}
            confirm it, and as <b>Manager</b> look at the dashboard.
          </p>
          <p className="mt-3 text-sm">
            <Link href="/dashboard" className="font-medium text-brand-700 hover:text-brand-800">Back to the dashboard →</Link>
          </p>
        </Card>
      </div>
    </>
  );
}

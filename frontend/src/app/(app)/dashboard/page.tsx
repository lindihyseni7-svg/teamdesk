"use client";

import { useState } from "react";
import { WelcomeGuide } from "@/components/guide/WelcomeGuide";
import { BreakdownList } from "@/components/dashboard/BreakdownList";
import { DailyChart } from "@/components/dashboard/DailyChart";
import { StatCard } from "@/components/dashboard/StatCard";
import { ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Card, PageHeader } from "@/components/ui/Layout";
import { useApi } from "@/lib/useApi";
import { useAuth } from "@/lib/auth";
import { Permissions } from "@/lib/permissions";
import type { AgentPerformance, MyDashboard, Overview } from "@/lib/types";

export default function DashboardPage() {
  const { user, can } = useAuth();

  return (
    <>
      <PageHeader title={`Hello, ${user?.fullName.split(" ")[0]}`} description="Here is what is happening with your tickets." />
      <WelcomeGuide />
      <MyNumbers />
      {can(Permissions.DashboardOverview) && <TeamOverview />}
    </>
  );
}

/** Numbers for the signed-in user (everyone sees this part). */
function MyNumbers() {
  const { user } = useAuth();
  const { data, error, isLoading } = useApi<MyDashboard>("/dashboard/me");

  if (isLoading) return <Spinner />;
  if (error || !data) return <ErrorMessage message={error} />;

  const isStaff = user?.role !== "Customer";

  return (
    <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
      <StatCard label="Open" value={data.open} href="/tickets?status=Open" />
      <StatCard label="In progress" value={data.inProgress} href="/tickets?status=InProgress" tone="brand" />
      <StatCard label="Resolved" value={data.resolved} href="/tickets?status=Resolved" tone="green" />
      {isStaff ? (
        <StatCard label="Overdue" value={data.overdue} href="/tickets?overdue=true" tone="red" />
      ) : (
        <StatCard label="Closed" value={data.closed} href="/tickets?status=Closed" />
      )}
      {isStaff && (
        <>
          <StatCard label="Assigned to me" value={data.assignedToMe} href={`/tickets?assigneeId=${user?.id}`} />
          <StatCard label="Unassigned in my team" value={data.unassignedInMyTeam} href="/tickets?unassigned=true" />
        </>
      )}
    </div>
  );
}

const PERIODS = [7, 30, 90];

/** Charts and agent table for managers and admins. */
function TeamOverview() {
  const [days, setDays] = useState(30);
  const overview = useApi<Overview>(`/dashboard/overview?days=${days}`);
  const agents = useApi<AgentPerformance[]>(`/dashboard/agents?days=${days}`);

  const data = overview.data;
  const percent = (value: number | null) => (value === null ? "—" : `${value.toFixed(1)}%`);
  const hours = (value: number | null) => (value === null ? "—" : `${value.toFixed(1)} h`);

  return (
    <section className="mt-10 space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-semibold text-slate-900">Team overview</h2>
        <div className="inline-flex rounded-lg border border-slate-200 bg-white p-1">
          {PERIODS.map((period) => (
            <button
              key={period}
              onClick={() => setDays(period)}
              className={`rounded-md px-3 py-1 text-sm ${days === period ? "bg-brand-600 text-white" : "text-slate-600 hover:bg-slate-100"}`}
            >
              {period} days
            </button>
          ))}
        </div>
      </div>

      <ErrorMessage message={overview.error} />
      {!data ? (
        <Spinner />
      ) : (
        <>
          <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
            <StatCard label="Created" value={data.createdInPeriod} hint={`last ${days} days`} />
            <StatCard label="Resolved" value={data.resolvedInPeriod} hint={`last ${days} days`} tone="green" />
            <StatCard label="SLA met" value={percent(data.slaCompliancePercent)} hint="resolved on time" tone="brand" />
            <StatCard label="Avg. resolution" value={hours(data.averageResolutionHours)} hint={`first reply ${data.averageFirstResponseMinutes?.toFixed(0) ?? "—"} min`} />
          </div>

          <div className="grid gap-6 lg:grid-cols-3">
            <Card title="Created vs resolved per day" className="lg:col-span-2">
              <DailyChart days={data.perDay} />
            </Card>
            <div className="space-y-6">
              <Card title="Tickets by status">
                <BreakdownList items={data.byStatus} />
              </Card>
              <Card title="Open by priority">
                <BreakdownList items={data.openByPriority} />
              </Card>
            </div>
          </div>
        </>
      )}

      <Card title="Agent performance" padded={false}>
        <ErrorMessage message={agents.error} />
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-slate-100 text-xs uppercase text-slate-500">
              <tr>
                <th className="px-5 py-3 font-medium">Agent</th>
                <th className="px-5 py-3 font-medium">Team</th>
                <th className="px-5 py-3 text-right font-medium">Open</th>
                <th className="px-5 py-3 text-right font-medium">Resolved</th>
                <th className="px-5 py-3 text-right font-medium">Avg. resolution</th>
                <th className="px-5 py-3 text-right font-medium">SLA met</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {agents.data?.map((agent) => (
                <tr key={agent.agentId}>
                  <td className="px-5 py-3 font-medium text-slate-900">{agent.agentName}</td>
                  <td className="px-5 py-3 text-slate-500">{agent.teamName ?? "—"}</td>
                  <td className="px-5 py-3 text-right">{agent.openAssigned}</td>
                  <td className="px-5 py-3 text-right">{agent.resolvedInPeriod}</td>
                  <td className="px-5 py-3 text-right">{hours(agent.averageResolutionHours)}</td>
                  <td className="px-5 py-3 text-right">{percent(agent.slaCompliancePercent)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </section>
  );
}

"use client";

import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage, Spinner, SuccessMessage } from "@/components/ui/Feedback";
import { Input } from "@/components/ui/Form";
import { Card, PageHeader } from "@/components/ui/Layout";
import { PriorityBadge } from "@/components/tickets/TicketBadges";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatMinutes } from "@/lib/format";
import { Permissions } from "@/lib/permissions";
import type { SlaPolicy } from "@/lib/types";

/** How fast the team must answer and solve a ticket, per priority. */
export default function SlaPage() {
  const { can } = useAuth();
  const { data, error } = useApi<SlaPolicy[]>("/sla-policies");

  return (
    <>
      <PageHeader title="SLA policies" description="Deadlines are counted from the moment a ticket is created. New values apply to new tickets." />
      <PageTip page="sla" />
      <ErrorMessage message={error} />
      {!data ? (
        <Spinner />
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {data.map((policy) => (
            <SlaCard key={policy.priority} policy={policy} canEdit={can(Permissions.SlaManage)} />
          ))}
        </div>
      )}
    </>
  );
}

function SlaCard({ policy, canEdit }: { policy: SlaPolicy; canEdit: boolean }) {
  const [firstResponse, setFirstResponse] = useState(policy.firstResponseMinutes);
  const [resolution, setResolution] = useState(policy.resolutionMinutes);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    setMessage(null);
    setError(null);
    try {
      await api.put(`/sla-policies/${policy.priority}`, { firstResponseMinutes: firstResponse, resolutionMinutes: resolution });
      setMessage("Saved.");
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <Card>
      <form onSubmit={save} className="space-y-4">
        <PriorityBadge priority={policy.priority} />
        <SuccessMessage message={message} />
        <ErrorMessage message={error} />
        <MinutesField label="First response" value={firstResponse} onChange={setFirstResponse} disabled={!canEdit} />
        <MinutesField label="Resolution" value={resolution} onChange={setResolution} disabled={!canEdit} />
        {canEdit && <Button type="submit">Save</Button>}
      </form>
    </Card>
  );
}

function MinutesField({ label, value, onChange, disabled }: {
  label: string;
  value: number;
  onChange: (value: number) => void;
  disabled: boolean;
}) {
  return (
    <div className="flex items-center justify-between gap-4">
      <span className="text-sm text-slate-600">{label}</span>
      <div className="flex items-center gap-2">
        <Input type="number" min={1} className="w-28" value={value} onChange={(e) => onChange(Number(e.target.value))} disabled={disabled} />
        <span className="w-16 text-xs text-slate-500">min ({formatMinutes(value)})</span>
      </div>
    </div>
  );
}

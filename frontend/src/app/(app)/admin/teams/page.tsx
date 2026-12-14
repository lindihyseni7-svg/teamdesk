"use client";

import Link from "next/link";
import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Field, Input, Textarea } from "@/components/ui/Form";
import { PageHeader } from "@/components/ui/Layout";
import { Modal } from "@/components/ui/Modal";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { Permissions } from "@/lib/permissions";
import type { Team } from "@/lib/types";

export default function TeamsPage() {
  const { can } = useAuth();
  const { data, error, reload } = useApi<Team[]>("/teams");
  const [isCreateOpen, setIsCreateOpen] = useState(false);

  return (
    <>
      <PageHeader
        title="Teams"
        description="Tickets are routed to a team by their category."
        actions={can(Permissions.TeamsManage) && <Button onClick={() => setIsCreateOpen(true)}>New team</Button>}
      />
      <PageTip page="teams" />

      <ErrorMessage message={error} />
      {!data ? (
        <Spinner />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {data.map((team) => (
            <Link key={team.id} href={`/admin/teams/${team.id}`} className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs hover:border-brand-300">
              <h2 className="font-semibold text-slate-900">{team.name}</h2>
              <p className="mt-1 line-clamp-2 text-sm text-slate-500">{team.description ?? "No description."}</p>
              <p className="mt-4 text-xs text-slate-500">
                {team.memberCount} member{team.memberCount === 1 ? "" : "s"} · Manager: {team.managerName ?? "none"}
              </p>
            </Link>
          ))}
        </div>
      )}

      <CreateTeamModal
        open={isCreateOpen}
        onClose={() => setIsCreateOpen(false)}
        onCreated={() => {
          setIsCreateOpen(false);
          reload();
        }}
      />
    </>
  );
}

function CreateTeamModal({ open, onClose, onCreated }: { open: boolean; onClose: () => void; onCreated: () => void }) {
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [error, setError] = useState<string | null>(null);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    try {
      await api.post("/teams", { name, description: description || null, managerId: null });
      setName("");
      setDescription("");
      onCreated();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <Modal title="New team" open={open} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4">
        <ErrorMessage message={error} />
        <Field label="Name">
          <Input value={name} onChange={(e) => setName(e.target.value)} required />
        </Field>
        <Field label="Description">
          <Textarea value={description} onChange={(e) => setDescription(e.target.value)} />
        </Field>
        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={onClose}>Cancel</Button>
          <Button type="submit">Create team</Button>
        </div>
      </form>
    </Modal>
  );
}

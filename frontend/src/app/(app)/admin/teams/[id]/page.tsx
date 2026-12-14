"use client";

import Link from "next/link";
import { Suspense, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { Button } from "@/components/ui/Button";
import { ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Field, Input, Select, Textarea } from "@/components/ui/Form";
import { Card, PageHeader } from "@/components/ui/Layout";
import { useApi } from "@/hooks/useApi";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { Permissions } from "@/lib/permissions";
import type { PagedResult, TeamDetails, User } from "@/lib/types";

export default function TeamPage() {
  return (
    <Suspense fallback={<Spinner />}>
      <TeamView />
    </Suspense>
  );
}

function TeamView() {
  const { id } = useParams<{ id: string }>();
  const { can } = useAuth();
  const team = useApi<TeamDetails>(`/teams/${id}`);
  const [error, setError] = useState<string | null>(null);

  if (!team.data) return team.error ? <ErrorMessage message={team.error} /> : <Spinner />;

  const t = team.data;
  const canEditMembers = can(Permissions.TeamMembersManage);

  const removeMember = async (userId: string) => {
    setError(null);
    try {
      await api.delete(`/teams/${t.id}/members/${userId}`);
      team.reload();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <>
      <Link href="/admin/teams" className="text-sm text-slate-500 hover:text-slate-900">← All teams</Link>
      <div className="mt-3">
        <PageHeader title={t.name} description={t.description ?? undefined} />
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <Card title={`Members (${t.members.length})`} className="lg:col-span-2" padded={false}>
          <ErrorMessage message={error} />
          <ul className="divide-y divide-slate-100">
            {t.members.map((member) => (
              <li key={member.id} className="flex items-center justify-between gap-3 px-5 py-3">
                <div>
                  <p className="text-sm font-medium text-slate-900">
                    {member.fullName} {member.id === t.managerId && <span className="text-xs text-brand-600">(manager)</span>}
                  </p>
                  <p className="text-xs text-slate-500">{member.email} · {member.role}</p>
                </div>
                {canEditMembers && (
                  <Button variant="ghost" onClick={() => removeMember(member.id)}>Remove</Button>
                )}
              </li>
            ))}
          </ul>
          {canEditMembers && <AddMemberForm team={t} onAdded={team.reload} />}
        </Card>

        {can(Permissions.TeamsManage) && <EditTeamForm team={t} onSaved={team.reload} />}
      </div>
    </>
  );
}

function AddMemberForm({ team, onAdded }: { team: TeamDetails; onAdded: () => void }) {
  const staff = useApi<PagedResult<User>>("/users?isActive=true&pageSize=100");
  const [userId, setUserId] = useState("");
  const [error, setError] = useState<string | null>(null);

  // Only staff who are not in this team yet.
  const candidates = staff.data?.items.filter((u) => u.role !== "Customer" && u.teamId !== team.id) ?? [];

  const add = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    try {
      await api.post(`/teams/${team.id}/members`, { userId });
      setUserId("");
      onAdded();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <form onSubmit={add} className="space-y-3 border-t border-slate-100 p-5">
      <ErrorMessage message={error} />
      <div className="flex gap-2">
        <Select value={userId} onChange={(e) => setUserId(e.target.value)} required>
          <option value="">Add a member…</option>
          {candidates.map((u) => (
            <option key={u.id} value={u.id}>
              {u.fullName} ({u.role}{u.teamName ? `, now in ${u.teamName}` : ""})
            </option>
          ))}
        </Select>
        <Button type="submit">Add</Button>
      </div>
    </form>
  );
}

function EditTeamForm({ team, onSaved }: { team: TeamDetails; onSaved: () => void }) {
  const router = useRouter();
  const managers = useApi<PagedResult<User>>("/users?role=Manager&isActive=true&pageSize=100");
  const [name, setName] = useState(team.name);
  const [description, setDescription] = useState(team.description ?? "");
  const [managerId, setManagerId] = useState(team.managerId ?? "");
  const [error, setError] = useState<string | null>(null);

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    try {
      await api.put(`/teams/${team.id}`, { name, description: description || null, managerId: managerId || null });
      onSaved();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const remove = async () => {
    setError(null);
    try {
      await api.delete(`/teams/${team.id}`);
      router.push("/admin/teams");
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <Card title="Team settings">
      <form onSubmit={save} className="space-y-4">
        <ErrorMessage message={error} />
        <Field label="Name">
          <Input value={name} onChange={(e) => setName(e.target.value)} required />
        </Field>
        <Field label="Description">
          <Textarea value={description} onChange={(e) => setDescription(e.target.value)} />
        </Field>
        <Field label="Manager">
          <Select value={managerId} onChange={(e) => setManagerId(e.target.value)}>
            <option value="">No manager</option>
            {managers.data?.items.map((m) => (
              <option key={m.id} value={m.id}>{m.fullName}</option>
            ))}
          </Select>
        </Field>
        <div className="flex justify-between">
          <Button type="button" variant="ghost" className="text-red-600" onClick={remove}>Delete team</Button>
          <Button type="submit">Save</Button>
        </div>
      </form>
    </Card>
  );
}

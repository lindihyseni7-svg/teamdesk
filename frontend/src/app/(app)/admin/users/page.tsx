"use client";

import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { EmptyState, ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Field, Input, Select } from "@/components/ui/Form";
import { Badge, Card, PageHeader } from "@/components/ui/Layout";
import { Modal } from "@/components/ui/Modal";
import { Pagination } from "@/components/ui/Pagination";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { api, toQueryString } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { timeAgo } from "@/lib/format";
import { Permissions } from "@/lib/permissions";
import { ROLES, type PagedResult, type Role, type Team, type User } from "@/lib/types";

export default function UsersPage() {
  const { can, user: me } = useAuth();
  const canManage = can(Permissions.UsersManage);

  const [role, setRole] = useState("");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const users = useApi<PagedResult<User>>(`/users${toQueryString({ role, search, page })}`);
  const teams = useApi<Team[]>("/teams");

  /** Runs a change and reloads the list (or shows the error). */
  const change = async (action: () => Promise<unknown>) => {
    setError(null);
    try {
      await action();
      users.reload();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <>
      <PageHeader
        title="Users"
        description="Everyone who can sign in to TeamDesk."
        actions={canManage && <Button onClick={() => setIsCreateOpen(true)}>Add user</Button>}
      />
      <PageTip page="users" />

      <Card padded={false}>
        <div className="flex flex-wrap gap-3 border-b border-slate-100 p-4">
          <Input
            className="max-w-xs"
            placeholder="Search name or email…"
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          />
          <Select className="w-auto" value={role} onChange={(e) => { setRole(e.target.value); setPage(1); }}>
            <option value="">All roles</option>
            {ROLES.map((r) => <option key={r}>{r}</option>)}
          </Select>
        </div>

        <ErrorMessage message={error ?? users.error} />
        {!users.data ? (
          <Spinner />
        ) : users.data.items.length === 0 ? (
          <div className="p-4"><EmptyState title="No users found" /></div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-100 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-5 py-3 font-medium">Name</th>
                  <th className="px-5 py-3 font-medium">Role</th>
                  <th className="px-5 py-3 font-medium">Team</th>
                  <th className="px-5 py-3 font-medium">Last login</th>
                  <th className="px-5 py-3 font-medium">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {users.data.items.map((u) => {
                  const editable = canManage && u.id !== me?.id; // nobody changes their own role or status
                  return (
                    <tr key={u.id}>
                      <td className="px-5 py-3">
                        <p className="font-medium text-slate-900">{u.fullName}</p>
                        <p className="text-xs text-slate-500">{u.email}</p>
                      </td>
                      <td className="px-5 py-3">
                        {editable ? (
                          <Select
                            className="w-auto py-1"
                            value={u.role}
                            onChange={(e) => change(() => api.patch(`/users/${u.id}/role`, { role: e.target.value }))}
                          >
                            {ROLES.map((r) => <option key={r}>{r}</option>)}
                          </Select>
                        ) : (
                          u.role
                        )}
                      </td>
                      <td className="px-5 py-3 text-slate-600">{u.teamName ?? "—"}</td>
                      <td className="px-5 py-3 text-slate-500">{u.lastLoginAt ? timeAgo(u.lastLoginAt) : "Never"}</td>
                      <td className="px-5 py-3">
                        {editable ? (
                          <button
                            onClick={() => change(() => api.patch(`/users/${u.id}/status`, { isActive: !u.isActive }))}
                            title={u.isActive ? "Click to deactivate" : "Click to activate"}
                          >
                            <Badge color={u.isActive ? "green" : "gray"}>{u.isActive ? "Active" : "Inactive"}</Badge>
                          </button>
                        ) : (
                          <Badge color={u.isActive ? "green" : "gray"}>{u.isActive ? "Active" : "Inactive"}</Badge>
                        )}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
        {users.data && (
          <div className="border-t border-slate-100">
            <Pagination page={users.data.page} totalPages={users.data.totalPages} totalCount={users.data.totalCount} onChange={setPage} />
          </div>
        )}
      </Card>

      <CreateUserModal
        open={isCreateOpen}
        teams={teams.data ?? []}
        onClose={() => setIsCreateOpen(false)}
        onCreated={() => {
          setIsCreateOpen(false);
          users.reload();
        }}
      />
    </>
  );
}

function CreateUserModal({ open, teams, onClose, onCreated }: {
  open: boolean;
  teams: Team[];
  onClose: () => void;
  onCreated: () => void;
}) {
  const empty = { fullName: "", email: "", password: "", role: "Agent" as Role, teamId: "" };
  const [form, setForm] = useState(empty);
  const [error, setError] = useState<string | null>(null);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    try {
      await api.post("/users", { ...form, teamId: form.teamId ? Number(form.teamId) : null });
      setForm(empty);
      onCreated();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <Modal title="Add user" open={open} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4">
        <ErrorMessage message={error} />
        <Field label="Full name">
          <Input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
        </Field>
        <Field label="Email">
          <Input type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} required />
        </Field>
        <Field label="Temporary password">
          <Input type="password" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} required />
        </Field>
        <div className="grid grid-cols-2 gap-4">
          <Field label="Role">
            <Select value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value as Role })}>
              {ROLES.map((r) => <option key={r}>{r}</option>)}
            </Select>
          </Field>
          <Field label="Team">
            <Select value={form.teamId} onChange={(e) => setForm({ ...form, teamId: e.target.value })}>
              <option value="">No team</option>
              {teams.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
            </Select>
          </Field>
        </div>
        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={onClose}>Cancel</Button>
          <Button type="submit">Create user</Button>
        </div>
      </form>
    </Modal>
  );
}

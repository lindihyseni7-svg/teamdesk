"use client";

import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage, Spinner } from "@/components/ui/Feedback";
import { Input, Select } from "@/components/ui/Form";
import { Badge, Card, PageHeader } from "@/components/ui/Layout";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { api } from "@/lib/api";
import type { Category, Team } from "@/lib/types";

/** Categories decide which team gets a new ticket. They are never deleted, only deactivated. */
export default function CategoriesPage() {
  const categories = useApi<Category[]>("/categories?includeInactive=true");
  const teams = useApi<Team[]>("/teams");
  const [name, setName] = useState("");
  const [teamId, setTeamId] = useState("");
  const [error, setError] = useState<string | null>(null);

  const save = async (action: () => Promise<unknown>) => {
    setError(null);
    try {
      await action();
      categories.reload();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const update = (category: Category, changes: Partial<Category>) => {
    const next = { ...category, ...changes };
    return save(() =>
      api.put(`/categories/${category.id}`, { name: next.name, defaultTeamId: next.defaultTeamId, isActive: next.isActive }),
    );
  };

  const create = async (event: React.FormEvent) => {
    event.preventDefault();
    await save(() => api.post("/categories", { name, defaultTeamId: teamId ? Number(teamId) : null }));
    setName("");
    setTeamId("");
  };

  return (
    <>
      <PageHeader title="Categories" description="New tickets go to the default team of their category." />
      <PageTip page="categories" />
      <ErrorMessage message={error ?? categories.error} />

      <Card padded={false} className="mt-4">
        {!categories.data ? (
          <Spinner />
        ) : (
          <table className="w-full text-left text-sm">
            <thead className="border-b border-slate-100 text-xs uppercase text-slate-500">
              <tr>
                <th className="px-5 py-3 font-medium">Name</th>
                <th className="px-5 py-3 font-medium">Default team</th>
                <th className="px-5 py-3 font-medium">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {categories.data.map((category) => (
                <tr key={category.id}>
                  <td className="px-5 py-3 font-medium text-slate-900">{category.name}</td>
                  <td className="px-5 py-3">
                    <Select
                      className="w-auto py-1"
                      value={category.defaultTeamId ?? ""}
                      onChange={(e) => update(category, { defaultTeamId: e.target.value ? Number(e.target.value) : null })}
                    >
                      <option value="">No team</option>
                      {teams.data?.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
                    </Select>
                  </td>
                  <td className="px-5 py-3">
                    <button onClick={() => update(category, { isActive: !category.isActive })} title="Click to change">
                      <Badge color={category.isActive ? "green" : "gray"}>{category.isActive ? "Active" : "Inactive"}</Badge>
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}

        <form onSubmit={create} className="flex flex-wrap gap-3 border-t border-slate-100 p-4">
          <Input className="max-w-xs" placeholder="New category name" value={name} onChange={(e) => setName(e.target.value)} required />
          <Select className="w-auto" value={teamId} onChange={(e) => setTeamId(e.target.value)}>
            <option value="">No team</option>
            {teams.data?.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
          </Select>
          <Button type="submit">Add category</Button>
        </form>
      </Card>
    </>
  );
}

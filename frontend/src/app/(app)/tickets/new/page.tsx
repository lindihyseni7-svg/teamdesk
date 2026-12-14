"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/Button";
import { ErrorMessage } from "@/components/ui/Feedback";
import { Field, Input, Select, Textarea } from "@/components/ui/Form";
import { Card, PageHeader } from "@/components/ui/Layout";
import { PageTip } from "@/components/guide/PageTip";
import { useApi } from "@/lib/useApi";
import { api } from "@/lib/api";
import { PRIORITIES, type Category, type TicketDetails, type TicketPriority } from "@/lib/types";

export default function NewTicketPage() {
  const router = useRouter();
  const categories = useApi<Category[]>("/categories");

  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [priority, setPriority] = useState<TicketPriority>("Medium");
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    setIsSaving(true);

    try {
      const ticket = await api.post<TicketDetails>("/tickets", {
        title,
        description,
        categoryId: Number(categoryId),
        priority,
      });

      if (file) {
        const form = new FormData();
        form.append("file", file);
        await api.upload(`/tickets/${ticket.id}/attachments`, form);
      }

      router.push(`/tickets/${ticket.id}`);
    } catch (err) {
      setError((err as Error).message);
      setIsSaving(false);
    }
  };

  return (
    <>
      <PageHeader title="New ticket" description="Tell us what went wrong. We will answer as soon as we can." />
      <PageTip page="newTicket" />

      <Card className="max-w-2xl">
        <form onSubmit={submit} className="space-y-5">
          <ErrorMessage message={error} />

          <Field label="Title">
            <Input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Short summary of the problem" maxLength={200} required />
          </Field>

          <div className="grid gap-5 sm:grid-cols-2">
            <Field label="Category">
              <Select value={categoryId} onChange={(e) => setCategoryId(e.target.value)} required>
                <option value="" disabled>Choose a category…</option>
                {categories.data?.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </Select>
            </Field>
            <Field label="Priority">
              <Select value={priority} onChange={(e) => setPriority(e.target.value as TicketPriority)}>
                {PRIORITIES.map((p) => (
                  <option key={p}>{p}</option>
                ))}
              </Select>
            </Field>
          </div>

          <Field label="Description">
            <Textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="What happened? What did you expect? Steps to reproduce…"
              className="min-h-40"
              required
            />
          </Field>

          <Field label="Attachment (optional)" hint="Images, PDF, text or office files. Max 5 MB.">
            <input
              type="file"
              onChange={(e) => setFile(e.target.files?.[0] ?? null)}
              className="block text-sm text-slate-500 file:mr-3 file:rounded-md file:border-0 file:bg-slate-100 file:px-3 file:py-1.5 file:text-sm"
            />
          </Field>

          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => router.back()}>
              Cancel
            </Button>
            <Button type="submit" isLoading={isSaving}>
              Create ticket
            </Button>
          </div>
        </form>
      </Card>
    </>
  );
}

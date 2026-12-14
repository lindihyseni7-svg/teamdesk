"use client";

import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage, SuccessMessage } from "@/components/ui/Feedback";
import { Field, Input } from "@/components/ui/Form";
import { Card, PageHeader } from "@/components/ui/Layout";
import { PageTip } from "@/components/guide/PageTip";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { humanize } from "@/lib/format";
import type { CurrentUser } from "@/lib/types";

export default function ProfilePage() {
  const { user } = useAuth();

  return (
    <>
      <PageHeader title="My profile" description={`${user?.email} · ${user && humanize(user.role)}`} />
      <PageTip page="profile" />
      <div className="grid max-w-4xl gap-6 md:grid-cols-2">
        <NameForm />
        <PasswordForm />
      </div>
    </>
  );
}

function NameForm() {
  const { user, updateUser } = useAuth();
  const [fullName, setFullName] = useState(user?.fullName ?? "");
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setMessage(null);
    setError(null);
    try {
      updateUser(await api.put<CurrentUser>("/auth/me", { fullName }));
      setMessage("Name saved.");
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <Card title="Your name">
      <form onSubmit={submit} className="space-y-4">
        <SuccessMessage message={message} />
        <ErrorMessage message={error} />
        <Field label="Full name">
          <Input value={fullName} onChange={(e) => setFullName(e.target.value)} required />
        </Field>
        <Button type="submit">Save</Button>
      </form>
    </Card>
  );
}

function PasswordForm() {
  const { logout } = useAuth();
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [error, setError] = useState<string | null>(null);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    try {
      // The API signs out every session after a password change, so we sign out here too.
      await api.put("/auth/me/password", { currentPassword, newPassword });
      await logout();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <Card title="Change password">
      <form onSubmit={submit} className="space-y-4">
        <p className="text-sm text-slate-500">You will be signed out everywhere and can sign in with the new password.</p>
        <ErrorMessage message={error} />
        <Field label="Current password">
          <Input type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} autoComplete="current-password" required />
        </Field>
        <Field label="New password">
          <Input type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} autoComplete="new-password" required />
        </Field>
        <Button type="submit">Change password</Button>
      </form>
    </Card>
  );
}

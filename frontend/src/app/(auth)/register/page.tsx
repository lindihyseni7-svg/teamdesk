"use client";

import Link from "next/link";
import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage } from "@/components/ui/Feedback";
import { Field, Input } from "@/components/ui/Form";
import { useAuth } from "@/lib/auth";

export default function RegisterPage() {
  const { register } = useAuth();
  const [form, setForm] = useState({ fullName: "", email: "", password: "" });
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  const update = (field: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm({ ...form, [field]: e.target.value });

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    setIsLoading(true);
    try {
      await register(form.fullName, form.email, form.password);
    } catch (err) {
      setError((err as Error).message);
      setIsLoading(false);
    }
  };

  return (
    <>
      <h1 className="text-xl font-semibold text-slate-900">Create an account</h1>
      <p className="mt-1 text-sm text-slate-500">New accounts are customer accounts.</p>

      <form onSubmit={submit} className="mt-6 space-y-4">
        <ErrorMessage message={error} />
        <Field label="Full name">
          <Input value={form.fullName} onChange={update("fullName")} autoComplete="name" required />
        </Field>
        <Field label="Email">
          <Input type="email" value={form.email} onChange={update("email")} autoComplete="email" required />
        </Field>
        <Field label="Password" hint="At least 8 characters, with an uppercase letter, a lowercase letter and a digit.">
          <Input type="password" value={form.password} onChange={update("password")} autoComplete="new-password" required />
        </Field>
        <Button type="submit" isLoading={isLoading} className="w-full">
          Create account
        </Button>
      </form>

      <p className="mt-6 text-center text-sm text-slate-500">
        Already have an account?{" "}
        <Link href="/login" className="font-medium text-brand-600 hover:text-brand-700">
          Sign in
        </Link>
      </p>
    </>
  );
}

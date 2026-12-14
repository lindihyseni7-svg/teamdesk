"use client";

import Link from "next/link";
import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage } from "@/components/ui/Feedback";
import { Field, Input } from "@/components/ui/Form";
import { useAuth } from "@/lib/auth";

// The demo accounts created by DevDataSeeder (password: Demo123!).
const demoAccounts = [
  { label: "Customer", email: "customer@teamdesk.test", does: "Reports problems and follows them" },
  { label: "Agent", email: "agent@teamdesk.test", does: "Takes tickets and solves them" },
  { label: "Manager", email: "manager@teamdesk.test", does: "Shares work, watches deadlines" },
  { label: "Admin", email: "admin@teamdesk.test", does: "Sets up users, teams and rules" },
];
const DEMO_PASSWORD = "Demo123!";

export default function LoginPage() {
  const { login } = useAuth();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    setIsLoading(true);
    try {
      await login(email, password); // the auth layout redirects after this
    } catch (err) {
      setError((err as Error).message);
      setIsLoading(false);
    }
  };

  return (
    <>
      <h1 className="text-xl font-semibold text-slate-900">Sign in</h1>
      <p className="mt-1 text-sm text-slate-500">
        TeamDesk is a help desk: customers report problems as tickets, and a support team solves them on time.
      </p>

      <form onSubmit={submit} className="mt-6 space-y-4">
        <ErrorMessage message={error} />
        <Field label="Email">
          <Input type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="email" required />
        </Field>
        <Field label="Password">
          <Input type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" required />
        </Field>
        <Button type="submit" isLoading={isLoading} className="w-full">
          Sign in
        </Button>
      </form>

      <div className="mt-6 border-t border-slate-100 pt-5">
        <p className="text-xs font-medium uppercase tracking-wide text-slate-400">First time here? Try a demo account</p>
        <p className="mb-3 mt-1 text-xs text-slate-500">Click a role to fill in the form, then press Sign in. Each role sees a different TeamDesk.</p>
        <div className="grid grid-cols-2 gap-2">
          {demoAccounts.map((account) => (
            <button
              key={account.email}
              type="button"
              onClick={() => {
                setEmail(account.email);
                setPassword(DEMO_PASSWORD);
              }}
              className={`rounded-lg border px-3 py-2 text-left transition-colors hover:border-brand-300 hover:bg-brand-50 ${
                email === account.email ? "border-brand-500 bg-brand-50" : "border-slate-200 bg-white"
              }`}
            >
              <span className="block text-sm font-medium text-slate-900">{account.label}</span>
              <span className="block text-xs text-slate-500">{account.does}</span>
            </button>
          ))}
        </div>
      </div>

      <p className="mt-6 text-center text-sm text-slate-500">
        No account?{" "}
        <Link href="/register" className="font-medium text-brand-600 hover:text-brand-700">
          Create one
        </Link>
      </p>
    </>
  );
}

"use client";

import Link from "next/link";
import { useState } from "react";
import { Button } from "@/components/ui/Button";
import { ErrorMessage } from "@/components/ui/Feedback";
import { Field, Input } from "@/components/ui/Form";
import { useAuth } from "@/lib/auth";

// The demo accounts created by DevDataSeeder (password: Demo123!).
const demoAccounts = [
  { label: "Customer", email: "customer@teamdesk.test" },
  { label: "Agent", email: "agent@teamdesk.test" },
  { label: "Manager", email: "manager@teamdesk.test" },
  { label: "Admin", email: "admin@teamdesk.test" },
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
      <p className="mt-1 text-sm text-slate-500">Welcome back to TeamDesk.</p>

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
        <p className="mb-2 text-xs font-medium uppercase tracking-wide text-slate-400">Try a demo account</p>
        <div className="grid grid-cols-2 gap-2">
          {demoAccounts.map((account) => (
            <Button
              key={account.email}
              type="button"
              variant="secondary"
              onClick={() => {
                setEmail(account.email);
                setPassword(DEMO_PASSWORD);
              }}
            >
              {account.label}
            </Button>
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

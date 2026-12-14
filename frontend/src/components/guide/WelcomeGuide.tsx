"use client";

import Link from "next/link";
import { useAuth } from "@/lib/auth";
import { roleGuides } from "@/lib/guide";
import { useTips } from "@/lib/useTips";

/** The "what can I do here?" card at the top of the dashboard. Different for every role. */
export function WelcomeGuide() {
  const { user } = useAuth();
  const { tipsHidden, setTipsHidden } = useTips();

  if (!user || tipsHidden) return null;
  const guide = roleGuides[user.role];

  return (
    <section className="mb-8 rounded-xl border border-brand-200 bg-gradient-to-br from-brand-50 to-white p-5 shadow-xs">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-brand-600">You are signed in as {user.role}</p>
          <h2 className="mt-1 text-lg font-semibold text-slate-900">What you can do in TeamDesk</h2>
          <p className="mt-1 max-w-2xl text-sm text-slate-600">{guide.summary}</p>
        </div>
        <div className="flex gap-3 text-sm">
          <Link href="/help" className="font-medium text-brand-700 hover:text-brand-800">
            Full guide
          </Link>
          <button onClick={() => setTipsHidden(true)} className="text-slate-500 hover:text-slate-800">
            Hide
          </button>
        </div>
      </div>

      <ol className="mt-5 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {guide.steps.map((step, index) => (
          <li key={step.title} className="flex flex-col rounded-lg border border-slate-200 bg-white p-4">
            <span className="flex size-6 items-center justify-center rounded-full bg-brand-600 text-xs font-semibold text-white">
              {index + 1}
            </span>
            <p className="mt-2 text-sm font-semibold text-slate-900">{step.title}</p>
            <p className="mt-1 flex-1 text-sm text-slate-600">{step.text}</p>
            <Link href={step.href} className="mt-3 text-sm font-medium text-brand-700 hover:text-brand-800">
              {step.linkLabel} →
            </Link>
          </li>
        ))}
      </ol>
    </section>
  );
}

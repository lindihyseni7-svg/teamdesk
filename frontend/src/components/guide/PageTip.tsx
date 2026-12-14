"use client";

import Link from "next/link";
import { useAuth } from "@/lib/auth";
import { tipFor } from "@/lib/guide";
import { useTips } from "@/lib/useTips";

/** A blue "how this page works" box at the top of a page. */
export function PageTip({ page }: { page: string }) {
  const { user } = useAuth();
  const { tipsHidden, setTipsHidden } = useTips();

  const text = user ? tipFor(page, user.role) : null;
  if (!text || tipsHidden) return null;

  return (
    <div className="mb-6 flex items-start gap-3 rounded-xl border border-sky-200 bg-sky-50 px-4 py-3 text-sm text-sky-900">
      <span aria-hidden className="mt-0.5 flex size-5 shrink-0 items-center justify-center rounded-full bg-sky-500 text-xs font-bold text-white">
        i
      </span>
      <p className="flex-1">
        {text}{" "}
        <Link href="/help" className="font-medium underline underline-offset-2">
          More help
        </Link>
      </p>
      <button
        onClick={() => setTipsHidden(true)}
        className="text-xs text-sky-700 hover:text-sky-900"
        title="Hide these tips everywhere. You can turn them on again on the Help page."
      >
        Hide tips
      </button>
    </div>
  );
}

import Link from "next/link";

const tones = {
  default: "text-slate-900",
  brand: "text-brand-700",
  green: "text-emerald-700",
  red: "text-red-600",
};

/** A small card with a big number, e.g. "Open tickets: 12". Clickable when `href` is given. */
export function StatCard({ label, value, hint, href, tone = "default" }: {
  label: string;
  value: string | number;
  hint?: string;
  href?: string;
  tone?: keyof typeof tones;
}) {
  const content = (
    <>
      <p className="text-sm text-slate-500">{label}</p>
      <p className={`mt-1 text-3xl font-semibold tracking-tight ${tones[tone]}`}>{value}</p>
      {hint && <p className="mt-1 text-xs text-slate-400">{hint}</p>}
    </>
  );

  const style = "block rounded-xl border border-slate-200 bg-white p-5 shadow-xs";
  return href ? (
    <Link href={href} className={`${style} transition-colors hover:border-brand-300`}>
      {content}
    </Link>
  ) : (
    <div className={style}>{content}</div>
  );
}

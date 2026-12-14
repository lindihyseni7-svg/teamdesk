"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useAuth } from "@/lib/auth";
import { Permissions, type Permission } from "@/lib/permissions";

interface NavItem {
  href: string;
  label: string;
  /** Hide the link when the user does not have this permission. */
  permission?: Permission;
}

const mainLinks: NavItem[] = [
  { href: "/dashboard", label: "Dashboard" },
  { href: "/tickets", label: "Tickets" },
  { href: "/tickets/new", label: "New ticket", permission: Permissions.TicketsCreate },
  { href: "/notifications", label: "Notifications" },
];

const bottomLinks: NavItem[] = [
  { href: "/help", label: "Help: how TeamDesk works" },
  { href: "/profile", label: "My profile" },
];

const adminLinks: NavItem[] = [
  { href: "/admin/users", label: "Users", permission: Permissions.UsersView },
  { href: "/admin/teams", label: "Teams", permission: Permissions.TeamsView },
  { href: "/admin/categories", label: "Categories", permission: Permissions.CategoriesManage },
  { href: "/admin/sla", label: "SLA policies", permission: Permissions.SlaView },
  { href: "/admin/activity", label: "Activity log", permission: Permissions.ActivityViewAll },
];

export function Sidebar({ onNavigate }: { onNavigate?: () => void }) {
  const { can } = useAuth();
  const pathname = usePathname();

  const visible = (items: NavItem[]) => items.filter((item) => !item.permission || can(item.permission));

  // The active link is the longest one that matches the URL,
  // so on "/tickets/new" only "New ticket" lights up, not "Tickets".
  const allLinks = [...mainLinks, ...adminLinks, ...bottomLinks];
  const activeHref = allLinks
    .map((item) => item.href)
    .filter((href) => pathname === href || pathname.startsWith(`${href}/`))
    .sort((a, b) => b.length - a.length)[0];
  const isActive = (href: string) => href === activeHref;

  const renderLinks = (items: NavItem[]) =>
    items.map((item) => (
      <Link
        key={item.href}
        href={item.href}
        onClick={onNavigate}
        className={`block rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
          isActive(item.href) ? "bg-brand-50 text-brand-700" : "text-slate-600 hover:bg-slate-100 hover:text-slate-900"
        }`}
      >
        {item.label}
      </Link>
    ));

  const admin = visible(adminLinks);

  return (
    <nav className="flex h-full flex-col gap-6 p-4">
      <Link href="/dashboard" className="flex items-center gap-2 px-3 text-lg font-semibold text-slate-900">
        <span className="flex size-7 items-center justify-center rounded-lg bg-brand-600 text-sm text-white">T</span>
        TeamDesk
      </Link>

      <div className="space-y-1">{renderLinks(visible(mainLinks))}</div>

      {admin.length > 0 && (
        <div className="space-y-1">
          <p className="px-3 pb-1 text-xs font-semibold uppercase tracking-wide text-slate-400">Administration</p>
          {renderLinks(admin)}
        </div>
      )}

      <div className="mt-auto space-y-1">{renderLinks(bottomLinks)}</div>
    </nav>
  );
}

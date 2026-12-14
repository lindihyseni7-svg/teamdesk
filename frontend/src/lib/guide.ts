// All the help texts of the app, in one file. Change a text here and it changes everywhere.

import type { Role } from "./types";

export interface GuideStep {
  title: string;
  text: string;
  href: string;
  linkLabel: string;
}

export interface RoleGuide {
  summary: string;
  steps: GuideStep[];
}

/** What each role does, shown on the dashboard after login. */
export const roleGuides: Record<Role, RoleGuide> = {
  Customer: {
    summary: "You report problems to the support team and follow them until they are fixed.",
    steps: [
      { title: "Report a problem", text: "Describe what went wrong, pick a category and a priority. You can attach a screenshot.", href: "/tickets/new", linkLabel: "New ticket" },
      { title: "Follow your tickets", text: "The status shows where each ticket is: Open, In progress, Resolved or Closed.", href: "/tickets", linkLabel: "My tickets" },
      { title: "Answer the support team", text: "When an agent replies, the bell at the top shows a red number. Open the ticket and write back.", href: "/notifications", linkLabel: "Notifications" },
      { title: "Confirm the fix", text: "When a ticket is Resolved, click \"Yes, it is fixed\" to close it, or \"Not fixed\" to reopen it.", href: "/tickets?status=Resolved", linkLabel: "Resolved tickets" },
    ],
  },
  Agent: {
    summary: "You solve the tickets that customers send to your team.",
    steps: [
      { title: "Take a ticket", text: "Unassigned tickets of your team wait here. Open one and click \"Claim ticket\".", href: "/tickets?unassigned=true", linkLabel: "Unassigned tickets" },
      { title: "Work on it", text: "Click \"Start working\", then reply to the customer. Tick \"Internal note\" to write something only staff can see.", href: "/tickets?status=InProgress", linkLabel: "In progress" },
      { title: "Resolve it", text: "When the problem is fixed, click \"Mark as resolved\". The customer then confirms or reopens it.", href: "/tickets?status=Resolved", linkLabel: "Resolved tickets" },
      { title: "Watch the deadlines", text: "Every ticket has an SLA deadline. Overdue tickets are shown in red and the manager is told.", href: "/tickets?overdue=true", linkLabel: "Overdue tickets" },
    ],
  },
  Manager: {
    summary: "You lead a support team: you share the work and make sure deadlines are met.",
    steps: [
      { title: "Check the numbers", text: "The team overview below shows created vs resolved tickets, SLA compliance and how each agent is doing.", href: "/dashboard", linkLabel: "Dashboard" },
      { title: "Share the work", text: "Open an unassigned ticket and pick an agent in the \"Assignee\" list on the right.", href: "/tickets?unassigned=true", linkLabel: "Unassigned tickets" },
      { title: "Handle late tickets", text: "Overdue and escalated tickets need you. Raise the priority, reassign, or close spam with a reason.", href: "/tickets?overdue=true", linkLabel: "Overdue tickets" },
      { title: "Manage your team", text: "Add or remove agents from your team.", href: "/admin/teams", linkLabel: "Teams" },
    ],
  },
  Admin: {
    summary: "You set up TeamDesk: who can use it, which teams exist and how fast tickets must be solved. You can also do everything a manager can.",
    steps: [
      { title: "Create accounts", text: "Add agents and managers, change roles, or deactivate people who left.", href: "/admin/users", linkLabel: "Users" },
      { title: "Build teams", text: "Group agents into teams and give each team a manager.", href: "/admin/teams", linkLabel: "Teams" },
      { title: "Route tickets", text: "Each category sends new tickets to one team, e.g. Billing → Billing team.", href: "/admin/categories", linkLabel: "Categories" },
      { title: "Set deadlines", text: "Choose how fast each priority must get a first reply and a solution.", href: "/admin/sla", linkLabel: "SLA policies" },
    ],
  },
};

type PageTip = string | Partial<Record<Role | "Staff", string>>;

/**
 * A short "how this page works" text for each page.
 * A plain string is for everyone; an object can have a text per role ("Staff" = everyone but the customer).
 */
export const pageTips: Record<string, PageTip> = {
  tickets: {
    Customer: "These are your tickets. Click a title to read the conversation. Open = waiting for support, In progress = an agent is working on it, Resolved = please confirm the fix, Closed = done.",
    Staff: "Use the filters to find work. \"Unassigned\" shows tickets nobody has taken yet, \"Overdue\" shows tickets past their SLA deadline. Click a title to open a ticket.",
  },
  newTicket: "Choose the category that fits best: it decides which team gets your ticket. Use \"Urgent\" only when you cannot work at all; higher priority means shorter deadlines for the team.",
  ticket: {
    Customer: "Write your replies at the bottom of the conversation. When the team marks the ticket as Resolved, use the buttons on the right to close it or reopen it.",
    Agent: "The buttons on the right follow the ticket's life: Claim → Start working → Mark as resolved. Yellow messages are internal notes, the customer never sees them. The SLA box shows how much time is left.",
    Manager: "On the right you can pick the assignee and change the priority. \"Close without resolving\" is for duplicates or spam and needs a reason. Yellow messages are internal notes.",
    Admin: "On the right you can pick the assignee and change the priority. \"Close without resolving\" is for duplicates or spam and needs a reason. Yellow messages are internal notes.",
  },
  notifications: "You get a notification when something happens on your tickets: a new reply, a status change or an assignment. Click one to open the ticket.",
  users: "Here you create staff accounts and change roles. Deactivate people instead of deleting them: they cannot log in any more, but their history stays.",
  teams: "Each team has agents and one manager. Agents only see the tickets of their own team. Click a team to see its members.",
  categories: "Every new ticket goes to the default team of its category. An inactive category disappears from the \"New ticket\" form.",
  sla: "How fast the team must answer and solve a ticket, per priority. When a ticket is late it is marked \"Escalated\" and the agent and the manager are told.",
  activity: "Every change on every ticket: who did what and when. Use it to find out what happened to a ticket.",
  profile: "Change your name or your password. After a password change you are signed out everywhere and log in again with the new password.",
};

/** Picks the right text for this role, or nothing. */
export function tipFor(page: string, role: Role): string | null {
  const tip = pageTips[page];
  if (!tip) return null;
  if (typeof tip === "string") return tip;
  return tip[role] ?? (role !== "Customer" ? tip.Staff : undefined) ?? null;
}

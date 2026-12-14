// Same names as Permissions.cs in the API. The API always checks them again;
// the frontend only uses them to hide buttons the user cannot use.
export const Permissions = {
  TicketsCreate: "tickets.create",
  TicketsViewAll: "tickets.view.all",
  TicketsViewTeam: "tickets.view.team",
  TicketsClaim: "tickets.claim",
  TicketsAssign: "tickets.assign",
  TicketsManage: "tickets.manage",
  CommentsInternal: "comments.internal",
  ActivityView: "activity.view",
  ActivityViewAll: "activity.view.all",
  UsersView: "users.view",
  UsersManage: "users.manage",
  TeamsView: "teams.view",
  TeamsManage: "teams.manage",
  TeamMembersManage: "teams.members.manage",
  CategoriesManage: "categories.manage",
  SlaView: "sla.view",
  SlaManage: "sla.manage",
  DashboardOverview: "dashboard.overview",
} as const;

export type Permission = (typeof Permissions)[keyof typeof Permissions];

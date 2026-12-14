// The shapes of the JSON the API sends back. They mirror the C# DTOs.

export type Role = "Customer" | "Agent" | "Manager" | "Admin";
export type TicketStatus = "Open" | "InProgress" | "Resolved" | "Closed";
export type TicketPriority = "Low" | "Medium" | "High" | "Urgent";

export const STATUSES: TicketStatus[] = ["Open", "InProgress", "Resolved", "Closed"];
export const PRIORITIES: TicketPriority[] = ["Low", "Medium", "High", "Urgent"];
export const ROLES: Role[] = ["Customer", "Agent", "Manager", "Admin"];

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CurrentUser {
  id: string;
  email: string;
  fullName: string;
  role: Role;
  teamId: number | null;
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: CurrentUser;
}

export interface TicketListItem {
  id: string;
  number: string;
  title: string;
  status: TicketStatus;
  priority: TicketPriority;
  categoryName: string;
  customerName: string;
  assigneeName: string | null;
  teamName: string | null;
  createdAt: string;
  updatedAt: string;
  resolutionDueAt: string;
  isOverdue: boolean;
  isEscalated: boolean;
}

export interface TicketDetails {
  id: string;
  number: string;
  title: string;
  description: string;
  status: TicketStatus;
  priority: TicketPriority;
  categoryId: number;
  categoryName: string;
  customerId: string;
  customerName: string;
  assigneeId: string | null;
  assigneeName: string | null;
  teamId: number | null;
  teamName: string | null;
  createdAt: string;
  updatedAt: string;
  firstResponseDueAt: string;
  firstRespondedAt: string | null;
  resolutionDueAt: string;
  resolvedAt: string | null;
  closedAt: string | null;
  closeReason: string | null;
  isOverdue: boolean;
  isEscalated: boolean;
}

export interface Attachment {
  id: string;
  commentId: string | null;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedById: string;
  uploadedByName: string;
  createdAt: string;
}

export interface Comment {
  id: string;
  authorId: string;
  authorName: string;
  authorRole: Role;
  body: string;
  isInternal: boolean;
  createdAt: string;
  editedAt: string | null;
  attachments: Attachment[];
}

export interface Activity {
  id: number;
  ticketId: string | null;
  ticketNumber: string | null;
  actorId: string | null;
  actorName: string;
  action: string;
  oldValue: string | null;
  newValue: string | null;
  createdAt: string;
}

export interface Notification {
  id: string;
  type: string;
  message: string;
  ticketId: string | null;
  ticketNumber: string | null;
  isRead: boolean;
  createdAt: string;
}

export interface User {
  id: string;
  email: string;
  fullName: string;
  role: Role;
  isActive: boolean;
  teamId: number | null;
  teamName: string | null;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface Team {
  id: number;
  name: string;
  description: string | null;
  managerId: string | null;
  managerName: string | null;
  memberCount: number;
  createdAt: string;
}

export interface TeamMember {
  id: string;
  fullName: string;
  email: string;
  role: Role;
  isActive: boolean;
}

export interface TeamDetails {
  id: number;
  name: string;
  description: string | null;
  managerId: string | null;
  managerName: string | null;
  members: TeamMember[];
}

export interface Category {
  id: number;
  name: string;
  isActive: boolean;
  defaultTeamId: number | null;
  defaultTeamName: string | null;
}

export interface SlaPolicy {
  priority: TicketPriority;
  firstResponseMinutes: number;
  resolutionMinutes: number;
}

export interface MyDashboard {
  open: number;
  inProgress: number;
  resolved: number;
  closed: number;
  overdue: number;
  assignedToMe: number;
  unassignedInMyTeam: number;
}

export interface CountByKey {
  key: string;
  count: number;
}

export interface DailyCount {
  date: string;
  created: number;
  resolved: number;
}

export interface Overview {
  days: number;
  createdInPeriod: number;
  resolvedInPeriod: number;
  openNow: number;
  overdueNow: number;
  escalatedInPeriod: number;
  averageFirstResponseMinutes: number | null;
  averageResolutionHours: number | null;
  slaCompliancePercent: number | null;
  byStatus: CountByKey[];
  openByPriority: CountByKey[];
  perDay: DailyCount[];
}

export interface AgentPerformance {
  agentId: string;
  agentName: string;
  teamName: string | null;
  openAssigned: number;
  resolvedInPeriod: number;
  averageResolutionHours: number | null;
  slaCompliancePercent: number | null;
}

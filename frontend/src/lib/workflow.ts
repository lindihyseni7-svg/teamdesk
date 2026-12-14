// Mirror of Domain/Rules/TicketWorkflow.cs: which status moves exist.
// The API checks this again, the frontend only uses it to show the right buttons.

import type { TicketStatus } from "./types";

export const allowedMoves: Record<TicketStatus, TicketStatus[]> = {
  Open: ["InProgress", "Closed"],
  InProgress: ["Resolved", "Closed"],
  Resolved: ["Closed", "Open"],
  Closed: [],
};

export function canMove(from: TicketStatus, to: TicketStatus) {
  return allowedMoves[from].includes(to);
}

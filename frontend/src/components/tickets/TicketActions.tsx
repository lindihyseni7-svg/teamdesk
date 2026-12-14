"use client";

import { useState } from "react";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { useApi } from "@/lib/useApi";
import { Permissions } from "@/lib/permissions";
import { canMove } from "@/lib/workflow";
import { PRIORITIES, type PagedResult, type TicketDetails, type TicketStatus, type User } from "@/lib/types";
import { Button } from "../ui/Button";
import { ErrorMessage } from "../ui/Feedback";
import { Field, Select, Textarea } from "../ui/Form";
import { Modal } from "../ui/Modal";

interface Props {
  ticket: TicketDetails;
  onChanged: (ticket: TicketDetails) => void;
}

/**
 * The buttons on the right side of a ticket. Which buttons show depends on
 * the user's role, the ticket status and who the ticket is assigned to.
 */
export function TicketActions({ ticket, onChanged }: Props) {
  const { user, can } = useAuth();
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [isCloseOpen, setIsCloseOpen] = useState(false);

  if (!user) return null;

  const isCustomer = user.role === "Customer";
  const isManager = can(Permissions.TicketsManage);
  const isAssignee = ticket.assigneeId === user.id;

  /** Runs one API call, shows a spinner on that button, and passes the updated ticket up. */
  const run = async (name: string, action: () => Promise<TicketDetails>) => {
    setError(null);
    setBusy(name);
    try {
      onChanged(await action());
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(null);
    }
  };

  const changeStatus = (status: TicketStatus, reason?: string) =>
    run(status, () => api.patch<TicketDetails>(`/tickets/${ticket.id}/status`, { status, reason }));

  // Who sees which button (the same rules as TicketPermissions.cs in the API).
  const staffCanWork = isManager || isAssignee;
  const show = {
    claim: can(Permissions.TicketsClaim) && !ticket.assigneeId && ticket.teamId === user.teamId && ticket.status !== "Closed",
    start: staffCanWork && !isCustomer && ticket.status === "Open" && !!ticket.assigneeId,
    resolve: staffCanWork && !isCustomer && canMove(ticket.status, "Resolved"),
    confirmClose: ticket.status === "Resolved" && (isCustomer || staffCanWork),
    reopen: ticket.status === "Resolved" && (isCustomer || staffCanWork),
    closeWithReason: isManager && (ticket.status === "Open" || ticket.status === "InProgress"),
  };

  const hasButtons = Object.values(show).some(Boolean);

  /** Explains why there are no buttons, so the box is never just empty. */
  const nothingToDoText = () => {
    if (ticket.status === "Closed") return "This ticket is closed. Nothing is left to do.";
    if (isCustomer) return "Our team is working on your ticket. You will get a notification when something changes.";
    if (!ticket.assigneeId) return "This ticket belongs to another team. Its agents or a manager can take it.";
    return `Only ${ticket.assigneeName} (the assigned agent) or a manager can change the status.`;
  };

  return (
    <div className="space-y-4">
      <ErrorMessage message={error} />

      <div className="flex flex-col gap-2">
        {show.claim && (
          <Button isLoading={busy === "claim"} onClick={() => run("claim", () => api.post(`/tickets/${ticket.id}/claim`))}>
            Claim ticket
          </Button>
        )}
        {show.start && (
          <Button isLoading={busy === "InProgress"} onClick={() => changeStatus("InProgress")}>
            Start working
          </Button>
        )}
        {show.resolve && (
          <Button isLoading={busy === "Resolved"} onClick={() => changeStatus("Resolved")}>
            Mark as resolved
          </Button>
        )}
        {show.confirmClose && (
          <Button isLoading={busy === "Closed"} onClick={() => changeStatus("Closed")}>
            {isCustomer ? "Yes, it is fixed – close" : "Close ticket"}
          </Button>
        )}
        {show.reopen && (
          <Button variant="secondary" isLoading={busy === "Open"} onClick={() => changeStatus("Open")}>
            {isCustomer ? "Not fixed – reopen" : "Reopen"}
          </Button>
        )}
        {show.closeWithReason && (
          <Button variant="danger" onClick={() => setIsCloseOpen(true)}>
            Close without resolving
          </Button>
        )}
      </div>

      {!isCustomer && <PrioritySelect ticket={ticket} disabled={ticket.status === "Closed"} onChange={run} />}
      {can(Permissions.TicketsAssign) && ticket.status !== "Closed" && <AssigneeSelect ticket={ticket} onChange={run} />}

      {!hasButtons && <p className="text-sm text-slate-500">{nothingToDoText()}</p>}

      <CloseWithReasonModal
        open={isCloseOpen}
        onClose={() => setIsCloseOpen(false)}
        onConfirm={async (reason) => {
          await changeStatus("Closed", reason);
          setIsCloseOpen(false);
        }}
      />
    </div>
  );
}

type RunAction = (name: string, action: () => Promise<TicketDetails>) => Promise<void>;

function PrioritySelect({ ticket, disabled, onChange }: { ticket: TicketDetails; disabled: boolean; onChange: RunAction }) {
  return (
    <Field label="Priority">
      <Select
        value={ticket.priority}
        disabled={disabled}
        onChange={(e) =>
          onChange("priority", () => api.patch(`/tickets/${ticket.id}/priority`, { priority: e.target.value }))
        }
      >
        {PRIORITIES.map((priority) => (
          <option key={priority}>{priority}</option>
        ))}
      </Select>
    </Field>
  );
}

function AssigneeSelect({ ticket, onChange }: { ticket: TicketDetails; onChange: RunAction }) {
  const { data } = useApi<PagedResult<User>>("/users?role=Agent&isActive=true&pageSize=100");

  return (
    <Field label="Assignee">
      <Select
        value={ticket.assigneeId ?? ""}
        onChange={(e) =>
          onChange("assign", () => api.post(`/tickets/${ticket.id}/assign`, { assigneeId: e.target.value || null }))
        }
      >
        <option value="">Unassigned</option>
        {/* Keep the current assignee in the list even if they are a manager. */}
        {ticket.assigneeId && !data?.items.some((u) => u.id === ticket.assigneeId) && (
          <option value={ticket.assigneeId}>{ticket.assigneeName}</option>
        )}
        {data?.items.map((agent) => (
          <option key={agent.id} value={agent.id}>
            {agent.fullName} {agent.teamName ? `(${agent.teamName})` : ""}
          </option>
        ))}
      </Select>
    </Field>
  );
}

function CloseWithReasonModal({ open, onClose, onConfirm }: {
  open: boolean;
  onClose: () => void;
  onConfirm: (reason: string) => Promise<void>;
}) {
  const [reason, setReason] = useState("");

  return (
    <Modal title="Close ticket" open={open} onClose={onClose}>
      <form
        className="space-y-4"
        onSubmit={(e) => {
          e.preventDefault();
          onConfirm(reason);
        }}
      >
        <Field label="Why is this ticket closed?" hint="For example: duplicate, spam, customer did not answer.">
          <Textarea value={reason} onChange={(e) => setReason(e.target.value)} required />
        </Field>
        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="danger">
            Close ticket
          </Button>
        </div>
      </form>
    </Modal>
  );
}

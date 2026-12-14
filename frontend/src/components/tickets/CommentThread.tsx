"use client";

import { useState } from "react";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { timeAgo } from "@/lib/format";
import { Permissions } from "@/lib/permissions";
import type { Attachment, Comment } from "@/lib/types";
import { Button } from "../ui/Button";
import { ErrorMessage } from "../ui/Feedback";
import { Checkbox, Textarea } from "../ui/Form";
import { Badge } from "../ui/Layout";
import { AttachmentList } from "./AttachmentList";

interface Props {
  ticketId: string;
  comments: Comment[];
  canReply: boolean;
  onChanged: () => void;
}

export function CommentThread({ ticketId, comments, canReply, onChanged }: Props) {
  return (
    <div className="space-y-4">
      {comments.length === 0 && <p className="text-sm text-slate-500">No replies yet.</p>}

      {comments.map((comment) => (
        <CommentItem key={comment.id} comment={comment} onChanged={onChanged} />
      ))}

      {canReply && <ReplyForm ticketId={ticketId} onSent={onChanged} />}
    </div>
  );
}

function CommentItem({ comment, onChanged }: { comment: Comment; onChanged: () => void }) {
  const { user } = useAuth();
  const [now] = useState(() => Date.now());

  // Same rule as the API: the author can delete within 15 minutes.
  const minutesOld = (now - new Date(comment.createdAt).getTime()) / 60000;
  const canDelete = comment.authorId === user?.id && minutesOld <= 15;

  const remove = async () => {
    await api.delete(`/comments/${comment.id}`);
    onChanged();
  };

  return (
    <article className={`rounded-lg border p-4 ${comment.isInternal ? "border-amber-200 bg-amber-50/60" : "border-slate-200 bg-white"}`}>
      <header className="mb-2 flex flex-wrap items-center gap-2 text-sm">
        <span className="font-medium text-slate-900">{comment.authorName}</span>
        {comment.authorRole !== "Customer" && <Badge color="indigo">Staff</Badge>}
        {comment.isInternal && <Badge color="yellow">Internal note</Badge>}
        <span className="text-xs text-slate-400">{timeAgo(comment.createdAt)}</span>
        {canDelete && (
          <button onClick={remove} className="ml-auto text-xs text-slate-400 hover:text-red-600">
            Delete
          </button>
        )}
      </header>
      <p className="whitespace-pre-wrap text-sm text-slate-700">{comment.body}</p>
      <AttachmentList attachments={comment.attachments} />
    </article>
  );
}

function ReplyForm({ ticketId, onSent }: { ticketId: string; onSent: () => void }) {
  const { can } = useAuth();
  const [body, setBody] = useState("");
  const [isInternal, setIsInternal] = useState(false);
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isSending, setIsSending] = useState(false);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    setIsSending(true);

    try {
      // 1. Save the comment.  2. If a file was chosen, attach it to that comment.
      const comment = await api.post<Comment>(`/tickets/${ticketId}/comments`, { body, isInternal });
      if (file) {
        const form = new FormData();
        form.append("file", file);
        form.append("commentId", comment.id);
        await api.upload<Attachment>(`/tickets/${ticketId}/attachments`, form);
      }

      setBody("");
      setFile(null);
      setIsInternal(false);
      onSent();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setIsSending(false);
    }
  };

  return (
    <form onSubmit={submit} className="space-y-3 rounded-lg border border-slate-200 bg-white p-4">
      <ErrorMessage message={error} />
      <Textarea
        placeholder={isInternal ? "Write a note only staff can see…" : "Write a reply…"}
        value={body}
        onChange={(e) => setBody(e.target.value)}
        required
      />
      <div className="flex flex-wrap items-center gap-4">
        <input
          type="file"
          onChange={(e) => setFile(e.target.files?.[0] ?? null)}
          className="text-xs text-slate-500 file:mr-2 file:rounded-md file:border-0 file:bg-slate-100 file:px-2 file:py-1 file:text-xs"
        />
        {can(Permissions.CommentsInternal) && (
          <Checkbox label="Internal note" checked={isInternal} onChange={(e) => setIsInternal(e.target.checked)} />
        )}
        <Button type="submit" isLoading={isSending} className="ml-auto">
          {isInternal ? "Add note" : "Send reply"}
        </Button>
      </div>
    </form>
  );
}

"use client";

import { downloadFile } from "@/lib/api";
import { formatFileSize } from "@/lib/format";
import type { Attachment } from "@/lib/types";

export function AttachmentList({ attachments }: { attachments: Attachment[] }) {
  if (attachments.length === 0) return null;

  return (
    <ul className="mt-2 flex flex-wrap gap-2">
      {attachments.map((file) => (
        <li key={file.id}>
          <button
            onClick={() => downloadFile(`/attachments/${file.id}`, file.fileName)}
            className="inline-flex items-center gap-1.5 rounded-md border border-slate-200 bg-slate-50 px-2 py-1 text-xs text-slate-700 hover:border-brand-300 hover:text-brand-700"
          >
            📎 {file.fileName}
            <span className="text-slate-400">({formatFileSize(file.sizeBytes)})</span>
          </button>
        </li>
      ))}
    </ul>
  );
}

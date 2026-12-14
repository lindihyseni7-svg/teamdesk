import { Button } from "./Button";

export function Pagination({ page, totalPages, totalCount, onChange }: {
  page: number;
  totalPages: number;
  totalCount: number;
  onChange: (page: number) => void;
}) {
  if (totalPages <= 1) {
    return <p className="px-5 py-3 text-xs text-slate-500">{totalCount} result{totalCount === 1 ? "" : "s"}</p>;
  }

  return (
    <div className="flex items-center justify-between gap-3 px-5 py-3">
      <p className="text-xs text-slate-500">
        Page {page} of {totalPages} · {totalCount} results
      </p>
      <div className="flex gap-2">
        <Button variant="secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>
          Previous
        </Button>
        <Button variant="secondary" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
          Next
        </Button>
      </div>
    </div>
  );
}

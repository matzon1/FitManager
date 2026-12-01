import Button from "./ui/Button";

type Props = {
  page: number;
  pageSize: number;
  totalCount: number;
  noun: string; // "member", "payment"
  onPageChange: (page: number) => void;
};

export default function Pagination({
  page,
  pageSize,
  totalCount,
  noun,
  onPageChange,
}: Props) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <div className="flex items-center justify-between mt-4 text-sm text-muted">
      <span>
        {totalCount} {totalCount === 1 ? noun : `${noun}s`}
      </span>
      <div className="flex items-center gap-2">
        <Button
          variant="secondary"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          Previous
        </Button>
        <span>
          Page {page} of {totalPages}
        </span>
        <Button
          variant="secondary"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          Next
        </Button>
      </div>
    </div>
  );
}

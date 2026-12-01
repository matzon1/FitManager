import { useQuery } from "@tanstack/react-query";
import { Pencil, RefreshCw, X } from "lucide-react";
import Badge from "./ui/Badge";
import Button from "./ui/Button";
import Card from "./ui/Card";
import { membersApi } from "../api/endpoints";
import { parseUtc } from "../utils/dates";
import {
  memberStatusTone,
  paymentStatusTone,
  stateLabel,
  stateTone,
} from "../utils/memberships";
import type { MemberListItem } from "../types";

type Props = {
  member: MemberListItem;
  isAdmin: boolean;
  onClose: () => void;
  onEdit: () => void;
  onRenew: () => void;
};

const formatDate = (iso: string) => parseUtc(iso).toLocaleDateString();

export default function MemberPanel({
  member,
  isAdmin,
  onClose,
  onEdit,
  onRenew,
}: Props) {
  const {
    data: payments,
    isLoading,
    isError,
  } = useQuery({
    queryKey: ["member-payments", member.id],
    queryFn: () => membersApi.getPayments(member.id),
  });

  return (
    <Card className="p-5 mb-6">
      <div className="flex items-start justify-between gap-3 mb-4">
        <div>
          <h2 className="text-lg font-semibold text-foreground">
            {member.firstName} {member.lastName}
          </h2>
          <p className="text-sm text-muted">
            {member.email} · {member.phone}
          </p>
        </div>
        <button
          type="button"
          aria-label="Close panel"
          onClick={onClose}
          className="p-1 rounded text-muted hover:text-foreground"
        >
          <X size={18} />
        </button>
      </div>

      <div className="flex flex-wrap items-center gap-2 mb-4">
        <Badge tone={memberStatusTone[member.status] ?? "neutral"}>
          {member.status}
        </Badge>
        <Badge tone={stateTone[member.membershipState]}>
          {stateLabel[member.membershipState]}
        </Badge>
        {member.membershipEndDate && (
          <span className="text-sm text-muted">
            Ends {formatDate(member.membershipEndDate)}
          </span>
        )}
      </div>

      {isAdmin && (
        <div className="flex flex-wrap gap-2 mb-5">
          <Button onClick={onRenew}>
            <RefreshCw size={16} /> Renew
          </Button>
          <Button variant="secondary" onClick={onEdit}>
            <Pencil size={16} /> Edit
          </Button>
        </div>
      )}

      <h3 className="text-sm font-medium text-foreground mb-2">
        Payment history
      </h3>

      {isLoading && <p className="text-sm text-muted">Loading...</p>}
      {isError && (
        <p role="alert" className="text-sm text-danger">
          Could not load the payments.
        </p>
      )}

      {payments && (
        <div className="overflow-x-auto border border-border rounded-lg">
          <table className="w-full text-sm">
            <thead className="bg-surface-2 border-b border-border">
              <tr>
                {["Date", "Plan", "Period", "Amount", "Status"].map((h) => (
                  <th
                    key={h}
                    className="text-left px-4 py-2 font-medium text-muted"
                  >
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {payments.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-4 text-center text-muted">
                    No payments yet.
                  </td>
                </tr>
              )}
              {payments.map((p) => (
                <tr key={p.id}>
                  <td className="px-4 py-2 text-muted">
                    {formatDate(p.paymentDate)}
                  </td>
                  <td className="px-4 py-2 text-foreground">
                    {p.planName ?? "-"}
                  </td>
                  <td className="px-4 py-2 text-muted">
                    {p.periodStart && p.periodEnd
                      ? `${formatDate(p.periodStart)} to ${formatDate(p.periodEnd)}`
                      : "-"}
                  </td>
                  <td className="px-4 py-2 text-foreground">
                    {p.amount.toFixed(2)}
                  </td>
                  <td className="px-4 py-2">
                    <Badge tone={paymentStatusTone[p.status] ?? "neutral"}>
                      {p.status}
                    </Badge>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  );
}

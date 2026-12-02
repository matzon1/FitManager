import { useState } from "react";
import {
  keepPreviousData,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { useLocation } from "react-router-dom";
import { isAxiosError } from "axios";
import { paymentsApi, membersApi, plansApi } from "../api/endpoints";
import type { Payment, MemberMembershipStatus, MemberListItem } from "../types";
import { Plus } from "lucide-react";
import { useAuthStore } from "../store/authStore";
import { parseUtc } from "../utils/dates";
import Button from "../components/ui/Button";
import Badge from "../components/ui/Badge";
import Card from "../components/ui/Card";
import { Input, Select } from "../components/ui/Field";
import MemberSearch from "../components/MemberSearch";
import Pagination from "../components/Pagination";
import { paymentStatusTone, stateTone } from "../utils/memberships";
import PlanPicker from "./PlanPicker";

function stateText(s: MemberMembershipStatus): string {
  if (s.state === "New" || !s.endDate) return "New member - first payment";
  const end = parseUtc(s.endDate);
  const date = end.toLocaleDateString();
  const days = Math.ceil((end.getTime() - Date.now()) / 86_400_000);
  if (s.state === "Active") return `Active until ${date}`;
  if (s.state === "ExpiringSoon") return `Expiring in ${days} days (${date})`;
  return `Expired on ${date}`;
}

const emptyForm = { planId: 0, status: 0, notes: "" };

export function PaymentsPage() {
  const queryClient = useQueryClient();

  // "Renew" in the member panel sends the member here
  const location = useLocation();
  const incoming =
    (location.state as { member?: MemberListItem } | null)?.member ?? null;

  const [page, setPage] = useState(1);
  const { data, isLoading } = useQuery({
    queryKey: ["payments", page],
    queryFn: () => paymentsApi.getPage(page),
    placeholderData: keepPreviousData,
  });
  const payments = data?.items ?? [];

  const [showForm, setShowForm] = useState(incoming !== null);
  const [form, setForm] = useState(emptyForm);
  const [member, setMember] = useState<MemberListItem | null>(incoming);
  const [error, setError] = useState("");
  const role = useAuthStore((s) => s.role);

  // 0 means "no member selected yet"
  const memberId = member?.id ?? 0;

  const { data: plans } = useQuery({
    queryKey: ["plans"],
    queryFn: plansApi.getAll,
  });
  const { data: status } = useQuery({
    queryKey: ["membership-status", memberId],
    queryFn: () => membersApi.getMembershipStatus(memberId),
    enabled: memberId !== 0,
  });

  const activePlans = plans?.filter((p) => p.isActive);

  // The plan the member paid for last time is selected by default
  const lastPlanId = status?.lastPlanId ?? 0;
  const lastPlanIsActive =
    activePlans?.some((p) => p.id === lastPlanId) ?? false;
  const planId =
    form.planId !== 0 ? form.planId : lastPlanIsActive ? lastPlanId : 0;

  const closeForm = () => {
    setShowForm(false);
    setError("");
    setForm(emptyForm);
    setMember(null);
  };

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    if (memberId === 0) {
      setError("Please select a member.");
      return;
    }
    if (planId === 0) {
      setError("Please select a plan.");
      return;
    }
    try {
      await paymentsApi.create({
        memberId,
        membershipPlanId: planId,
        status: form.status,
        notes: form.notes,
      });
      closeForm();
      setPage(1); // the new payment is the newest, so it is on page 1
      queryClient.invalidateQueries({ queryKey: ["payments"] });
      // A paid payment creates a membership, so these lists are old now
      queryClient.invalidateQueries({ queryKey: ["members"] });
      queryClient.invalidateQueries({ queryKey: ["membership-status"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard"] });
    } catch (err) {
      if (isAxiosError(err) && err.response?.status === 404) {
        setError("The member or the plan was not found.");
      } else {
        setError("Failed to save the payment. Please try again.");
      }
    }
  };

  if (isLoading) return <div className="text-muted">Loading...</div>;

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-xl font-semibold text-foreground">Payments</h1>
        {role === "Admin" && (
          <Button onClick={() => setShowForm(true)}>
            <Plus size={16} /> Add payment
          </Button>
        )}
      </div>

      {showForm && (
        <Card className="p-5 mb-6">
          <h2 className="font-medium mb-4 text-foreground">New payment</h2>
          <form
            onSubmit={handleCreate}
            className="grid grid-cols-1 sm:grid-cols-2 gap-3"
          >
            <div className="sm:col-span-2">
              {member ? (
                <div className="flex items-center justify-between gap-3">
                  <span className="font-medium text-foreground">
                    {member.firstName} {member.lastName}
                  </span>
                  <Button
                    type="button"
                    variant="secondary"
                    onClick={() => {
                      setMember(null);
                      setForm({ ...form, planId: 0 });
                    }}
                  >
                    Change
                  </Button>
                </div>
              ) : (
                <MemberSearch onSelect={setMember} />
              )}
            </div>

            {memberId !== 0 && status && (
              <div className="sm:col-span-2">
                <Badge tone={stateTone[status.state]}>
                  {stateText(status)}
                </Badge>
              </div>
            )}

            {memberId !== 0 && (
              <div className="sm:col-span-2">
                <PlanPicker
                  plans={activePlans ?? []}
                  value={planId}
                  onChange={(id) => setForm({ ...form, planId: id })}
                />
              </div>
            )}

            <Select
              aria-label="Payment status"
              value={form.status}
              onChange={(e) =>
                setForm({ ...form, status: Number(e.target.value) })
              }
            >
              <option value={0}>Paid</option>
              <option value={1}>Pending</option>
              <option value={2}>Overdue</option>
              <option value={3}>Refunded</option>
            </Select>

            <Input
              aria-label="Notes"
              placeholder="Notes"
              value={form.notes}
              onChange={(e) => setForm({ ...form, notes: e.target.value })}
            />

            {error && (
              <p role="alert" className="text-sm text-danger sm:col-span-2">
                {error}
              </p>
            )}

            <div className="sm:col-span-2 flex gap-2 justify-end">
              <Button type="button" variant="secondary" onClick={closeForm}>
                Cancel
              </Button>
              <Button type="submit">Save</Button>
            </div>
          </form>
        </Card>
      )}

      <Card className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-surface-2 border-b border-border">
            <tr>
              {[
                "Member",
                "Plan",
                "Amount",
                "Status",
                "Notes",
                "Payment Date",
              ].map((h) => (
                <th
                  key={h}
                  className="text-left px-4 py-3 font-medium text-muted"
                >
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {payments.length === 0 && (
              <tr>
                <td colSpan={6} className="px-4 py-6 text-center text-muted">
                  No payments yet.
                </td>
              </tr>
            )}
            {payments.map((p: Payment) => (
              <tr key={p.id} className="hover:bg-surface-2">
                <td className="px-4 py-3 font-medium text-foreground">
                  {p.memberName}
                </td>

                <td className="px-4 py-3 text-foreground">
                  {p.planName ?? "-"}
                </td>
                <td className="px-4 py-3 text-foreground">
                  {p.amount.toFixed(2)}
                </td>
                <td className="px-4 py-3">
                  <Badge tone={paymentStatusTone[p.status] ?? "neutral"}>
                    {p.status}
                  </Badge>
                </td>
                <td className="px-4 py-3 text-muted">{p.notes}</td>
                <td className="px-4 py-3 text-muted">
                  {parseUtc(p.paymentDate).toLocaleDateString()}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </Card>

      {data && (
        <Pagination
          page={page}
          pageSize={data.pageSize}
          totalCount={data.totalCount}
          noun="payment"
          onPageChange={setPage}
        />
      )}
    </div>
  );
}

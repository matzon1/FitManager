import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { isAxiosError } from "axios";
import { paymentsApi, membersApi, plansApi } from "../api/endpoints";
import type { Payment, MemberMembershipStatus } from "../types";
import { Plus } from "lucide-react";
import { useAuthStore } from "../store/authStore";
import { parseUtc } from "../utils/dates";
import Button from "../components/ui/Button";
import Badge, { type Tone } from "../components/ui/Badge";
import Card from "../components/ui/Card";
import { Input, Select } from "../components/ui/Field";

const statusTone: Record<string, Tone> = {
  Paid: "success",
  Pending: "warning",
  Overdue: "danger",
  Refunded: "neutral",
};

const stateTone: Record<MemberMembershipStatus["state"], Tone> = {
  New: "info",
  Active: "success",
  ExpiringSoon: "warning",
  Expired: "danger",
};

function stateText(s: MemberMembershipStatus): string {
  if (s.state === "New" || !s.endDate) return "New member - first payment";
  const end = parseUtc(s.endDate);
  const date = end.toLocaleDateString();
  const days = Math.ceil((end.getTime() - Date.now()) / 86_400_000);
  if (s.state === "Active") return `Active until ${date}`;
  if (s.state === "ExpiringSoon") return `Expiring in ${days} days (${date})`;
  return `Expired on ${date}`;
}

const emptyForm = { memberId: 0, planId: 0, status: 0, notes: "" };

export function PaymentsPage() {
  const queryClient = useQueryClient();
  const {
    data: payments,
    isLoading,
    refetch,
  } = useQuery({ queryKey: ["payments"], queryFn: paymentsApi.getAll });
  const [showForm, setShowForm] = useState(false);
  const [form, setForm] = useState(emptyForm);
  const [error, setError] = useState("");
  const role = useAuthStore((s) => s.role);
  const { data: members } = useQuery({
    queryKey: ["members"],
    queryFn: membersApi.getAll,
  });
  const { data: plans } = useQuery({
    queryKey: ["plans"],
    queryFn: plansApi.getAll,
  });
  const { data: status } = useQuery({
    queryKey: ["membership-status", form.memberId],
    queryFn: () => membersApi.getMembershipStatus(form.memberId),
    enabled: form.memberId !== 0,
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
  };

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    if (form.memberId === 0) {
      setError("Please select a member.");
      return;
    }
    if (planId === 0) {
      setError("Please select a plan.");
      return;
    }
    try {
      await paymentsApi.create({
        memberId: form.memberId,
        membershipPlanId: planId,
        status: form.status,
        notes: form.notes,
      });
      closeForm();
      refetch();
      // A paid payment creates a membership, so these lists are old now
      queryClient.invalidateQueries({ queryKey: ["memberships"] });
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
            <Select
              aria-label="Member"
              value={form.memberId}
              onChange={(e) =>
                setForm({
                  ...form,
                  memberId: Number(e.target.value),
                  planId: 0,
                })
              }
            >
              <option value={0}>Select member</option>
              {members?.map((m) => (
                <option key={m.id} value={m.id}>
                  {m.firstName} {m.lastName}
                </option>
              ))}
            </Select>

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

            {form.memberId !== 0 && status && (
              <div className="sm:col-span-2">
                <Badge tone={stateTone[status.state]}>
                  {stateText(status)}
                </Badge>
              </div>
            )}

            {form.memberId !== 0 && (
              <div className="sm:col-span-2 grid grid-cols-1 sm:grid-cols-3 gap-3">
                {activePlans?.map((p) => {
                  const selected = p.id === planId;
                  return (
                    <button
                      key={p.id}
                      type="button"
                      aria-pressed={selected}
                      onClick={() => setForm({ ...form, planId: p.id })}
                      className={`text-left rounded-lg border p-3 transition-colors ${
                        selected
                          ? "border-primary bg-primary/10"
                          : "border-border hover:bg-surface-2"
                      }`}
                    >
                      <div className="font-medium text-foreground">
                        {p.name}
                      </div>
                      <div className="text-lg font-semibold text-foreground">
                        ${p.price.toFixed(2)}
                      </div>
                      <div className="text-xs text-muted">
                        {p.durationMonths}{" "}
                        {p.durationMonths === 1 ? "month" : "months"}
                      </div>
                    </button>
                  );
                })}
              </div>
            )}

            <Input
              className="sm:col-span-2"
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
              {["Member", "Amount", "Status", "Notes", "Payment Date"].map(
                (h) => (
                  <th
                    key={h}
                    className="text-left px-4 py-3 font-medium text-muted"
                  >
                    {h}
                  </th>
                ),
              )}
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {payments?.map((p: Payment) => (
              <tr key={p.id} className="hover:bg-surface-2">
                <td className="px-4 py-3 font-medium text-foreground">
                  {p.memberName}
                </td>
                <td className="px-4 py-3 text-foreground">
                  {p.amount.toFixed(2)}
                </td>
                <td className="px-4 py-3">
                  <Badge tone={statusTone[p.status] ?? "neutral"}>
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
    </div>
  );
}

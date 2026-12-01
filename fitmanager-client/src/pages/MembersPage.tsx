import { useState } from "react";
import {
  keepPreviousData,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { Pencil, Plus, Search } from "lucide-react";
import Button from "../components/ui/Button";
import Badge from "../components/ui/Badge";
import Card from "../components/ui/Card";
import { Input, Select } from "../components/ui/Field";
import PlanPicker from "./PlanPicker";
import { membersApi, paymentsApi, plansApi } from "../api/endpoints";
import type { MemberListItem } from "../types";
import { useAuthStore as useAuth } from "../store/authStore";
import { useDebounce } from "../hooks/useDebounce";
import { parseUtc } from "../utils/dates";
import { memberStatusTone, stateLabel, stateTone } from "../utils/memberships";
import { useNavigate } from "react-router-dom";
import MemberPanel from "../components/MemberPanel";

// The server sends the status as text, but it wants a number when we save
const statusValues: Record<string, number> = {
  Active: 0,
  Frozen: 1,
  Expired: 2,
  Cancelled: 3,
};

const baseHeaders = ["Name", "Email", "Phone", "Membership", "Status"];

const memberFields = [
  { key: "firstName", label: "First name", type: "text" },
  { key: "lastName", label: "Last name", type: "text" },
  { key: "email", label: "Email", type: "email" },
  { key: "phone", label: "Phone", type: "tel" },
] as const;

const emptyForm = {
  firstName: "",
  lastName: "",
  email: "",
  phone: "",
  dateOfBirth: "",
};

const emptyEdit = { ...emptyForm, status: 0 };

export function MembersPage() {
  const queryClient = useQueryClient();
  const role = useAuth((s) => s.role);

  // search and pages
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const debounced = useDebounce(search.trim(), 300);
  const term = debounced.length >= 2 ? debounced : "";

  const { data, isLoading, isError } = useQuery({
    queryKey: ["members", term, page],
    queryFn: () => membersApi.getPage(term, page),
    placeholderData: keepPreviousData,
  });
  const members = data?.items ?? [];
  const totalPages = data
    ? Math.max(1, Math.ceil(data.totalCount / data.pageSize))
    : 1;

  const headers = role === "Admin" ? [...baseHeaders, "Actions"] : baseHeaders;

  const { data: plans } = useQuery({
    queryKey: ["plans"],
    queryFn: plansApi.getAll,
  });
  const activePlans = plans?.filter((p) => p.isActive) ?? [];

  // the "add member" form
  const [showForm, setShowForm] = useState(false);
  const [step, setStep] = useState<1 | 2>(1);
  const [form, setForm] = useState(emptyForm);
  const [planId, setPlanId] = useState(0);
  const [payStatus, setPayStatus] = useState(0);
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  // set when the member exists but the payment failed
  const [createdId, setCreatedId] = useState<number | null>(null);

  // the "edit member" form
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editForm, setEditForm] = useState(emptyEdit);
  const [editError, setEditError] = useState("");
  const [editSaving, setEditSaving] = useState(false);
  // the member panel (history + actions)
  const navigate = useNavigate();
  const [panel, setPanel] = useState<MemberListItem | null>(null);

  const closeForm = () => {
    setShowForm(false);
    setStep(1);
    setForm(emptyForm);
    setPlanId(0);
    setPayStatus(0);
    setNotes("");
    setError("");
    setCreatedId(null);
  };

  const closeEdit = () => {
    setEditingId(null);
    setEditForm(emptyEdit);
    setEditError("");
  };

  const closePanel = () => setPanel(null);

  const openPanel = (m: MemberListItem) => {
    closeForm();
    closeEdit();
    setPanel(m);
  };

  const refreshAll = () => {
    queryClient.invalidateQueries({ queryKey: ["members"] });
    queryClient.invalidateQueries({ queryKey: ["payments"] });
    queryClient.invalidateQueries({ queryKey: ["dashboard"] });
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    if (planId === 0) {
      setError("Please select a plan.");
      return;
    }
    setSaving(true);

    // 1. create the member (only if it does not exist yet)
    let memberId = createdId;
    if (memberId === null) {
      try {
        const member = await membersApi.create(form);
        memberId = member.id;
        setCreatedId(member.id);
        refreshAll();
      } catch {
        setError("Failed to create the member. Check the data and try again.");
        setSaving(false);
        return;
      }
    }

    // 2. create the payment (this also creates the membership)
    try {
      await paymentsApi.create({
        memberId,
        membershipPlanId: planId,
        status: payStatus,
        notes,
      });
      refreshAll();
      closeForm();
    } catch {
      setError(
        "The member was created, but the payment failed. Press Save to try the payment again.",
      );
    } finally {
      setSaving(false);
    }
  };

  const openEdit = async (id: number) => {
    closeForm();
    setEditError("");
    try {
      // the list has no date of birth, so we load the full member
      const m = await membersApi.getById(id);
      setEditForm({
        firstName: m.firstName,
        lastName: m.lastName,
        email: m.email,
        phone: m.phone,
        dateOfBirth: m.dateOfBirth.slice(0, 10),
        status: statusValues[m.status] ?? 0,
      });
      closePanel();
      setEditingId(id);
    } catch {
      setEditError("Could not load the member. Please try again.");
    }
  };

  const handleUpdate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (editingId === null) return;
    setEditError("");
    setEditSaving(true);
    try {
      await membersApi.update(editingId, editForm);
      refreshAll();
      closeEdit();
    } catch {
      setEditError("Failed to save the changes. Check the data and try again.");
    } finally {
      setEditSaving(false);
    }
  };

  if (isLoading) return <div className="text-muted">Loading...</div>;
  if (isError)
    return (
      <div className="text-danger">
        Could not load the members. Please try again later.
      </div>
    );

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-xl font-semibold text-foreground">Members</h1>
        {role === "Admin" && (
          <Button
            onClick={() => {
              closeEdit();
              setShowForm(true);
            }}
          >
            <Plus size={16} /> Add member
          </Button>
        )}
      </div>

      {panel && (
        <MemberPanel
          member={panel}
          isAdmin={role === "Admin"}
          onClose={closePanel}
          onEdit={() => openEdit(panel.id)}
          onRenew={() => navigate("/payments", { state: { member: panel } })}
        />
      )}

      {showForm && (
        <Card className="p-5 mb-6">
          <div className="flex items-center justify-between mb-4">
            <h2 className="font-medium text-foreground">New member</h2>
            <span className="text-xs text-muted">Step {step} of 2</span>
          </div>

          {step === 1 && (
            <form
              onSubmit={(e) => {
                e.preventDefault();
                setStep(2);
              }}
              className="grid grid-cols-1 sm:grid-cols-2 gap-3"
            >
              {memberFields.map(({ key, label, type }) => (
                <Input
                  key={key}
                  type={type}
                  placeholder={label}
                  aria-label={label}
                  required
                  value={form[key]}
                  onChange={(e) => setForm({ ...form, [key]: e.target.value })}
                />
              ))}
              <Input
                type="date"
                aria-label="Date of birth"
                required
                value={form.dateOfBirth}
                onChange={(e) =>
                  setForm({ ...form, dateOfBirth: e.target.value })
                }
              />
              <div className="sm:col-span-2 flex gap-2 justify-end">
                <Button type="button" variant="secondary" onClick={closeForm}>
                  Cancel
                </Button>
                <Button type="submit">Next</Button>
              </div>
            </form>
          )}

          {step === 2 && (
            <form onSubmit={handleSave} className="grid gap-3">
              <p className="text-sm text-muted">
                Plan for{" "}
                <span className="text-foreground font-medium">
                  {form.firstName} {form.lastName}
                </span>
              </p>
              <PlanPicker
                plans={activePlans}
                value={planId}
                onChange={setPlanId}
              />
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <Select
                  aria-label="Payment status"
                  value={payStatus}
                  onChange={(e) => setPayStatus(Number(e.target.value))}
                >
                  <option value={0}>Paid now</option>
                  <option value={1}>Pay later (pending)</option>
                </Select>
                <Input
                  aria-label="Notes"
                  placeholder="Notes"
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                />
              </div>

              {error && (
                <p role="alert" className="text-sm text-danger">
                  {error}
                </p>
              )}

              <div className="flex gap-2 justify-end">
                <Button type="button" variant="secondary" onClick={closeForm}>
                  Cancel
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  disabled={createdId !== null || saving}
                  onClick={() => setStep(1)}
                >
                  Back
                </Button>
                <Button type="submit" disabled={saving}>
                  {saving ? "Saving..." : "Save"}
                </Button>
              </div>
            </form>
          )}
        </Card>
      )}

      {editingId !== null && (
        <Card className="p-5 mb-6">
          <h2 className="font-medium mb-4 text-foreground">Edit member</h2>
          <form
            onSubmit={handleUpdate}
            className="grid grid-cols-1 sm:grid-cols-2 gap-3"
          >
            {memberFields.map(({ key, label, type }) => (
              <Input
                key={key}
                type={type}
                placeholder={label}
                aria-label={label}
                required
                value={editForm[key]}
                onChange={(e) =>
                  setEditForm({ ...editForm, [key]: e.target.value })
                }
              />
            ))}
            <Input
              type="date"
              aria-label="Date of birth"
              required
              value={editForm.dateOfBirth}
              onChange={(e) =>
                setEditForm({ ...editForm, dateOfBirth: e.target.value })
              }
            />
            <Select
              aria-label="Member status"
              value={editForm.status}
              onChange={(e) =>
                setEditForm({ ...editForm, status: Number(e.target.value) })
              }
            >
              <option value={0}>Active</option>
              <option value={1}>Frozen</option>
              <option value={2}>Expired</option>
              <option value={3}>Cancelled</option>
            </Select>

            {editError && (
              <p role="alert" className="text-sm text-danger sm:col-span-2">
                {editError}
              </p>
            )}

            <div className="sm:col-span-2 flex gap-2 justify-end">
              <Button
                type="button"
                variant="secondary"
                onClick={() => {
                  closeEdit();
                  closePanel();
                  setShowForm(true);
                }}
              >
                Cancel
              </Button>
              <Button type="submit" disabled={editSaving}>
                {editSaving ? "Saving..." : "Save changes"}
              </Button>
            </div>
          </form>
        </Card>
      )}

      <div className="relative mb-4 max-w-sm">
        <Search
          size={16}
          className="absolute left-3 top-1/2 -translate-y-1/2 text-muted"
        />
        <Input
          className="pl-9"
          type="search"
          aria-label="Search members"
          placeholder="Search by name (or email with @)"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value);
            setPage(1);
          }}
        />
      </div>

      {editingId === null && editError && (
        <p role="alert" className="text-sm text-danger mb-3">
          {editError}
        </p>
      )}

      <Card className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-surface-2 border-b border-border">
            <tr>
              {headers.map((h) => (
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
            {members.length === 0 && (
              <tr>
                <td
                  colSpan={role === "Admin" ? 6 : 5}
                  className="px-4 py-6 text-center text-muted"
                >
                  No members found.
                </td>
              </tr>
            )}
            {members.map((m: MemberListItem) => (
              <tr key={m.id} className="hover:bg-surface-2">
                <td className="px-4 py-3 font-medium">
                  <button
                    type="button"
                    onClick={() => openPanel(m)}
                    className="text-foreground hover:underline text-left"
                  >
                    {m.firstName} {m.lastName}
                  </button>
                </td>
                <td className="px-4 py-3 text-muted">{m.email}</td>
                <td className="px-4 py-3 text-muted">{m.phone}</td>
                <td className="px-4 py-3">
                  <div className="flex items-center gap-2">
                    <Badge tone={stateTone[m.membershipState]}>
                      {stateLabel[m.membershipState]}
                    </Badge>
                    {m.membershipEndDate && (
                      <span className="text-xs text-muted">
                        {parseUtc(m.membershipEndDate).toLocaleDateString()}
                      </span>
                    )}
                  </div>
                </td>
                <td className="px-4 py-3">
                  <Badge tone={memberStatusTone[m.status] ?? "neutral"}>
                    {m.status}
                  </Badge>
                </td>
                {role === "Admin" && (
                  <td className="px-4 py-3 text-right">
                    <button
                      type="button"
                      aria-label={`Edit ${m.firstName} ${m.lastName}`}
                      onClick={() => openEdit(m.id)}
                      className="p-1 rounded text-muted hover:text-foreground"
                    >
                      <Pencil size={16} />
                    </button>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </Card>

      {data && (
        <div className="flex items-center justify-between mt-4 text-sm text-muted">
          <span>
            {data.totalCount} {data.totalCount === 1 ? "member" : "members"}
          </span>
          <div className="flex items-center gap-2">
            <Button
              variant="secondary"
              disabled={page <= 1}
              onClick={() => setPage(page - 1)}
            >
              Previous
            </Button>
            <span>
              Page {page} of {totalPages}
            </span>
            <Button
              variant="secondary"
              disabled={page >= totalPages}
              onClick={() => setPage(page + 1)}
            >
              Next
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}

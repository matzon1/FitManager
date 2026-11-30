import { useState } from "react";
import {
  keepPreviousData,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { Plus, Search } from "lucide-react";
import Button from "../components/ui/Button";
import Badge, { type Tone } from "../components/ui/Badge";
import Card from "../components/ui/Card";
import { Input } from "../components/ui/Field";
import { membersApi } from "../api/endpoints";
import type { MemberListItem } from "../types";
import { useAuthStore as useAuth } from "../store/authStore";
import { useDebounce } from "../hooks/useDebounce";
import { parseUtc } from "../utils/dates";
import { stateTone, stateLabel } from "../utils/memberships";

const statusToneColor: Record<string, Tone> = {
  Active: "success",
  Frozen: "info",
  Expired: "neutral",
  Cancelled: "danger",
};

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

export function MembersPage() {
  const queryClient = useQueryClient();
  const role = useAuth((s) => s.role);

  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const debounced = useDebounce(search.trim(), 300);
  // One letter finds too many people, so we search from 2 letters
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

  const [showForm, setShowForm] = useState(false);
  const [form, setForm] = useState(emptyForm);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    await membersApi.create(form);
    setShowForm(false);
    setForm(emptyForm);
    queryClient.invalidateQueries({ queryKey: ["members"] });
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
          <Button onClick={() => setShowForm(true)}>
            <Plus size={16} /> Add member
          </Button>
        )}
      </div>

      {showForm && (
        <Card className="p-5 mb-6">
          <h2 className="font-medium mb-4 text-foreground">New member</h2>
          <form
            onSubmit={handleCreate}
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
              <Button
                type="button"
                variant="secondary"
                onClick={() => setShowForm(false)}
              >
                Cancel
              </Button>
              <Button type="submit">Save</Button>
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

      <Card className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-surface-2 border-b border-border">
            <tr>
              {["Name", "Email", "Phone", "Membership", "Status"].map((h) => (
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
                <td colSpan={5} className="px-4 py-6 text-center text-muted">
                  No members found.
                </td>
              </tr>
            )}
            {members.map((m: MemberListItem) => (
              <tr key={m.id} className="hover:bg-surface-2">
                <td className="px-4 py-3 font-medium text-foreground">
                  {m.firstName} {m.lastName}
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
                  <Badge tone={statusToneColor[m.status] ?? "neutral"}>
                    {m.status}
                  </Badge>
                </td>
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

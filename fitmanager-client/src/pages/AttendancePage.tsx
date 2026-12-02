import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { isAxiosError } from "axios";
import { attendanceApi } from "../api/endpoints";
import { parseUtc } from "../utils/dates";
import { stateLabel, stateTone, memberStatusTone } from "../utils/memberships";
import Badge from "../components/ui/Badge";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import MemberSearch from "../components/MemberSearch";
import type { MemberListItem } from "../types";

export function AttendancePage() {
  const {
    data: attendanceLogs,
    isLoading,
    refetch,
  } = useQuery({ queryKey: ["attendance"], queryFn: attendanceApi.getToday });
  const [error, setError] = useState("");
  const [selected, setSelected] = useState<MemberListItem | null>(null);

  if (isLoading) return <div className="text-muted">Loading...</div>;

  const handleCheckOut = async (id: number) => {
    try {
      setError("");
      await attendanceApi.checkOut(id);
      refetch();
    } catch {
      setError("Failed to check out. Please try again.");
    }
  };

  const handleCheckIn = async () => {
    if (!selected) return;
    setError("");
    try {
      await attendanceApi.checkIn(selected.id);
      setSelected(null); // back to the search box for the next person
      refetch();
    } catch (err) {
      if (isAxiosError(err) && err.response?.status === 409) {
        setError(
          typeof err.response.data === "string"
            ? err.response.data
            : "Check-in is not allowed.",
        );
      } else {
        setError("Failed to check in. Please try again.");
      }
    }
  };

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-xl font-semibold text-foreground">Attendance</h1>
      </div>

      <Card className="p-5 mb-6">
        <h2 className="font-medium mb-4 text-foreground">Check in a member</h2>

        {selected ? (
          <div className="flex flex-col sm:flex-row sm:items-center gap-3">
            <div className="flex-1 flex items-center gap-2">
              <span className="font-medium text-foreground">
                {selected.firstName} {selected.lastName}
              </span>
              <Badge tone={stateTone[selected.membershipState]}>
                {stateLabel[selected.membershipState]}
              </Badge>
              {selected.status !== "Active" && (
                <Badge tone={memberStatusTone[selected.status] ?? "neutral"}>
                  {selected.status}
                </Badge>
              )}
            </div>
            <div className="flex gap-2">
              <Button
                variant="secondary"
                onClick={() => {
                  setSelected(null);
                  setError("");
                }}
              >
                Change
              </Button>
              <Button onClick={handleCheckIn}>Check in</Button>
            </div>
          </div>
        ) : (
          <MemberSearch onSelect={setSelected} />
        )}

        {error && (
          <p role="alert" className="text-sm text-danger mt-3">
            {error}
          </p>
        )}
      </Card>

      <Card className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-surface-2 border-b border-border">
            <tr>
              {["Member", "Check-in Time", "Check-out Time"].map((h) => (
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
            {attendanceLogs?.length === 0 && (
              <tr>
                <td colSpan={3} className="px-4 py-6 text-center text-muted">
                  No check-ins yet.
                </td>
              </tr>
            )}
            {attendanceLogs?.map((log) => (
              <tr key={log.id} className="hover:bg-surface-2">
                <td className="px-4 py-3 font-medium text-foreground">
                  {log.memberName}
                </td>
                <td className="px-4 py-3 text-muted">
                  {parseUtc(log.checkInTime).toLocaleString()}
                </td>
                <td className="px-4 py-3 text-muted">
                  {log.checkOutTime ? (
                    parseUtc(log.checkOutTime).toLocaleString()
                  ) : (
                    <Button
                      variant="link"
                      onClick={() => handleCheckOut(log.id)}
                    >
                      Check Out
                    </Button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </Card>
    </div>
  );
}

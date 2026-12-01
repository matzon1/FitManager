import type { Tone } from "../components/ui/Badge";
import type { MemberMembershipStatus } from "../types";

type State = MemberMembershipStatus["state"];

export const stateTone: Record<State, Tone> = {
  New: "info",
  Active: "success",
  ExpiringSoon: "warning",
  Expired: "danger",
};

export const stateLabel: Record<State, string> = {
  New: "No membership",
  Active: "Active",
  ExpiringSoon: "Expiring soon",
  Expired: "Expired",
};

export const memberStatusTone: Record<string, Tone> = {
  Active: "success",
  Frozen: "info",
  Expired: "neutral",
  Cancelled: "danger",
};

export const paymentStatusTone: Record<string, Tone> = {
  Paid: "success",
  Pending: "warning",
  Overdue: "danger",
  Refunded: "neutral",
};
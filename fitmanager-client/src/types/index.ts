export type MemberStatus = 'Active' | 'Frozen' | 'Expired' | 'Cancelled';
export type PaymentStatus = 'Paid' | 'Pending' | 'Overdue' | 'Refunded';
export type MembershipStatus = 'Active' | 'Expired' | 'Cancelled';
export type UserRole = 'Admin' | 'Staff';
export type MembershipState = 'New' | 'Active' | 'ExpiringSoon' | 'Expired';

export interface Member {
  id: number;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  dateOfBirth: string;
  joinDate: string;
  status: MemberStatus;
}

export interface MembershipPlan {
  id: number;
  name: string;
  description: string;
  price: number;
  durationMonths: number;
  isActive: boolean;
}

export interface AuthUser {
  username: string;
  role: UserRole;
}


export interface MemberMembershipStatus {
  state: MembershipState;
  endDate: string | null;
  lastPlanId: number | null;
  lastPlanName: string | null;
}

export interface MemberPayment {
  id: number;
  amount: number;
  paymentDate: string;
  status: PaymentStatus;
  notes: string;
  planName: string | null;
  periodStart: string | null;
  periodEnd: string | null;
}

export interface Payment {
  id: number;
  memberId: number;
  memberName: string;
  amount: number;
  paymentDate: string;
  status: PaymentStatus;
  notes: string;
  planName: string | null;
}

export interface AttendanceLog {
  id: number;
  memberId: number;
  memberName: string;
  checkInTime: string;
  checkOutTime?: string;
}

export interface DashboardStats {
  totalActiveMembers: number;
  revenueThisMonth: number;
  checkInsToday: number;
  expiringSoon: number;
  recentCheckIns: AttendanceLog[];
}

export interface LoginResponse {
  token: string;
  username: string;
  role: UserRole;
}

export interface MemberListItem {
  id: number;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  joinDate: string;
  status: MemberStatus;
  membershipState: MembershipState;
  membershipEndDate: string | null;
  membershipPlanName: string | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

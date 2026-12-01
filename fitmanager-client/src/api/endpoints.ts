import api from './client';
import type { Member, MembershipPlan, MemberPayment, Payment, AttendanceLog, DashboardStats, LoginResponse, MemberMembershipStatus, MemberListItem, PagedResult } from '../types';

export const authApi = {
  login: (username: string, password: string) =>
    api.post<LoginResponse>('/auth/login', { username, password }).then(r => r.data),
};


export const membersApi = {
   getPage: (search: string, page: number) =>
    api
      .get<PagedResult<MemberListItem>>('/members', {
        params: { search: search || undefined, page },
      })
      .then(r => r.data),
  getById: (id: number) => api.get<Member>(`/members/${id}`).then(r => r.data),
  create: (data: Omit<Member, 'id' | 'joinDate' | 'status'>) =>
    api.post<Member>('/members', data).then(r => r.data),
    update: (
    id: number,
    data: {
      firstName: string;
      lastName: string;
      email: string;
      phone: string;
      dateOfBirth: string;
      status: number;
    },
  ) => api.put(`/members/${id}`, data),
  delete: (id: number) => api.delete(`/members/${id}`),
  getMembershipStatus: (id: number) => 
    api.get<MemberMembershipStatus>(`/members/${id}/membership-status`).then(r => r.data),
    getPayments: (id: number) =>
    api.get<MemberPayment[]>(`/members/${id}/payments`).then(r => r.data),
};



export const plansApi = {
  getAll: () => api.get<MembershipPlan[]>('/membershipplans').then(r => r.data),
  create: (data: Omit<MembershipPlan, 'id' | 'isActive'>) =>
    api.post<MembershipPlan>('/membershipplans', data).then(r => r.data),
  delete: (id: number) => api.delete(`/membershipplans/${id}`),
};

export const paymentsApi = {
    getPage: (page: number) =>
    api.get<PagedResult<Payment>>('/payments', { params: { page } }).then(r => r.data),
  create: (data: { memberId: number; membershipPlanId: number; status: number; notes: string }) =>
    api.post<Payment>('/payments', data).then(r => r.data),
};

export const attendanceApi = {
  getToday: () => api.get<AttendanceLog[]>('/attendance').then(r => r.data),
  checkIn: (memberId: number) => api.post(`/attendance/checkin/${memberId}`),
  checkOut: (logId: number) => api.put(`/attendance/checkout/${logId}`),
};

export const dashboardApi = {
  getStats: () => api.get<DashboardStats>('/dashboard').then(r => r.data),
};

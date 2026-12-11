import { create } from 'zustand';
import type { UserRole } from '../types';
import { authApi } from '../api/endpoints';

interface AuthState {
  username: string | null;
  role: UserRole | null;
  isAuthenticated: boolean;
  isChecking: boolean;
  login: (username: string, role: UserRole) => void;
  logout: () => Promise<void>;
  checkSession: () => Promise<void>;
}


export const useAuthStore = create<AuthState>((set) => ({
  username: null,
  role: null,
  isAuthenticated: false,
  isChecking: true,

  login: (username, role) =>
    set({ username, role, isAuthenticated: true }),

  logout: async () => {
    await authApi.logout().catch(() => {});
    set({ username: null, role: null, isAuthenticated: false });
  },

  checkSession: async () => {
    try {
      const user = await authApi.me();
      set({ username: user.username, role: user.role, isAuthenticated: true });
    } catch {
      set({ username: null, role: null, isAuthenticated: false });
    } finally {
      set({ isChecking: false });
    }
  },
}));
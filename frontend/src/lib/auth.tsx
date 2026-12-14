"use client";

// Keeps track of who is signed in and gives every component access to it with useAuth().

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import { api, refreshSession, setAccessToken, setSessionExpiredHandler } from "./api";
import type { Permission } from "./permissions";
import type { AuthResponse, CurrentUser } from "./types";

type AuthStatus = "loading" | "signed-in" | "signed-out";

interface AuthContextValue {
  user: CurrentUser | null;
  status: AuthStatus;
  login: (email: string, password: string) => Promise<CurrentUser>;
  register: (fullName: string, email: string, password: string) => Promise<CurrentUser>;
  logout: () => Promise<void>;
  updateUser: (user: CurrentUser) => void;
  can: (permission: Permission) => boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [status, setStatus] = useState<AuthStatus>("loading");

  const signIn = useCallback((session: AuthResponse) => {
    setAccessToken(session.accessToken);
    setUser(session.user);
    setStatus("signed-in");
    return session.user;
  }, []);

  const signOut = useCallback(() => {
    setAccessToken(null);
    setUser(null);
    setStatus("signed-out");
  }, []);

  // On page load: the access token is only kept in memory, so try to get a new one from the refresh cookie.
  useEffect(() => {
    setSessionExpiredHandler(signOut);
    refreshSession().then((session) => (session ? signIn(session) : signOut()));
  }, [signIn, signOut]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      status,
      login: async (email, password) => signIn(await api.post<AuthResponse>("/auth/login", { email, password })),
      register: async (fullName, email, password) =>
        signIn(await api.post<AuthResponse>("/auth/register", { fullName, email, password })),
      logout: async () => {
        await api.post("/auth/logout").catch(() => undefined);
        signOut();
      },
      updateUser: setUser,
      can: (permission) => user?.permissions.includes(permission) ?? false,
    }),
    [user, status, signIn, signOut],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside <AuthProvider>.");
  return context;
}

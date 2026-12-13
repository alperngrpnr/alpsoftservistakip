import React, { createContext, useContext, useEffect, useState } from 'react';
import { Alert } from 'react-native';
import * as api from '../services/api';
import { initLang } from '../services/i18n';
import * as storage from '../services/storage';
import { BranchDto, SavedAccount, UserSession } from '../types/api';

interface AuthContextValue {
  session: UserSession | null;
  savedAccounts: SavedAccount[];
  initializing: boolean;
  initStatus: string;
  pendingBranches: BranchDto[] | null;
  branchVersion: number;
  hasPermission: (permKey: string) => boolean;
  signIn: (
    email: string,
    password: string,
    forceLogin?: boolean,
    rememberMe?: boolean
  ) => Promise<{ ok: boolean; error: string }>;
  signInWithSavedAccount: (
    email: string,
    forceLogin?: boolean
  ) => Promise<{ ok: boolean; error: string }>;
  signInDemo: (
    name: string,
    phone: string
  ) => Promise<{ ok: boolean; error: string }>;
  confirmLoginBranch: (branchId: number, branchName: string) => Promise<void>;
  cancelLoginBranch: () => Promise<void>;
  switchBranch: (branchId: number, branchName: string) => Promise<void>;
  unlockStockLicense: (licenseKey: string) => Promise<{ ok: boolean; error: string }>;
  signOut: () => Promise<void>;
  deleteSavedAccount: (email: string) => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [session, setSession] = useState<UserSession | null>(null);
  const [savedAccounts, setSavedAccounts] = useState<SavedAccount[]>([]);
  const [initializing, setInitializing] = useState(true);
  const [initStatus, setInitStatus] = useState('Sunucu ve oturum doğrulanıyor...');
  const [pendingSession, setPendingSession] = useState<UserSession | null>(null);
  const [pendingBranches, setPendingBranches] = useState<BranchDto[] | null>(null);
  const [branchVersion, setBranchVersion] = useState(0);

  useEffect(() => {
    (async () => {
      await initLang();
      setInitStatus('Kayıtlı hesaplar yükleniyor...');
      const [accounts, stored] = await Promise.all([
        storage.loadSavedAccounts(),
        storage.loadSession(),
      ]);
      setSavedAccounts(accounts);

      if (stored?.token) {
        setInitStatus('Oturum ve bağlantı kontrol ediliyor...');
        const valid = await api.sessionCheck(stored.token);
        if (valid) {
          api.setApiAuth(stored.token, stored.activeBranchId ?? 0);
          setSession(stored);
        } else {
          await storage.clearSession();
        }
      }
      setInitializing(false);
    })();
  }, []);

  // 10 saniyelik kalp atışı / tekil oturum kontrolü
  useEffect(() => {
    if (!session?.token) return;
    const timer = setInterval(async () => {
      const ok = await api.sessionCheck(session.token);
      if (!ok) {
        clearInterval(timer);
        api.setApiAuth('', 0);
        await storage.clearSession();
        setSession(null);
        Alert.alert(
          'Oturum Sonlandırıldı',
          'Hesabınıza başka bir cihazdan giriş yapıldığı veya oturum süresi dolduğu için çıkış yapıldı.'
        );
      }
    }, 10000);
    return () => clearInterval(timer);
  }, [session?.token]);

  const hasPermission = (permKey: string): boolean => {
    if (!session) return false;
    const role = (session.role || '').toLowerCase();
    if (role.includes('admin') || role.includes('patron') || role === 'demo') {
      return true;
    }
    const raw = (session.permissions || '').trim();
    if (!raw) return true;
    return raw
      .split(',')
      .map((x) => x.trim().toLowerCase())
      .includes(permKey.toLowerCase());
  };

  const applyLogin = async (
    newSession: UserSession,
    password?: string,
    rememberMe = true
  ): Promise<void> => {
    api.setApiAuth(newSession.token, newSession.activeBranchId);

    if (rememberMe && password) {
      await storage.saveAccountCredentials(
        {
          email: newSession.email,
          fullName: newSession.fullName,
          companyName: newSession.companyName,
          role: newSession.role,
          lastUsedIso: new Date().toISOString(),
        },
        password
      );
      setSavedAccounts(await storage.loadSavedAccounts());
    }

    const branchRes = await api.getBranches();
    if (branchRes.ok && branchRes.data.length > 1) {
      setPendingSession(newSession);
      setPendingBranches(branchRes.data);
      return;
    }

    const single = branchRes.ok && branchRes.data.length === 1 ? branchRes.data[0] : null;
    const finalized: UserSession = single
      ? { ...newSession, activeBranchId: single.branchId, activeBranchName: single.branchName }
      : newSession;
    api.setApiAuth(finalized.token, finalized.activeBranchId);
    await storage.saveSession(finalized);
    setSession(finalized);
  };

  const confirmLoginBranch = async (branchId: number, branchName: string) => {
    if (!pendingSession) return;
    const finalized: UserSession = {
      ...pendingSession,
      activeBranchId: branchId,
      activeBranchName: branchName,
    };
    api.setApiAuth(finalized.token, branchId);
    await storage.saveSession(finalized);
    setPendingSession(null);
    setPendingBranches(null);
    setBranchVersion((v) => v + 1);
    setSession(finalized);
  };

  const cancelLoginBranch = async () => {
    await api.logoutServer();
    api.setApiAuth('', 0);
    setPendingSession(null);
    setPendingBranches(null);
  };

  const signIn = async (
    email: string,
    password: string,
    forceLogin = false,
    rememberMe = true
  ): Promise<{ ok: boolean; error: string }> => {
    const res = await api.login(email, password, forceLogin);
    if (!res.ok || !res.session) {
      return { ok: false, error: res.error };
    }
    await applyLogin(res.session, password, rememberMe);
    return { ok: true, error: '' };
  };

  const signInWithSavedAccount = async (
    email: string,
    forceLogin = false
  ): Promise<{ ok: boolean; error: string }> => {
    const password = await storage.getSavedPassword(email);
    if (!password) {
      return {
        ok: false,
        error: 'Kayıtlı şifre bulunamadı. Lütfen şifre ile giriş yapın.',
      };
    }
    return signIn(email, password, forceLogin, true);
  };

  const signInDemo = async (
    name: string,
    phone: string
  ): Promise<{ ok: boolean; error: string }> => {
    const res = await api.demoLogin(name, phone);
    if (!res.ok || !res.session) {
      return { ok: false, error: res.error || 'Demo oturumu açılamadı.' };
    }
    await applyLogin(res.session, undefined, false);
    return { ok: true, error: '' };
  };

  const switchBranch = async (
    branchId: number,
    branchName: string
  ): Promise<void> => {
    if (!session) return;
    const updated: UserSession = {
      ...session,
      activeBranchId: branchId,
      activeBranchName: branchName,
    };
    api.setApiAuth(updated.token, branchId);
    await storage.saveSession(updated);
    setBranchVersion((v) => v + 1);
    setSession(updated);
  };

  const unlockStockLicense = async (
    licenseKey: string
  ): Promise<{ ok: boolean; error: string }> => {
    const res = await api.activateStockLicense(licenseKey);
    if (res.ok && session) {
      const updated = { ...session, hasStokTakibi: true };
      await storage.saveSession(updated);
      setSession(updated);
    }
    return res;
  };

  const signOut = async (): Promise<void> => {
    await api.logoutServer();
    api.setApiAuth('', 0);
    await storage.clearSession();
    setSession(null);
  };

  const deleteSavedAccount = async (email: string): Promise<void> => {
    await storage.removeSavedAccount(email);
    setSavedAccounts(await storage.loadSavedAccounts());
  };

  return (
    <AuthContext.Provider
      value={{
        session,
        savedAccounts,
        initializing,
        initStatus,
        pendingBranches,
        branchVersion,
        hasPermission,
        signIn,
        signInWithSavedAccount,
        signInDemo,
        confirmLoginBranch,
        cancelLoginBranch,
        switchBranch,
        unlockStockLicense,
        signOut,
        deleteSavedAccount,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}

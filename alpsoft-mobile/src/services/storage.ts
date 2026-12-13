import AsyncStorage from '@react-native-async-storage/async-storage';
import * as SecureStore from 'expo-secure-store';
import { SavedAccount, UserSession } from '../types/api';

const SESSION_KEY = 'alpsoft_session_v1';
const SAVED_ACCOUNTS_KEY = 'alpsoft_saved_accounts_v1';
const CRED_PREFIX = 'alpsoft_cred_';

function sanitizeKey(email: string): string {
  return CRED_PREFIX + email.trim().toLowerCase().replace(/[^a-z0-9._-]/g, '_');
}

export async function saveSession(session: UserSession): Promise<void> {
  await SecureStore.setItemAsync(SESSION_KEY, JSON.stringify(session));
}

export async function loadSession(): Promise<UserSession | null> {
  try {
    const raw = await SecureStore.getItemAsync(SESSION_KEY);
    if (!raw) return null;
    return JSON.parse(raw) as UserSession;
  } catch {
    return null;
  }
}

export async function clearSession(): Promise<void> {
  try {
    await SecureStore.deleteItemAsync(SESSION_KEY);
  } catch {
    // ignore
  }
}

export async function saveAccountCredentials(
  account: SavedAccount,
  password: string
): Promise<void> {
  try {
    await SecureStore.setItemAsync(sanitizeKey(account.email), password);
    const list = await loadSavedAccounts();
    const filtered = list.filter(
      (x) => x.email.toLowerCase() !== account.email.toLowerCase()
    );
    const updated = [account, ...filtered].slice(0, 5);
    await AsyncStorage.setItem(SAVED_ACCOUNTS_KEY, JSON.stringify(updated));
  } catch {
    // ignore
  }
}

export async function loadSavedAccounts(): Promise<SavedAccount[]> {
  try {
    const raw = await AsyncStorage.getItem(SAVED_ACCOUNTS_KEY);
    if (!raw) return [];
    return JSON.parse(raw) as SavedAccount[];
  } catch {
    return [];
  }
}

export async function getSavedPassword(email: string): Promise<string | null> {
  try {
    return await SecureStore.getItemAsync(sanitizeKey(email));
  } catch {
    return null;
  }
}

export async function removeSavedAccount(email: string): Promise<void> {
  try {
    await SecureStore.deleteItemAsync(sanitizeKey(email));
    const list = await loadSavedAccounts();
    const updated = list.filter(
      (x) => x.email.toLowerCase() !== email.toLowerCase()
    );
    await AsyncStorage.setItem(SAVED_ACCOUNTS_KEY, JSON.stringify(updated));
  } catch {
    // ignore
  }
}

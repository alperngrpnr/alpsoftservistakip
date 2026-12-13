import AsyncStorage from '@react-native-async-storage/async-storage';
import { useEffect, useState } from 'react';

export type AppLang = 'tr' | 'en' | 'de' | 'sq' | 'pl';

const LANG_KEY = 'alpsoft_lang_v1';

export const LANG_LABELS: { key: AppLang; label: string }[] = [
  { key: 'tr', label: 'TR' },
  { key: 'en', label: 'EN' },
  { key: 'de', label: 'DE' },
  { key: 'sq', label: 'SQ' },
  { key: 'pl', label: 'PL' },
];

const DICT: Record<AppLang, Record<string, string>> = {
  tr: {
    panel: 'Panel',
    servisler: 'Servisler',
    kasa: 'Kasa',
    stok: 'Stok',
    yonetim: 'Yönetim',
    girisYap: 'Giriş Yap',
    oturumAc: 'OTURUM AÇ',
    epostaPlaceholder: 'E-posta veya Kullanıcı Adı',
    sifrePlaceholder: 'Şifre',
    beniHatirla: 'Beni Hatırla',
    sifremiUnuttum: 'Şifremi Unuttum',
    kayitOl: 'Yeni Firma / Kayıt Ol',
    demoDene: 'Demo Sürümü Dene',
    kayitliHesaplar: 'KAYITLI HESAPLAR',
    kayitliKullanicilar: 'Kayıtlı Kullanıcılar',
    kullaniciEkle: '+ Kullanıcı Ekle',
    cikisYap: 'Çıkış Yap',
    bekleyen: 'Bekleyen',
    islemde: 'İşlemde',
    bugunBiten: 'Bugün Biten',
    toplamKayit: 'Toplam Kayıt',
    hizliErisim: 'HIZLI ERİŞİM & MODÜLLER',
    yeniServis: 'Yeni Servis',
    kasaTakibi: 'Kasa Takibi',
    stokSatis: 'Stok & Satış',
    hizliSatis: 'Hızlı Satış',
    satisGecmisi: 'Satış Geçmişi',
    toptanciYonetimi: 'Toptancılar',
    veresiyeDefteri: 'Veresiye Defteri',
    kismiOdemeler: 'Kısmi Ödemeler',
    aylikMuhasebe: 'Aylık Muhasebe',
    disServis: 'Dış Servis',
    randevular: 'Randevular',
    telefonEnvanteri: 'Telefon Envanteri',
    subeYonetimi: 'Şube Yönetimi',
    dovizHesaplayici: 'Döviz Hesaplayıcı',
    topluSms: 'Toplu SMS',
    kategoriMarka: 'Kategori & Marka',
    personelYonetimi: 'Personel Yönetimi',
    ayarlar: 'Ayarlar',
    cariYonetim: 'Cari & Yönetim',
    tumSubeler: 'Tüm Şubeler',
  },
  en: {
    panel: 'Dashboard',
    servisler: 'Services',
    kasa: 'Cash',
    stok: 'Stock',
    yonetim: 'Manage',
    girisYap: 'Sign In',
    oturumAc: 'SIGN IN',
    epostaPlaceholder: 'Email or Username',
    sifrePlaceholder: 'Password',
    beniHatirla: 'Remember Me',
    sifremiUnuttum: 'Forgot Password',
    kayitOl: 'New Company / Register',
    demoDene: 'Try Demo',
    kayitliHesaplar: 'SAVED ACCOUNTS',
    kayitliKullanicilar: 'Saved Accounts',
    kullaniciEkle: '+ Add Account',
    cikisYap: 'Sign Out',
    bekleyen: 'Pending',
    islemde: 'In Progress',
    bugunBiten: 'Done Today',
    toplamKayit: 'Total Records',
    hizliErisim: 'QUICK ACCESS & MODULES',
    yeniServis: 'New Service',
    kasaTakibi: 'Cash Register',
    stokSatis: 'Stock & Sales',
    hizliSatis: 'Quick Sale',
    satisGecmisi: 'Sales History',
    toptanciYonetimi: 'Wholesalers',
    veresiyeDefteri: 'Credit Ledger',
    kismiOdemeler: 'Partial Payments',
    aylikMuhasebe: 'Monthly Accounting',
    disServis: 'External Service',
    randevular: 'Appointments',
    telefonEnvanteri: 'Phone Inventory',
    subeYonetimi: 'Branches',
    dovizHesaplayici: 'Currency Converter',
    topluSms: 'Bulk SMS',
    kategoriMarka: 'Category & Brand',
    personelYonetimi: 'Staff Management',
    ayarlar: 'Settings',
    cariYonetim: 'Accounts & Manage',
    tumSubeler: 'All Branches',
  },
  de: {
    panel: 'Übersicht',
    servisler: 'Service',
    kasa: 'Kasse',
    stok: 'Lager',
    yonetim: 'Verwaltung',
    girisYap: 'Anmelden',
    oturumAc: 'ANMELDEN',
    epostaPlaceholder: 'E-Mail oder Benutzername',
    sifrePlaceholder: 'Passwort',
    beniHatirla: 'Angemeldet bleiben',
    sifremiUnuttum: 'Passwort vergessen',
    kayitOl: 'Neue Firma / Registrieren',
    demoDene: 'Demo testen',
    kayitliHesaplar: 'GESPEICHERTE KONTEN',
    kayitliKullanicilar: 'Gespeicherte Konten',
    kullaniciEkle: '+ Konto hinzufügen',
    cikisYap: 'Abmelden',
    bekleyen: 'Wartend',
    islemde: 'In Arbeit',
    bugunBiten: 'Heute erledigt',
    toplamKayit: 'Gesamt',
    hizliErisim: 'SCHNELLZUGRIFF & MODULE',
    yeniServis: 'Neuer Service',
    kasaTakibi: 'Kassenbuch',
    stokSatis: 'Lager & Verkauf',
    hizliSatis: 'Schnellverkauf',
    satisGecmisi: 'Verkaufshistorie',
    toptanciYonetimi: 'Großhändler',
    veresiyeDefteri: 'Schuldenbuch',
    kismiOdemeler: 'Teilzahlungen',
    aylikMuhasebe: 'Monatsbuchhaltung',
    disServis: 'Fremdservice',
    randevular: 'Termine',
    telefonEnvanteri: 'Telefonbestand',
    subeYonetimi: 'Filialen',
    dovizHesaplayici: 'Währungsrechner',
    topluSms: 'Massen-SMS',
    kategoriMarka: 'Kategorie & Marke',
    personelYonetimi: 'Personal',
    ayarlar: 'Einstellungen',
    cariYonetim: 'Konten & Verwaltung',
    tumSubeler: 'Alle Filialen',
  },
  sq: {
    panel: 'Paneli',
    servisler: 'Shërbimet',
    kasa: 'Arka',
    stok: 'Stoku',
    yonetim: 'Menaxhimi',
    girisYap: 'Hyr',
    oturumAc: 'HYRJE',
    epostaPlaceholder: 'Email ose Përdoruesi',
    sifrePlaceholder: 'Fjalëkalimi',
    beniHatirla: 'Më mbaj mend',
    sifremiUnuttum: 'Harrova fjalëkalimin',
    kayitOl: 'Kompani e Re / Regjistrohu',
    demoDene: 'Provo Demon',
    kayitliHesaplar: 'LLOGARITË E RUAJTURA',
    kayitliKullanicilar: 'Llogaritë e ruajtura',
    kullaniciEkle: '+ Shto Llogari',
    cikisYap: 'Dil',
    bekleyen: 'Në pritje',
    islemde: 'Në proces',
    bugunBiten: 'Përfunduar sot',
    toplamKayit: 'Totali',
    hizliErisim: 'AKSES I SHPEJTË & MODULËT',
    yeniServis: 'Shërbim i Ri',
    kasaTakibi: 'Arka',
    stokSatis: 'Stoku & Shitje',
    hizliSatis: 'Shitje e Shpejtë',
    satisGecmisi: 'Historia e Shitjeve',
    toptanciYonetimi: 'Furnitorët',
    veresiyeDefteri: 'Libri i Borxheve',
    kismiOdemeler: 'Pagesa të Pjesshme',
    aylikMuhasebe: 'Kontabiliteti Mujor',
    disServis: 'Shërbim i Jashtëm',
    randevular: 'Takimet',
    telefonEnvanteri: 'Inventari i Telefonave',
    subeYonetimi: 'Degët',
    dovizHesaplayici: 'Konvertuesi i Valutës',
    topluSms: 'SMS Masive',
    kategoriMarka: 'Kategori & Marka',
    personelYonetimi: 'Personeli',
    ayarlar: 'Cilësimet',
    cariYonetim: 'Klientët & Menaxhimi',
    tumSubeler: 'Të gjitha degët',
  },
  pl: {
    panel: 'Panel',
    servisler: 'Serwis',
    kasa: 'Kasa',
    stok: 'Magazyn',
    yonetim: 'Zarządzanie',
    girisYap: 'Zaloguj się',
    oturumAc: 'LOGOWANIE',
    epostaPlaceholder: 'E-mail lub nazwa użytkownika',
    sifrePlaceholder: 'Hasło',
    beniHatirla: 'Zapamiętaj mnie',
    sifremiUnuttum: 'Zapomniałem hasła',
    kayitOl: 'Nowa firma / Rejestracja',
    demoDene: 'Wypróbuj Demo',
    kayitliHesaplar: 'ZAPISANE KONTA',
    kayitliKullanicilar: 'Zapisane konta',
    kullaniciEkle: '+ Dodaj konto',
    cikisYap: 'Wyloguj',
    bekleyen: 'Oczekujące',
    islemde: 'W trakcie',
    bugunBiten: 'Dzisiaj zakończone',
    toplamKayit: 'Łącznie',
    hizliErisim: 'SZYBKI DOSTĘP I MODUŁY',
    yeniServis: 'Nowy serwis',
    kasaTakibi: 'Kasa',
    stokSatis: 'Magazyn i sprzedaż',
    hizliSatis: 'Szybka sprzedaż',
    satisGecmisi: 'Historia sprzedaży',
    toptanciYonetimi: 'Hurtownicy',
    veresiyeDefteri: 'Księga długów',
    kismiOdemeler: 'Płatności częściowe',
    aylikMuhasebe: 'Księgowość miesięczna',
    disServis: 'Serwis zewnętrzny',
    randevular: 'Wizyty',
    telefonEnvanteri: 'Magazyn telefonów',
    subeYonetimi: 'Oddziały',
    dovizHesaplayici: 'Kalkulator walut',
    topluSms: 'Masowy SMS',
    kategoriMarka: 'Kategorie i marki',
    personelYonetimi: 'Personel',
    ayarlar: 'Ustawienia',
    cariYonetim: 'Kontrahenci',
    tumSubeler: 'Wszystkie oddziały',
  },
};

let currentLang: AppLang = 'tr';
const listeners = new Set<() => void>();

export async function initLang(): Promise<AppLang> {
  try {
    const saved = await AsyncStorage.getItem(LANG_KEY);
    if (saved && saved in DICT) {
      currentLang = saved as AppLang;
      listeners.forEach((cb) => cb());
    }
  } catch {
    // ignore
  }
  return currentLang;
}

export function getLang(): AppLang {
  return currentLang;
}

export function setLang(lang: AppLang): void {
  currentLang = lang;
  AsyncStorage.setItem(LANG_KEY, lang).catch(() => {});
  listeners.forEach((cb) => cb());
}

export function subscribeLang(cb: () => void): () => void {
  listeners.add(cb);
  return () => {
    listeners.delete(cb);
  };
}

export function t(key: string): string {
  return DICT[currentLang][key] ?? DICT.tr[key] ?? key;
}

export function useI18n() {
  const [lang, setLocalLang] = useState<AppLang>(currentLang);
  useEffect(() => {
    return subscribeLang(() => setLocalLang(currentLang));
  }, []);
  return { lang, t, setLang };
}

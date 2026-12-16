import {
  AylikMuhasebeOzetDto,
  BranchDto,
  BranchSummaryDto,
  CariHareketDto,
  CariListeDto,
  DashboardOzet,
  DisServisDto,
  KasaHareketDto,
  KasaOzetDto,
  KategoriDto,
  KayitliCihazDto,
  MarkaDto,
  RandevuAyarDto,
  RandevuDto,
  SatisKalem,
  SatisListeDto,
  ServisParcaItem,
  StokMalAlimKayitDto,
  StokUrunDto,
  TelefonEnvanterDto,
  ToptanciDetayDto,
  ToptanciListeDto,
  UserSession,
  VeresiyeDebtDto,
  VeresiyeOzetDto,
  WorkerDto,
} from '../types/api';

export const BASE_URL = 'https://alpsoftservistakip.com/api';

type AnyRecord = Record<string, unknown>;

function pick<T>(obj: AnyRecord, camel: string, pascal: string, fallback: T): T {
  if (obj[camel] !== undefined && obj[camel] !== null) return obj[camel] as T;
  if (obj[pascal] !== undefined && obj[pascal] !== null) return obj[pascal] as T;
  return fallback;
}

function pickNum(obj: AnyRecord, camel: string, pascal: string, fallback = 0): number {
  const val = pick<unknown>(obj, camel, pascal, fallback);
  const num = Number(val);
  return Number.isFinite(num) ? num : fallback;
}

function pickStr(obj: AnyRecord, camel: string, pascal: string, fallback = ''): string {
  const val = pick<unknown>(obj, camel, pascal, fallback);
  return val == null ? fallback : String(val);
}

function pickBool(obj: AnyRecord, camel: string, pascal: string, fallback = false): boolean {
  const val = pick<unknown>(obj, camel, pascal, fallback);
  return Boolean(val);
}

let currentToken = '';
let currentBranchId = 0;

export function setApiAuth(token: string, branchId: number): void {
  currentToken = token;
  currentBranchId = branchId;
}

async function request<T>(
  method: 'GET' | 'POST' | 'PUT' | 'DELETE',
  endpoint: string,
  body?: unknown,
  options?: { includeBranch?: boolean; overrideToken?: string }
): Promise<{ ok: boolean; data: T | null; error: string; status: number }> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 30000);

  try {
    const headers: Record<string, string> = {
      Accept: 'application/json',
    };
    if (body !== undefined) {
      headers['Content-Type'] = 'application/json';
    }
    const token = options?.overrideToken ?? currentToken;
    if (token) {
      headers.Authorization = `Bearer ${token}`;
    }
    if (options?.includeBranch !== false && currentBranchId > 0) {
      headers['X-Branch-Id'] = String(currentBranchId);
    }

    const res = await fetch(`${BASE_URL}/${endpoint.replace(/^\/+/, '')}`, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
      signal: controller.signal,
    });

    const text = await res.text();
    if (res.ok) {
      if (!text) return { ok: true, data: null, error: '', status: res.status };
      try {
        return { ok: true, data: JSON.parse(text) as T, error: '', status: res.status };
      } catch {
        return { ok: true, data: text as unknown as T, error: '', status: res.status };
      }
    }

    const trimmed = text.trim().replace(/^"|"$/g, '');
    const isAuthEndpoint =
      endpoint.toLowerCase().startsWith('auth/login') ||
      endpoint.toLowerCase().startsWith('auth/demo-login');

    let parsedMsg = trimmed;
    if (trimmed.startsWith('{')) {
      try {
        const obj = JSON.parse(trimmed) as Record<string, unknown>;
        const m = obj.message || obj.Message || obj.error || obj.Error || obj.title;
        if (typeof m === 'string' && m.trim()) parsedMsg = m.trim();
      } catch {
        // ignore JSON parse errors
      }
    }

    if ((res.status === 401 || trimmed.toUpperCase() === 'SESSION_EXPIRED') && !isAuthEndpoint) {
      return {
        ok: false,
        data: null,
        error:
          'Oturum süresi dolmuş veya başka bir cihazda açılmış (401). Lütfen tekrar giriş yapın.',
        status: res.status,
      };
    }

    if (res.status === 401 && isAuthEndpoint) {
      return {
        ok: false,
        data: null,
        error: parsedMsg || 'E-posta/kullanıcı adı veya şifre hatalı (401).',
        status: res.status,
      };
    }

    return {
      ok: false,
      data: null,
      error: parsedMsg || `İşlem başarısız (${res.status})`,
      status: res.status,
    };
  } catch (err: unknown) {
    if (err instanceof Error && err.name === 'AbortError') {
      return {
        ok: false,
        data: null,
        error: 'İstek zaman aşımına uğradı. Lütfen tekrar deneyin.',
        status: 0,
      };
    }
    return {
      ok: false,
      data: null,
      error: 'Sunucuya ulaşılamıyor. İnternet bağlantınızı kontrol edin.',
      status: 0,
    };
  } finally {
    clearTimeout(timer);
  }
}

export async function login(
  email: string,
  password: string,
  forceLogin = false
): Promise<{ ok: boolean; session: UserSession | null; error: string }> {
  const res = await request<AnyRecord>(
    'POST',
    'Auth/login',
    {
      Email: email.trim(),
      Username: email.trim(),
      Password: password,
      ForceLogin: forceLogin,
      DeviceType: 'Mobile',
    },
    { includeBranch: false, overrideToken: '' }
  );

  if (!res.ok || !res.data) {
    return { ok: false, session: null, error: res.error };
  }

  const d = res.data;
  const session: UserSession = {
    token: pickStr(d, 'token', 'Token'),
    fullName: pickStr(d, 'fullName', 'FullName'),
    role: pickStr(d, 'role', 'Role'),
    userId: pickNum(d, 'userId', 'UserId'),
    companyId: pickNum(d, 'companyId', 'CompanyId'),
    companyName: pickStr(d, 'companyName', 'CompanyName'),
    email: pickStr(d, 'email', 'Email') || email.trim(),
    hasStokTakibi: pickBool(d, 'hasStokTakibi', 'HasStokTakibi', true),
    permissions: pickStr(d, 'permissions', 'Permissions'),
    maxUsers: pickNum(d, 'maxUsers', 'MaxUsers', 5),
    maxBranches: pickNum(d, 'maxBranches', 'MaxBranches', 3),
    activeBranchId: 0,
    activeBranchName: 'Tüm Şubeler',
  };

  return { ok: true, session, error: '' };
}

export async function sessionCheck(token: string): Promise<boolean> {
  if (!token) return false;
  const res = await request<unknown>('GET', 'Auth/session-check', undefined, {
    includeBranch: false,
    overrideToken: token,
  });
  return res.ok;
}

export async function logoutServer(): Promise<void> {
  if (!currentToken) return;
  await request<unknown>('POST', 'Auth/cikis-yap', {}, { includeBranch: false });
}

export async function getBranches(): Promise<{
  ok: boolean;
  data: BranchDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Branch');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((b) => ({
      branchId: pickNum(b, 'branchId', 'BranchId'),
      branchName: pickStr(b, 'branchName', 'BranchName'),
      isMerkez: pickBool(b, 'isMerkez', 'IsMerkez'),
      isActive: pickBool(b, 'isActive', 'IsActive', true),
    })),
  };
}

function mapServisRow(s: AnyRecord): KayitliCihazDto {
  const rawParcalar = pick<AnyRecord[]>(s, 'parcalar', 'Parcalar', []);
  const parcalar: ServisParcaItem[] = Array.isArray(rawParcalar)
    ? rawParcalar.map((p) => ({
        toptanciID: pickNum(p, 'toptanciID', 'ToptanciID'),
        toptanciAdi: pickStr(p, 'toptanciAdi', 'ToptanciAdi'),
        parcaAdi: pickStr(p, 'parcaAdi', 'ParcaAdi'),
        adet: Math.max(1, pickNum(p, 'adet', 'Adet', 1)),
        birimFiyati: pickNum(p, 'birimFiyati', 'BirimFiyati'),
      }))
    : [];
  return {
    id: pickNum(s, 'id', 'ID') || pickNum(s, 'Id', 'ID'),
    kayitTarihi: pickStr(s, 'kayitTarihi', 'KayitTarihi'),
    isimSoyisim: pickStr(s, 'isimSoyisim', 'IsimSoyisim'),
    cepTelefonu: pickStr(s, 'cepTelefonu', 'CepTelefonu'),
    bayiAdi: pickStr(s, 'bayiAdi', 'BayiAdi'),
    adres: pickStr(s, 'adres', 'Adres'),
    ePosta: pickStr(s, 'ePosta', 'EPosta'),
    cihazTuru: pickStr(s, 'cihazTuru', 'CihazTuru'),
    marka: pickStr(s, 'marka', 'Marka'),
    model: pickStr(s, 'model', 'Model'),
    imei: pickStr(s, 'imei', 'IMEI'),
    arizaAciklamasi: pickStr(s, 'arizaAciklamasi', 'ArizaAciklamasi') || pickStr(s, 'ariza', 'Ariza'),
    servisDurumu: pickStr(s, 'servisDurumu', 'ServisDurumu'),
    odemeTuru: pickStr(s, 'odemeTuru', 'OdemeTuru'),
    servisTeknisyen: pickStr(s, 'servisTeknisyen', 'ServisTeknisyen'),
    fiyatBilgisi: pickStr(s, 'fiyatBilgisi', 'FiyatBilgisi'),
    yapilanIslem: pickStr(s, 'yapilanIslem', 'YapilanIslem'),
    ekBilgiler: pickStr(s, 'ekBilgiler', 'EkBilgiler'),
    sonOdemeTarihi: pickStr(s, 'sonOdemeTarihi', 'SonOdemeTarihi'),
    odenenTutar: pickNum(s, 'odenenTutar', 'OdenenTutar'),
    pesinOdemeYontemi: pickStr(s, 'pesinOdemeYontemi', 'PesinOdemeYontemi'),
    branchId: pickNum(s, 'branchId', 'BranchId'),
    branchName: pickStr(s, 'branchName', 'BranchName'),
    yeni: pickBool(s, 'yeni', 'Yeni'),
    eski: pickBool(s, 'eski', 'Eski'),
    tamirGormus: pickBool(s, 'tamirGormus', 'TamirGormus'),
    garantili: pickBool(s, 'garantili', 'Garantili'),
    garantisiz: pickBool(s, 'garantisiz', 'Garantisiz'),
    servisGarantili: pickBool(s, 'servisGarantili', 'ServisGarantili'),
    yedeklemeYapilsin: pickBool(s, 'yedeklemeYapilsin', 'YedeklemeYapilsin'),
    parcalar,
  };
}

export async function getServisler(): Promise<{
  ok: boolean;
  data: KayitliCihazDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'kayitlicihazlar');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map(mapServisRow),
  };
}

export async function getServisDetay(
  id: number
): Promise<{ ok: boolean; data: KayitliCihazDto | null; error: string }> {
  const res = await request<AnyRecord>('GET', `kayitlicihazlar/${id}`);
  if (!res.ok || !res.data) {
    return { ok: false, data: null, error: res.error };
  }
  return { ok: true, data: mapServisRow(res.data), error: '' };
}

export function computeDashboardOzet(list: KayitliCihazDto[]): DashboardOzet {
  const todayStr = new Date().toISOString().slice(0, 10);
  return {
    bekleyenServisler: list.filter((x) => x.servisDurumu === 'Bekliyor').length,
    islemdekiServisler: list.filter((x) => x.servisDurumu === 'İşlemde').length,
    bugunTamamlanan: list.filter(
      (x) =>
        x.servisDurumu === 'Tamamlandı' &&
        (x.kayitTarihi || '').slice(0, 10) === todayStr
    ).length,
    toplamKayit: list.length,
  };
}

export async function updateServisDurumu(
  id: number,
  yeniDurum: string
): Promise<{ ok: boolean; error: string }> {
  const detayRes = await request<AnyRecord>('GET', `kayitlicihazlar/${id}`);
  if (!detayRes.ok || !detayRes.data) {
    return { ok: false, error: detayRes.error || 'Kayıt bulunamadı.' };
  }
  const payload = {
    ...detayRes.data,
    ServisDurumu: yeniDurum,
    servisDurumu: yeniDurum,
  };
  const putRes = await request<unknown>('PUT', `kayitlicihazlar/${id}`, payload);
  return { ok: putRes.ok, error: putRes.error };
}

export async function getKasaData(
  baslangic?: string,
  bitis?: string,
  islemTipi?: string,
  arama?: string
): Promise<{
  ok: boolean;
  ozet: KasaOzetDto;
  hareketler: KasaHareketDto[];
  error: string;
}> {
  const qs = baslangic && bitis ? `?baslangic=${baslangic}&bitis=${bitis}` : '';
  const listParams: string[] = [];
  if (baslangic && bitis) {
    listParams.push(`baslangic=${baslangic}`, `bitis=${bitis}`);
  }
  if (islemTipi && islemTipi !== 'Tümü') {
    listParams.push(`islemTipi=${encodeURIComponent(islemTipi)}`);
  }
  if (arama && arama.trim()) {
    listParams.push(`arama=${encodeURIComponent(arama.trim())}`);
  }
  const listQs = listParams.length > 0 ? `?${listParams.join('&')}` : '';

  const [ozetRes, listRes] = await Promise.all([
    request<AnyRecord>('GET', `Kasa/ozet${qs}`),
    request<AnyRecord[]>('GET', `Kasa/hareketler${listQs}`),
  ]);

  const o = ozetRes.data ?? {};
  const ozet: KasaOzetDto = {
    toplamGelir: pickNum(o, 'toplamGelir', 'ToplamGelir'),
    toplamGider: pickNum(o, 'toplamGider', 'ToplamGider'),
    netKasa: pickNum(o, 'netKasa', 'NetKasa'),
    nakitNet: pickNum(o, 'nakitNet', 'NakitNet'),
    kartNet: pickNum(o, 'kartNet', 'KartNet'),
    havaleNet: pickNum(o, 'havaleNet', 'HavaleNet'),
    toplamKar: pickNum(o, 'toplamKar', 'ToplamKar'),
  };

  const hareketler: KasaHareketDto[] = Array.isArray(listRes.data)
    ? listRes.data.map((h) => ({
        id: pickNum(h, 'id', 'ID') || pickNum(h, 'Id', 'ID'),
        tarih: pickStr(h, 'tarih', 'Tarih'),
        saatFormatli: pickStr(h, 'saatFormatli', 'SaatFormatli'),
        tip:
          pickStr(h, 'islemTipi', 'IslemTipi') || pickStr(h, 'tip', 'Tip'),
        kategori: pickStr(h, 'kategori', 'Kategori'),
        isim: pickStr(h, 'isim', 'Isim'),
        odemeTuru: pickStr(h, 'odemeTuru', 'OdemeTuru'),
        tutar: pickNum(h, 'tutar', 'Tutar'),
        maliyet: pickNum(h, 'maliyet', 'Maliyet'),
        kar: pickNum(h, 'kar', 'Kar'),
        kayitId: pickNum(h, 'kayitId', 'KayitId') || pickNum(h, 'servisId', 'ServisId'),
        aciklama: pickStr(h, 'aciklama', 'Aciklama'),
      }))
    : [];

  return {
    ok: ozetRes.ok || listRes.ok,
    ozet,
    hareketler,
    error: ozetRes.error || listRes.error,
  };
}

export async function senkronizeKasa(): Promise<{
  ok: boolean;
  count: number;
  error: string;
}> {
  const res = await request<AnyRecord>('POST', 'Kasa/senkronize-et');
  const d = res.data ?? {};
  const count = pickNum(d, 'toplamAktarilan', 'ToplamAktarilan');
  return { ok: res.ok, count, error: res.error };
}

export async function resolveKasaServis(
  kasaId: number
): Promise<{ ok: boolean; kayitId: number; error: string }> {
  const res = await request<AnyRecord | number>('GET', `Kasa/servis-coz?kasaId=${kasaId}`);
  if (!res.ok || !res.data) return { ok: false, kayitId: 0, error: res.error };
  const kayitId =
    typeof res.data === 'number'
      ? res.data
      : pickNum(res.data, 'kayitId', 'KayitId') || pickNum(res.data, 'id', 'ID');
  return { ok: kayitId > 0, kayitId, error: res.error };
}

export async function getStokListele(): Promise<{
  ok: boolean;
  data: StokUrunDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Stok/Listele');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((u) => ({
      urunID: pickNum(u, 'urunID', 'UrunID') || pickNum(u, 'urunId', 'UrunId'),
      urunAdi: pickStr(u, 'urunAdi', 'UrunAdi'),
      urunKodu: pickStr(u, 'urunKodu', 'UrunKodu'),
      urunTuru: pickStr(u, 'urunTuru', 'UrunTuru'),
      barkod: pickStr(u, 'barkod', 'Barkod'),
      kategori: pickStr(u, 'kategori', 'Kategori'),
      marka: pickStr(u, 'marka', 'Marka'),
      model: pickStr(u, 'model', 'Model'),
      toptanciID: pickNum(u, 'toptanciID', 'ToptanciID'),
      toptanciAdi: pickStr(u, 'toptanciAdi', 'ToptanciAdi'),
      aciklama: pickStr(u, 'aciklama', 'Aciklama'),
      branchId: pickNum(u, 'branchId', 'BranchId'),
      mevcutStok: pickNum(u, 'mevcutStok', 'MevcutStok'),
      kritikStok: pickNum(u, 'kritikStok', 'KritikStok'),
      satisFiyati: pickNum(u, 'satisFiyati', 'SatisFiyati'),
      alisFiyati: pickNum(u, 'alisFiyati', 'AlisFiyati'),
    })),
  };
}

export async function getCariler(): Promise<{
  ok: boolean;
  data: CariListeDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Cariler');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((c) => ({
      cariID: pickNum(c, 'cariID', 'CariID') || pickNum(c, 'cariId', 'CariId'),
      adSoyadUnvan: pickStr(c, 'adSoyadUnvan', 'AdSoyadUnvan'),
      yetkiliAdSoyad: pickStr(c, 'yetkiliAdSoyad', 'YetkiliAdSoyad'),
      bayiAdi: pickStr(c, 'bayiAdi', 'BayiAdi'),
      telefon: pickStr(c, 'telefon', 'Telefon'),
      ePosta: pickStr(c, 'ePosta', 'EPosta') || pickStr(c, 'email', 'Email'),
      adres: pickStr(c, 'adres', 'Adres'),
      iban: pickStr(c, 'iban', 'Iban'),
      vergiDairesi: pickStr(c, 'vergiDairesi', 'VergiDairesi'),
      vergiNo: pickStr(c, 'vergiNo', 'VergiNo'),
      odemeTarihiStr: pickStr(c, 'odemeTarihiStr', 'OdemeTarihiStr'),
      toplamIsSayisi: pickNum(c, 'toplamIsSayisi', 'ToplamIsSayisi'),
      toplamIsTutari: pickNum(c, 'toplamIsTutari', 'ToplamIsTutari'),
      toplamOdemeTutari: pickNum(c, 'toplamOdemeTutari', 'ToplamOdemeTutari'),
      bakiye: pickNum(c, 'bakiye', 'Bakiye'),
    })),
  };
}

export async function createCari(input: {
  adSoyadUnvan: string;
  yetkiliAdSoyad?: string;
  bayiAdi?: string;
  telefon?: string;
  ePosta?: string;
  adres?: string;
  iban?: string;
  vergiDairesi?: string;
  vergiNo?: string;
  odemeTarihi?: string | null;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Cariler', {
    AdSoyadUnvan: input.adSoyadUnvan.trim(),
    BayiAdi: (input.bayiAdi ?? '').trim(),
    Telefon: (input.telefon ?? '').trim(),
    YetkiliAdSoyad: (input.yetkiliAdSoyad ?? input.adSoyadUnvan).trim(),
    Iban: (input.iban ?? '').trim() || '-',
    Adres: (input.adres ?? '').trim() || '-',
    Email: (input.ePosta ?? '').trim() || 'yok@alpsoft.local',
    VergiNo: (input.vergiNo ?? '').trim() || '-',
    VergiDairesi: (input.vergiDairesi ?? '').trim() || '-',
    OdemeTarihi: input.odemeTarihi || null,
  });
  return { ok: res.ok, error: res.error };
}

export async function getToptancilar(): Promise<{
  ok: boolean;
  data: ToptanciListeDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Toptanci/liste');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((t) => ({
      id: pickNum(t, 'id', 'ID') || pickNum(t, 'Id', 'ID'),
      firmaAdi: pickStr(t, 'firmaAdi', 'FirmaAdi'),
      telefon: pickStr(t, 'telefon', 'Telefon'),
      guncelBorc: pickNum(t, 'guncelBorc', 'GuncelBorc'),
    })),
  };
}

export async function completeSatis(input: {
  kalemler: SatisKalem[];
  odemeTuru: string;
  cari?: CariListeDto | null;
  aciklama?: string;
  pesinOdenen?: number;
  pesinYontem?: string;
  sonOdemeTarihi?: string | null;
}): Promise<{ ok: boolean; error: string }> {
  const isCari = Boolean(input.cari && input.cari.cariID > 0);
  const odeme = input.odemeTuru || (isCari ? 'Veresiye' : 'Nakit');
  const toplam = input.kalemler.reduce(
    (sum, k) => sum + k.miktar * k.birimSatisFiyati,
    0
  );

  const satisRes = await request<unknown>('POST', 'Satis/Tamamla', {
    MusteriId: input.cari?.cariID ?? null,
    OdemeTuru: odeme,
    Aciklama:
      (input.aciklama ?? '').trim() ||
      (input.cari ? `Mobil Cari Satış (${input.cari.adSoyadUnvan})` : 'Mobil Hızlı Satış'),
    KasaTutarTl: isCari && odeme === 'Veresiye' ? 0 : isCari && odeme === 'Kısmi Ödeme' ? input.pesinOdenen ?? 0 : null,
    PesinOdenen: odeme === 'Kısmi Ödeme' ? input.pesinOdenen ?? 0 : null,
    PesinOdemeYontemi: odeme === 'Kısmi Ödeme' ? input.pesinYontem ?? 'Nakit' : null,
    SonOdemeTarihi: input.sonOdemeTarihi || null,
    BranchId: currentBranchId > 0 ? currentBranchId : null,
    Kalemler: input.kalemler.map((k) => ({
      UrunId: k.urunId,
      UrunAdi: k.urunAdi,
      Miktar: k.miktar,
      BirimSatisFiyati: k.birimSatisFiyati,
    })),
  });

  if (!satisRes.ok) {
    return { ok: false, error: satisRes.error };
  }

  if (input.cari && input.cari.cariID > 0 && toplam > 0) {
    const vade = new Date();
    vade.setDate(vade.getDate() + 15);
    await request<unknown>('POST', 'Cariler/hareket', {
      CariID: input.cari.cariID,
      IslemTipi: 'Borc',
      Tutar: toplam,
      OdemeTuru: odeme,
      Aciklama: `Mobil Satış (${input.kalemler
        .map((k) => `${k.urunAdi} x${k.miktar}`)
        .join(', ')})`,
      VadeTarihi: vade.toISOString(),
    });
  }

  return { ok: true, error: '' };
}

let cachedUsdKur: number | null = null;
let cachedUsdKurAt = 0;

export async function getUsdKur(): Promise<number | null> {
  if (cachedUsdKur && Date.now() - cachedUsdKurAt < 10 * 60 * 1000) {
    return cachedUsdKur;
  }
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 4000);
  try {
    const res = await fetch('https://open.er-api.com/v6/latest/USD', {
      signal: controller.signal,
    });
    if (!res.ok) return cachedUsdKur;
    const json = (await res.json()) as { rates?: { TRY?: number } };
    const rate = json.rates?.TRY ?? null;
    if (rate && rate > 0) {
      cachedUsdKur = rate;
      cachedUsdKurAt = Date.now();
    }
    return rate ?? cachedUsdKur;
  } catch {
    return cachedUsdKur;
  } finally {
    clearTimeout(timer);
  }
}

export async function createServis(input: {
  isimSoyisim: string;
  cepTelefonu: string;
  bayiAdi?: string;
  ePosta?: string;
  adres?: string;
  kayitTarihi?: string;
  cihazTuru: string;
  marka: string;
  model: string;
  imei?: string;
  ariza: string;
  yapilanIslem?: string;
  ekBilgiler?: string;
  servisDurumu: string;
  fiyatBilgisi?: string;
  odemeTuru: string;
  sonOdemeTarihi?: string | null;
  pesinOdenen?: number;
  pesinYontem?: string;
  teknisyen: string;
  branchId?: number;
  parcalar: ServisParcaItem[];
  flags?: {
    yeni?: boolean;
    eski?: boolean;
    tamirGormus?: boolean;
    garantili?: boolean;
    garantisiz?: boolean;
    servisGarantili?: boolean;
    yedekleme?: boolean;
  };
}): Promise<{ ok: boolean; id?: number; error: string }> {
  const toplamAdet = input.parcalar.reduce((s, p) => s + p.adet, 0);
  const toplamUsd = input.parcalar.reduce(
    (s, p) => s + p.adet * p.birimFiyati,
    0
  );
  const isKismi = input.odemeTuru === 'Kısmi Ödeme';
  const isVeresiye = input.odemeTuru === 'Veresiye' || isKismi;
  const vade = new Date();
  vade.setDate(vade.getDate() + 15);
  const vadeIso = input.sonOdemeTarihi || vade.toISOString();

  const res = await request<AnyRecord | string>('POST', 'kayitlicihazlar', {
    KayitTarihi: input.kayitTarihi || new Date().toISOString(),
    IsimSoyisim: input.isimSoyisim.trim(),
    CepTelefonu: input.cepTelefonu.trim(),
    BayiAdi: (input.bayiAdi ?? '').trim() || null,
    EPosta: (input.ePosta ?? '').trim() || null,
    Adres: (input.adres ?? '').trim() || null,
    CihazTuru: input.cihazTuru,
    Marka: input.marka.trim(),
    Model: input.model.trim(),
    IMEI: (input.imei ?? '').trim() || null,
    Ariza: input.ariza.trim(),
    YapilanIslem: (input.yapilanIslem ?? '').trim(),
    EkBilgiler: (input.ekBilgiler ?? '').trim() || null,
    ServisDurumu: input.servisDurumu,
    ServisTeknisyen: input.teknisyen,
    FiyatBilgisi: (input.fiyatBilgisi ?? '').trim() || null,
    OdemeTuru: input.odemeTuru,
    SonOdemeTarihi: isVeresiye ? vadeIso : null,
    OdenenTutar: isKismi ? input.pesinOdenen ?? 0 : null,
    PesinOdemeYontemi: isKismi ? input.pesinYontem ?? 'Nakit' : null,
    Yeni: Boolean(input.flags?.yeni),
    Eski: Boolean(input.flags?.eski),
    TamirGormus: Boolean(input.flags?.tamirGormus),
    Garantili: Boolean(input.flags?.garantili),
    Garantisiz: Boolean(input.flags?.garantisiz),
    ServisGarantili: Boolean(input.flags?.servisGarantili),
    YedeklemeYapilsin: Boolean(input.flags?.yedekleme),
    ToptanciID: input.parcalar[0]?.toptanciID ?? 0,
    ParcaAdi: input.parcalar.map((p) => p.parcaAdi).join(', '),
    ParcaAdet: toplamAdet > 0 ? toplamAdet : 1,
    ParcaBirimFiyati: toplamUsd,
    BranchId: input.branchId && input.branchId > 0 ? input.branchId : currentBranchId > 0 ? currentBranchId : undefined,
    Parcalar: input.parcalar.map((p) => ({
      ToptanciID: p.toptanciID,
      ToptanciAdi: p.toptanciAdi,
      ParcaAdi: p.parcaAdi,
      Adet: p.adet,
      BirimFiyati: p.birimFiyati,
    })),
    BranchID: input.branchId && input.branchId > 0 ? input.branchId : currentBranchId > 0 ? currentBranchId : null,
  });

  if (!res.ok) return { ok: false, error: res.error };

  const ucret = parseFloat((input.fiyatBilgisi ?? '0').replace(',', '.')) || 0;
  let createdId = 0;
  if (res.data && typeof res.data === 'object') {
    createdId = pickNum(res.data, 'id', 'ID') || pickNum(res.data, 'Id', 'ID');
  }

  if (createdId > 0 && isVeresiye && ucret > 0) {
    void (async () => {
      try {
        const srvNo = `SRV-${String(createdId).padStart(6, '0')}`;
        const custRes = await request<number>('POST', 'Veresiye/customers/get-or-create', {
          FullName: input.isimSoyisim.trim(),
          Phone: input.cepTelefonu.trim(),
        });
        if (custRes.ok && custRes.data) {
          await request<unknown>('POST', 'Veresiye/debts/by-ref', {
            CustomerId: custRes.data,
            Tutar: ucret,
            Aciklama: `Servis Borcu: ${srvNo} (${input.marka} ${input.model})`,
            RefTag: srvNo,
            DueDate: vade.toISOString(),
          });
          if (isKismi && (input.pesinOdenen ?? 0) > 0 && (input.pesinOdenen ?? 0) < ucret) {
            await request<unknown>('POST', 'Veresiye/tahsilat-by-ref', {
              RefTag: srvNo,
              TahsilatTutari: input.pesinOdenen,
              OdemeTuru: input.pesinYontem ?? 'Nakit',
              KalanVadeTarihi: vade.toISOString(),
            });
          }
        }
      } catch {
        // ignore veresiye sync errors
      }
    })();
  }

  return { ok: true, error: '' };
}

export async function postMalAlim(input: {
  urun: StokUrunDto;
  adet: number;
  birimAlisUsd: number;
  yeniSatisFiyati?: number | null;
  toptanci?: ToptanciListeDto | null;
  odemeDurumu: string;
  odenenUsd?: number;
  aciklama?: string;
}): Promise<{ ok: boolean; error: string }> {
  const toplam = Math.round(input.adet * input.birimAlisUsd * 100) / 100;
  const odenen =
    input.odemeDurumu === 'Açık Hesap'
      ? 0
      : input.odemeDurumu === 'Kısmi Ödeme'
        ? Math.max(0, input.odenenUsd ?? 0)
        : toplam;
  const res = await request<unknown>('POST', 'Stok/MalAlimGirisi', {
    UrunID: input.urun.urunID,
    Adet: input.adet,
    BirimAlisFiyati: input.birimAlisUsd,
    YeniSatisFiyati: input.yeniSatisFiyati ?? null,
    ToptanciID: input.toptanci?.id ?? null,
    ToptanciAdi: input.toptanci?.firmaAdi ?? '',
    OdemeDurumu: input.odemeDurumu,
    ToptanciHesabinaIsle: false,
    OdenenTutar: odenen,
    BranchID: currentBranchId > 0 ? currentBranchId : null,
    Aciklama: (input.aciklama ?? '').trim(),
  });
  if (!res.ok) return { ok: false, error: res.error };

  if (input.toptanci && input.toptanci.id > 0) {
    await request<unknown>('POST', 'Toptanci/parca-alimi-ekle', {
      ToptanciID: input.toptanci.id,
      ParcaAdi: input.urun.urunAdi,
      Adet: input.adet,
      BirimFiyati: input.birimAlisUsd,
      OdenenTutar: odenen,
      Aciklama: input.aciklama
        ? `Stok Mal Alımı - ${input.aciklama}`
        : 'Stok Mal Alımı',
    });
  }

  return { ok: true, error: '' };
}

export async function getCariHareketler(cariId: number): Promise<{
  ok: boolean;
  data: CariHareketDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', `Cariler/${cariId}/hareketler`);
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((h) => ({
      hareketID: pickNum(h, 'hareketID', 'HareketID'),
      cariID: pickNum(h, 'cariID', 'CariID'),
      islemTipi: pickStr(h, 'islemTipi', 'IslemTipi'),
      tutar: pickNum(h, 'tutar', 'Tutar'),
      odemeTuru: pickStr(h, 'odemeTuru', 'OdemeTuru'),
      aciklama: pickStr(h, 'aciklama', 'Aciklama'),
      islemTarihi: pickStr(h, 'islemTarihi', 'IslemTarihi'),
      odemeTarihi: pickStr(h, 'odemeTarihi', 'OdemeTarihi'),
      vadeTarihi: pickStr(h, 'vadeTarihi', 'VadeTarihi'),
      odendiMi: pickBool(h, 'odendiMi', 'OdendiMi'),
    })),
  };
}

export async function addCariHareket(input: {
  cariId: number;
  islemTipi: 'Borc' | 'Tahsilat';
  tutar: number;
  odemeTuru: string;
  aciklama: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Cariler/hareket', {
    CariID: input.cariId,
    IslemTipi: input.islemTipi,
    Tutar: input.tutar,
    OdemeTuru: input.odemeTuru,
    Aciklama: input.aciklama.trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function toggleCariHareketOdendi(
  hareketId: number,
  odendiMi: boolean
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Cariler/hareket/toplu-odendi', {
    HareketIds: [hareketId],
    OdendiMi: odendiMi,
    KasayaEkle: odendiMi,
  });
  return { ok: res.ok, error: res.error };
}

export async function getVeresiyeData(): Promise<{
  ok: boolean;
  ozet: VeresiyeOzetDto;
  debts: VeresiyeDebtDto[];
  error: string;
}> {
  const [ozetRes, listRes] = await Promise.all([
    request<AnyRecord>('GET', 'Veresiye/ozet'),
    request<AnyRecord[]>('GET', 'Veresiye/debts?sadeceBorclular=true'),
  ]);
  const o = ozetRes.data ?? {};
  return {
    ok: ozetRes.ok || listRes.ok,
    ozet: {
      toplamAcikBorc: pickNum(o, 'toplamAcikBorc', 'ToplamAcikBorc'),
      buAyTahsilat: pickNum(o, 'buAyTahsilat', 'BuAyTahsilat'),
    },
    debts: Array.isArray(listRes.data)
      ? listRes.data.map((d) => ({
          debtID: pickNum(d, 'debtID', 'DebtID'),
          customerID: pickNum(d, 'customerID', 'CustomerID'),
          customerName: pickStr(d, 'customerName', 'CustomerName'),
          phone: pickStr(d, 'phone', 'Phone'),
          totalAmount: pickNum(d, 'totalAmount', 'TotalAmount'),
          paidAmount: pickNum(d, 'paidAmount', 'PaidAmount'),
          remainingBalance: pickNum(d, 'remainingBalance', 'RemainingBalance'),
          dueDate: pickStr(d, 'dueDate', 'DueDate'),
          description: pickStr(d, 'description', 'Description'),
          refTag: pickStr(d, 'refTag', 'RefTag'),
        }))
      : [],
    error: ozetRes.error || listRes.error,
  };
}

export async function getAylikMuhasebe(
  yil: number,
  ay: number
): Promise<{ ok: boolean; ozet: AylikMuhasebeOzetDto; error: string }> {
  const branchParam =
    currentBranchId > 0 ? `&branchId=${currentBranchId}` : '';
  const res = await request<AnyRecord>(
    'GET',
    `Muhasebe/aylik?yil=${yil}&ay=${ay}${branchParam}`
  );
  const d = res.data ?? {};
  return {
    ok: res.ok,
    ozet: {
      toplamGelir: pickNum(d, 'toplamGelir', 'ToplamGelir'),
      netKar: pickNum(d, 'netKar', 'NetKar'),
      toptanciGideri: pickNum(d, 'toptanciGideri', 'ToptanciGideri'),
      digerGiderler: pickNum(d, 'digerGiderler', 'DigerGiderler'),
      toplamCariAlacak: pickNum(d, 'toplamCariAlacak', 'ToplamCariAlacak'),
      toplamVeresiyeAlacak: pickNum(
        d,
        'toplamVeresiyeAlacak',
        'ToplamVeresiyeAlacak'
      ),
    },
    error: res.error,
  };
}

export async function addMuhasebeGider(input: {
  kategori: string;
  tutar: number;
  odemeTuru: string;
  aciklama: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Muhasebe/gider-ekle', {
    Kategori: input.kategori,
    Tutar: input.tutar,
    OdemeTuru: input.odemeTuru,
    Aciklama: input.aciklama,
    BranchId: currentBranchId > 0 ? currentBranchId : null,
  });
  return { ok: res.ok, error: res.error };
}

export async function getDisServisler(): Promise<{
  ok: boolean;
  data: DisServisDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'DisServis/liste');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((x) => ({
      id: pickNum(x, 'id', 'ID'),
      kayitTarihi: pickStr(x, 'kayitTarihi', 'KayitTarihi'),
      isimSoyisim: pickStr(x, 'isimSoyisim', 'IsimSoyisim'),
      cepTelefonu: pickStr(x, 'cepTelefonu', 'CepTelefonu') || pickStr(x, 'telefonNumarasi', 'TelefonNumarasi'),
      bayiAdi: pickStr(x, 'bayiAdi', 'BayiAdi'),
      yetkiliBayi: pickStr(x, 'yetkiliBayi', 'YetkiliBayi'),
      ilgiliTeknisyen: pickStr(x, 'ilgiliTeknisyen', 'IlgiliTeknisyen'),
      marka: pickStr(x, 'marka', 'Marka'),
      model: pickStr(x, 'model', 'Model'),
      ariza: pickStr(x, 'ariza', 'Ariza'),
      durum: pickStr(x, 'durum', 'Durum'),
      fiyat: pickNum(x, 'fiyat', 'Fiyat'),
    })),
  };
}

export async function createDisServis(input: {
  isimSoyisim: string;
  cepTelefonu: string;
  marka: string;
  model: string;
  ariza: string;
  yetkiliBayi: string;
  ilgiliTeknisyen: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'DisServis', {
    IsimSoyisim: input.isimSoyisim.trim(),
    CepTelefonu: input.cepTelefonu.replace(/\D/g, ''),
    Marka: input.marka.trim(),
    Model: input.model.trim(),
    Ariza: input.ariza.trim(),
    YetkiliBayi: input.yetkiliBayi.trim(),
    IlgiliTeknisyen: input.ilgiliTeknisyen.trim(),
    KayitTarihi: new Date().toISOString(),
  });
  return { ok: res.ok, error: res.error };
}

export async function updateDisServis(
  id: number,
  input: {
    isimSoyisim: string;
    cepTelefonu: string;
    marka: string;
    model: string;
    ariza: string;
    yetkiliBayi: string;
    ilgiliTeknisyen: string;
    durum?: string;
    fiyat?: number;
  }
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `DisServis/${id}`, {
    Id: id,
    IsimSoyisim: input.isimSoyisim.trim(),
    CepTelefonu: input.cepTelefonu.replace(/\D/g, ''),
    Marka: input.marka.trim(),
    Model: input.model.trim(),
    Ariza: input.ariza.trim(),
    YetkiliBayi: input.yetkiliBayi.trim(),
    IlgiliTeknisyen: input.ilgiliTeknisyen.trim(),
    Durum: input.durum || "Dış Servis'te",
    Fiyat: input.fiyat ?? 0,
  });
  return { ok: res.ok, error: res.error };
}

export async function getRandevular(): Promise<{
  ok: boolean;
  data: RandevuDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'randevu/liste');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((x) => {
      const marka = pickStr(x, 'marka', 'Marka');
      const model = pickStr(x, 'model', 'Model');
      const cihazOzet =
        pickStr(x, 'cihazOzet', 'CihazOzet') ||
        pickStr(x, 'cihaz', 'Cihaz') ||
        `${marka} ${model}`.trim();
      return {
        id: pickNum(x, 'id', 'ID'),
        musteriAdi: pickStr(x, 'musteriAdi', 'MusteriAdi'),
        telefon: pickStr(x, 'telefon', 'Telefon'),
        cihazOzet,
        marka,
        model,
        islemTuru: pickStr(x, 'islemTuru', 'IslemTuru'),
        notlar: pickStr(x, 'notlar', 'Notlar'),
        randevuTarihi: pickStr(x, 'randevuTarihi', 'RandevuTarihi') || pickStr(x, 'randevuTarihiRaw', 'RandevuTarihiRaw'),
        randevuSaati: pickStr(x, 'randevuSaati', 'RandevuSaati'),
        durum: pickStr(x, 'durum', 'Durum'),
      };
    }),
  };
}

export async function getRandevuAyarlar(
  companyId: number
): Promise<{ ok: boolean; data: RandevuAyarDto | null; error: string }> {
  const res = await request<AnyRecord>('GET', `randevu/ayarlar?companyId=${companyId}`);
  if (!res.ok || !res.data) {
    return { ok: false, data: null, error: res.error };
  }
  const d = res.data;
  return {
    ok: true,
    error: '',
    data: {
      companyId: pickNum(d, 'companyId', 'CompanyId', companyId),
      address: pickStr(d, 'address', 'Address'),
      baslangicSaati: pickStr(d, 'baslangicSaati', 'BaslangicSaati', '09:00'),
      bitisSaati: pickStr(d, 'bitisSaati', 'BitisSaati', '19:00'),
      randevuAraligiDk: pickNum(d, 'randevuAraligiDk', 'RandevuAraligiDk', 30),
      calismaGunleri: pickStr(d, 'calismaGunleri', 'CalismaGunleri', '1,2,3,4,5,6'),
      ayniSaatteMaksimum: pickNum(d, 'ayniSaatteMaksimum', 'AyniSaatteMaksimum', 1),
      aktif: pickBool(d, 'aktif', 'Aktif', true),
      otoOnay: pickBool(d, 'otoOnay', 'OtoOnay', true),
    },
  };
}

export async function saveRandevuAyarlar(
  payload: RandevuAyarDto
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'randevu/ayarlar-kaydet', {
    CompanyId: payload.companyId,
    Address: payload.address,
    BaslangicSaati: payload.baslangicSaati,
    BitisSaati: payload.bitisSaati,
    RandevuAraligiDk: payload.randevuAraligiDk,
    CalismaGunleri: payload.calismaGunleri,
    AyniSaatteMaksimum: payload.ayniSaatteMaksimum,
    Aktif: payload.aktif,
    OtoOnay: payload.otoOnay,
  });
  return { ok: res.ok, error: res.error };
}

export async function getTelefonEnvanter(): Promise<{
  ok: boolean;
  data: TelefonEnvanterDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'TelefonEnvanter/envanter');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((x) => ({
      id: pickNum(x, 'id', 'ID') || pickNum(x, 'envanterKayitId', 'EnvanterKayitId'),
      marka: pickStr(x, 'marka', 'Marka'),
      model: pickStr(x, 'model', 'Model'),
      imei: pickStr(x, 'imei', 'IMEI'),
      renk: pickStr(x, 'renk', 'Renk'),
      hafiza: pickStr(x, 'hafiza', 'Hafiza'),
      ram: pickStr(x, 'ram', 'RAM'),
      garantiDurumu: pickStr(x, 'garantiDurumu', 'GarantiDurumu'),
      pilSagligi: pickStr(x, 'pilSagligi', 'PilSagligi'),
      kozmetikDurum: pickStr(x, 'kozmetikDurum', 'KozmetikDurum'),
      adet: pickNum(x, 'adedi', 'Adedi', 1),
      alisFiyati: pickNum(x, 'alisFiyati', 'AlisFiyati') || pickNum(x, 'alisHiyati', 'AlisHiyati'),
      satisFiyati: pickNum(x, 'satisFiyati', 'SatisFiyati') || pickNum(x, 'satisHiyati', 'SatisHiyati'),
      alisDurumu: pickNum(x, 'alisDurumu', 'AlisDurumu'),
      kimdenAlindi: pickStr(x, 'musteriAdSoyad', 'MusteriAdSoyad'),
      saticiTelefon: pickStr(x, 'musteriTelefonNo', 'MusteriTelefonNo'),
      tcKimlik: pickStr(x, 'tcKimlikNo', 'TcKimlikNo'),
      satisMusteri: pickStr(x, 'satisMusteriAdSoyad', 'SatisMusteriAdSoyad'),
      satisTarihi: pickStr(x, 'satisTarihi', 'SatisTarihi'),
      notlar: pickStr(x, 'notlar', 'Notlar'),
      fotoBase64: pickStr(x, 'fotoBase64', 'FotoBase64'),
    })),
  };
}

export async function deleteServis(
  id: number
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `kayitlicihazlar/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function addKasaHareket(input: {
  tip: 'Gelir' | 'Gider';
  kategori?: string;
  tutar: number;
  odemeTuru: string;
  aciklama: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Kasa/hareket', {
    IslemTipi: input.tip,
    Kategori:
      input.kategori?.trim() ||
      (input.tip === 'Gelir' ? 'Manuel Gelir' : 'Genel Gider'),
    Tutar: input.tutar,
    OdemeTuru: input.odemeTuru,
    Aciklama: input.aciklama.trim(),
    Tarih: new Date().toISOString(),
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteKasaHareket(
  id: number
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Kasa/hareket/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function saveStokUrun(input: {
  urunId?: number;
  urunAdi: string;
  urunKodu?: string;
  urunTuru?: string;
  barkod?: string;
  kategori?: string;
  marka?: string;
  model?: string;
  toptanciId?: number | null;
  mevcutStok: number;
  kritikStok?: number;
  alisFiyati: number;
  satisFiyati: number;
  aciklama?: string;
  toptanciHesabinaIsle?: boolean;
  ilkOdemeDurumu?: string;
}): Promise<{ ok: boolean; error: string }> {
  const payload = {
    ...(input.urunId ? { UrunID: input.urunId } : {}),
    UrunAdi: input.urunAdi.trim(),
    UrunKodu: (input.urunKodu ?? '').trim(),
    UrunTuru: (input.urunTuru ?? '').trim(),
    Barkod: (input.barkod ?? '').trim(),
    Kategori: input.kategori || 'Genel',
    Marka: (input.marka ?? '').trim(),
    Model: (input.model ?? '').trim(),
    ToptanciID: input.toptanciId || null,
    MevcutStok: input.mevcutStok,
    KritikStok: input.kritikStok ?? 5,
    AlisFiyati: input.alisFiyati,
    SatisFiyati: input.satisFiyati,
    Aciklama: (input.aciklama ?? '').trim(),
    ToptanciHesabinaIsle: Boolean(input.toptanciHesabinaIsle),
    OdemeDurumu: input.ilkOdemeDurumu || 'Peşin',
    BranchId: currentBranchId > 0 ? currentBranchId : null,
  };
  const res = await request<unknown>('POST', 'Stok/urun-kaydet', payload);
  return { ok: res.ok, error: res.error };
}

export async function hizliStokDegistir(
  urunId: number,
  degisim: number
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Stok/HizliStokDegistir', {
    UrunID: urunId,
    DegisimMiktari: degisim,
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteStokUrun(urunId: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `stok/urun-sil/${urunId}`);
  return { ok: res.ok, error: res.error };
}

export async function malAlimBorcKapat(alimId: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', `Stok/MalAlimBorcKapat/${alimId}`);
  return { ok: res.ok, error: res.error };
}

export async function getUrunHareketleri(urunId: number): Promise<AnyRecord[]> {
  const res = await request<AnyRecord[]>('GET', `Stok/UrunHareketleri/${urunId}`);
  return res.ok && Array.isArray(res.data) ? res.data : [];
}

export async function getBugunSatislar(): Promise<AnyRecord | null> {
  const res = await request<AnyRecord>('GET', 'Stok/BugunSatislar');
  return res.ok ? res.data : null;
}

export async function iadeAlSatis(satisId: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', `Satis/IadeAl/${satisId}`, {});
  return { ok: res.ok, error: res.error };
}

export async function getMalAlimlari(): Promise<{
  ok: boolean;
  data: StokMalAlimKayitDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Stok/MalAlimlari');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((x) => ({
      id: pickNum(x, 'id', 'ID'),
      urunAdi: pickStr(x, 'urunAdi', 'UrunAdi'),
      adet: pickNum(x, 'adet', 'Adet'),
      birimAlisFiyati: pickNum(x, 'birimAlisFiyati', 'BirimAlisFiyati'),
      toptanciAdi: pickStr(x, 'toptanciAdi', 'ToptanciAdi'),
      alimTarihi: pickStr(x, 'alimTarihi', 'AlimTarihi'),
      odemeDurumu: pickStr(x, 'odemeDurumu', 'OdemeDurumu'),
    })),
  };
}

export async function getSatisGecmisi(): Promise<{
  ok: boolean;
  data: SatisListeDto[];
  error: string;
}> {
  const now = new Date();
  const start = new Date(now);
  start.setDate(start.getDate() - 30);
  const res = await request<AnyRecord[]>('POST', 'Satis/Listele', {
    Baslangic: start.toISOString(),
    Bitis: new Date(now.getTime() + 86400000).toISOString(),
  });
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((x) => ({
      id: pickNum(x, 'id', 'Id'),
      urunAdi: pickStr(x, 'urunAdi', 'UrunAdi'),
      miktar: pickNum(x, 'miktar', 'Miktar'),
      birimFiyat: pickNum(x, 'birimFiyat', 'BirimFiyat'),
      toplamTutar: pickNum(x, 'toplamTutar', 'ToplamTutar'),
      odemeTuru: pickStr(x, 'odemeTuru', 'OdemeTuru'),
      musteriAdSoyad: pickStr(x, 'musteriAdSoyad', 'MusteriAdSoyad'),
      notlar: pickStr(x, 'notlar', 'Notlar') || pickStr(x, 'aciklama', 'Aciklama'),
      tarih: pickStr(x, 'tarih', 'Tarih'),
    })),
  };
}

export async function getToptanciDetay(id: number): Promise<{
  ok: boolean;
  data: ToptanciDetayDto | null;
  error: string;
}> {
  const res = await request<AnyRecord>('GET', `Toptanci/${id}/detay`);
  if (!res.ok || !res.data) {
    return { ok: false, data: null, error: res.error };
  }
  const d = res.data;
  const rawAlim = pick<AnyRecord[]>(d, 'parcaAlimlari', 'ParcaAlimlari', []);
  return {
    ok: true,
    error: '',
    data: {
      id: pickNum(d, 'id', 'ID') || id,
      firmaAdi: pickStr(d, 'firmaAdi', 'FirmaAdi'),
      telefon: pickStr(d, 'telefon', 'Telefon'),
      iban: pickStr(d, 'iban', 'IBAN'),
      toplamBorc: pickNum(d, 'toplamBorc', 'ToplamBorc'),
      parcaAlimlari: Array.isArray(rawAlim)
        ? rawAlim.map((a) => ({
            id: pickNum(a, 'id', 'ID'),
            parcaAdi: pickStr(a, 'parcaAdi', 'ParcaAdi'),
            adet: pickNum(a, 'adet', 'Adet'),
            birimFiyati: pickNum(a, 'birimFiyati', 'BirimFiyati'),
            toplamTutar: pickNum(a, 'toplamTutar', 'ToplamTutar'),
            odenenTutar: pickNum(a, 'odenenTutar', 'OdenenTutar'),
            islemTarihi: pickStr(a, 'islemTarihi', 'IslemTarihi'),
          }))
        : [],
    },
  };
}

export async function postToptanciOdeme(input: {
  toptanciId: number;
  tutar: number;
  odemeTuru: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Muhasebe/toptanci-odeme', {
    ToptanciID: input.toptanciId,
    Tutar: input.tutar,
    OdemeTuru: input.odemeTuru,
    Aciklama: 'Mobil Toptancı Ödemesi',
  });
  return { ok: res.ok, error: res.error };
}

export async function getBranchSummaries(): Promise<{
  ok: boolean;
  data: BranchSummaryDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Branch/summary');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((b) => ({
      branchId: pickNum(b, 'branchId', 'BranchId'),
      branchName: pickStr(b, 'branchName', 'BranchName'),
      isMerkez: pickBool(b, 'isMerkez', 'IsMerkez'),
      activeServicesCount: pickNum(
        b,
        'activeServicesCount',
        'ActiveServicesCount'
      ),
      stockCount: pickNum(b, 'stockCount', 'StockCount'),
      dailyCashBalance: pickNum(b, 'dailyCashBalance', 'DailyCashBalance'),
    })),
  };
}

export async function createBranch(
  branchName: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Branch', {
    BranchName: branchName.trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function getExchangeRates(): Promise<{
  usd: number;
  eur: number;
  gbp: number;
} | null> {
  try {
    const res = await fetch('https://open.er-api.com/v6/latest/USD');
    if (!res.ok) return null;
    const json = (await res.json()) as {
      rates?: { TRY?: number; EUR?: number; GBP?: number };
    };
    const usdTry = json.rates?.TRY;
    const eur = json.rates?.EUR;
    const gbp = json.rates?.GBP;
    if (!usdTry) return null;
    return {
      usd: usdTry,
      eur: eur ? usdTry / eur : usdTry * 1.08,
      gbp: gbp ? usdTry / gbp : usdTry * 1.26,
    };
  } catch {
    return null;
  }
}

export async function postVeresiyeTahsilat(input: {
  debtId: number;
  customerId: number;
  tutar: number;
  odemeTuru: string;
  dueDate?: string | null;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Veresiye/tahsilat', {
    DebtID: input.debtId,
    CustomerID: input.customerId,
    Tutar: input.tutar,
    OdemeTuru: input.odemeTuru,
    ...(input.dueDate ? { DueDate: input.dueDate } : {}),
  });
  return { ok: res.ok, error: res.error };
}

export async function postTelefonAlim(input: {
  marka: string;
  model: string;
  imei?: string;
  renk?: string;
  hafiza?: string;
  ram?: string;
  garantiDurumu?: string;
  pilSagligi?: string;
  kozmetikDurum?: string;
  adet?: number;
  alisFiyati: number;
  satisFiyati: number;
  musteriAdSoyad?: string;
  musteriTelefon?: string;
  tcKimlik?: string;
  odemeTuru?: string;
  notlar?: string;
  fotoBase64?: string;
  kasayaGiderIsle?: boolean;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'TelefonEnvanter/alim', {
    Marka: input.marka.trim(),
    Model: input.model.trim(),
    IMEI: (input.imei ?? '').trim(),
    Hafiza: (input.hafiza ?? '').trim(),
    Renk: (input.renk ?? '').trim(),
    RAM: (input.ram ?? '').trim(),
    GarantiDurumu: (input.garantiDurumu ?? '').trim(),
    PilSagligi: (input.pilSagligi ?? '').trim(),
    KozmetikDurum: (input.kozmetikDurum ?? '').trim(),
    AlisHiyati: input.alisFiyati,
    SatisHiyati: input.satisFiyati,
    Adedi: input.adet ?? 1,
    MusteriAdSoyad: (input.musteriAdSoyad || 'Müşteri').trim(),
    MusteriTelefonNo: (input.musteriTelefon ?? '').trim(),
    TcKimlikNo: (input.tcKimlik ?? '').trim(),
    OdemeTuru: input.odemeTuru || 'Nakit',
    AlimTarihi: new Date().toISOString(),
    Notlar: (input.notlar ?? '').trim(),
    FotoBase64: input.fotoBase64 || null,
    KasayaGiderIsle: Boolean(input.kasayaGiderIsle),
  });
  return { ok: res.ok, error: res.error };
}

export async function sendSms(
  phone: string,
  message: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Settings/send-sms', {
    Phone: phone,
    Message: message,
  });
  return { ok: res.ok, error: res.error };
}

export async function getKategoriler(): Promise<{
  ok: boolean;
  kategoriler: KategoriDto[];
  markalar: MarkaDto[];
}> {
  const [kRes, mRes] = await Promise.all([
    request<AnyRecord[]>('GET', 'Stok/kategoriler'),
    request<AnyRecord[]>('GET', 'Stok/markalar'),
  ]);
  return {
    ok: kRes.ok || mRes.ok,
    kategoriler: Array.isArray(kRes.data)
      ? kRes.data.map((k) => ({
          id: pickNum(k, 'id', 'Id') || pickNum(k, 'kategoriID', 'KategoriID'),
          ad: pickStr(k, 'ad', 'Ad'),
        }))
      : [],
    markalar: Array.isArray(mRes.data)
      ? mRes.data.map((m) => ({
          id: pickNum(m, 'id', 'Id'),
          markaAd: pickStr(m, 'markaAd', 'MarkaAd'),
        }))
      : [],
  };
}

export async function getWorkers(): Promise<{
  ok: boolean;
  data: WorkerDto[];
  error: string;
}> {
  const res = await request<AnyRecord[]>('GET', 'Users/workers');
  if (!res.ok || !Array.isArray(res.data)) {
    return { ok: false, data: [], error: res.error };
  }
  return {
    ok: true,
    error: '',
    data: res.data.map((w) => ({
      id: pickNum(w, 'id', 'Id') || pickNum(w, 'userId', 'UserId'),
      fullName: pickStr(w, 'fullName', 'FullName'),
      email: pickStr(w, 'email', 'Email'),
      role: pickStr(w, 'role', 'Role'),
      permissions: pickStr(w, 'permissions', 'Permissions'),
      allowMobileAccess: pickBool(w, 'allowMobileAccess', 'AllowMobileAccess'),
    })),
  };
}

export async function toggleWorkerMobile(
  email: string,
  allow: boolean
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Users/toggle-mobile', {
    Email: email,
    AllowMobileAccess: allow,
  });
  return { ok: res.ok, error: res.error };
}

export async function updateServisFields(
  id: number,
  updates: {
    isimSoyisim: string;
    cepTelefonu: string;
    bayiAdi?: string;
    ePosta?: string;
    adres?: string;
    kayitTarihi?: string;
    cihazTuru?: string;
    marka?: string;
    model?: string;
    imei?: string;
    ariza: string;
    yapilanIslem: string;
    ekBilgiler?: string;
    teknisyen?: string;
    fiyatBilgisi: string;
    odemeTuru: string;
    sonOdemeTarihi?: string | null;
    pesinOdenen?: number;
    pesinYontem?: string;
    servisDurumu: string;
    branchId?: number;
    parcalar?: ServisParcaItem[];
    flags?: {
      yeni?: boolean;
      eski?: boolean;
      tamirGormus?: boolean;
      garantili?: boolean;
      garantisiz?: boolean;
      servisGarantili?: boolean;
      yedekleme?: boolean;
    };
  }
): Promise<{ ok: boolean; error: string }> {
  const detayRes = await request<AnyRecord>('GET', `kayitlicihazlar/${id}`);
  if (!detayRes.ok || !detayRes.data) {
    return { ok: false, error: detayRes.error || 'Kayıt bulunamadı.' };
  }
  const parcaList = updates.parcalar ?? [];
  const toplamAdet = parcaList.reduce((s, p) => s + p.adet, 0);
  const toplamUsd = parcaList.reduce((s, p) => s + p.adet * p.birimFiyati, 0);
  const isKismi = updates.odemeTuru === 'Kısmi Ödeme';
  const isVeresiye = updates.odemeTuru === 'Veresiye' || isKismi;

  const payload = {
    ...detayRes.data,
    ...(updates.kayitTarihi ? { KayitTarihi: updates.kayitTarihi } : {}),
    IsimSoyisim: updates.isimSoyisim.trim(),
    CepTelefonu: updates.cepTelefonu.trim(),
    BayiAdi: (updates.bayiAdi ?? '').trim() || null,
    EPosta: (updates.ePosta ?? '').trim() || null,
    Adres: (updates.adres ?? '').trim() || null,
    CihazTuru: updates.cihazTuru || pickStr(detayRes.data, 'cihazTuru', 'CihazTuru', 'Cep Telefonu'),
    Marka: (updates.marka ?? '').trim(),
    Model: (updates.model ?? '').trim(),
    IMEI: (updates.imei ?? '').trim() || null,
    Ariza: updates.ariza.trim(),
    ArizaAciklamasi: updates.ariza.trim(),
    YapilanIslem: updates.yapilanIslem.trim(),
    EkBilgiler: (updates.ekBilgiler ?? '').trim() || null,
    ServisTeknisyen: (updates.teknisyen ?? '').trim() || null,
    FiyatBilgisi: updates.fiyatBilgisi.trim() || null,
    OdemeTuru: updates.odemeTuru,
    SonOdemeTarihi: isVeresiye ? (updates.sonOdemeTarihi || null) : null,
    OdenenTutar: isKismi ? updates.pesinOdenen ?? 0 : null,
    PesinOdemeYontemi: isKismi ? updates.pesinYontem ?? 'Nakit' : null,
    ServisDurumu: updates.servisDurumu,
    ...(updates.branchId && updates.branchId > 0 ? { BranchId: updates.branchId } : {}),
    ...(updates.flags
      ? {
          Yeni: Boolean(updates.flags.yeni),
          Eski: Boolean(updates.flags.eski),
          TamirGormus: Boolean(updates.flags.tamirGormus),
          Garantili: Boolean(updates.flags.garantili),
          Garantisiz: Boolean(updates.flags.garantisiz),
          ServisGarantili: Boolean(updates.flags.servisGarantili),
          YedeklemeYapilsin: Boolean(updates.flags.yedekleme),
        }
      : {}),
    ...(updates.parcalar
      ? {
          ToptanciID: parcaList[0]?.toptanciID ?? 0,
          ParcaAdi: parcaList.map((p) => p.parcaAdi).join(', '),
          ParcaAdet: toplamAdet > 0 ? toplamAdet : 1,
          ParcaBirimFiyati: toplamUsd,
          Parcalar: parcaList.map((p) => ({
            ToptanciID: p.toptanciID,
            ToptanciAdi: p.toptanciAdi,
            ParcaAdi: p.parcaAdi,
            Adet: p.adet,
            BirimFiyati: p.birimFiyati,
          })),
        }
      : {}),
  };
  const res = await request<unknown>('PUT', `kayitlicihazlar/${id}`, payload);
  return { ok: res.ok, error: res.error };
}

export async function getTeknisyenler(): Promise<string[]> {
  const res = await request<unknown[]>('GET', 'Users/teknisyenler');
  if (!res.ok || !Array.isArray(res.data)) return [];
  return res.data
    .map((x) => (typeof x === 'string' ? x : pickStr((x as AnyRecord) ?? {}, 'fullName', 'FullName')))
    .filter(Boolean);
}

export async function getBayilerDetay(): Promise<CariListeDto[]> {
  const res = await request<AnyRecord[]>('GET', 'Cariler/bayiler-detay');
  if (res.ok && Array.isArray(res.data)) {
    return res.data.map((c) => ({
      cariID: pickNum(c, 'cariID', 'CariID'),
      adSoyadUnvan: pickStr(c, 'adSoyadUnvan', 'AdSoyadUnvan'),
      bayiAdi: pickStr(c, 'bayiAdi', 'BayiAdi'),
      telefon: pickStr(c, 'telefon', 'Telefon'),
      ePosta: pickStr(c, 'ePosta', 'EPosta'),
      adres: pickStr(c, 'adres', 'Adres'),
      bakiye: pickNum(c, 'bakiye', 'Bakiye'),
    }));
  }
  return [];
}

export async function getSiradakiServisNo(): Promise<string> {
  const res = await request<AnyRecord | string>('GET', 'kayitlicihazlar/siradaki-no');
  if (!res.ok || !res.data) return '';
  if (typeof res.data === 'string') return res.data;
  return pickStr(res.data, 'servisNo', 'ServisNo') || pickStr(res.data, 'no', 'No');
}

export async function fiyatOnayBekliyor(
  kayitId: number,
  fiyatBilgisi: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'kayitlicihazlar/fiyat-onay-bekliyor', {
    KayitId: kayitId,
    FiyatBilgisi: fiyatBilgisi,
  });
  return { ok: res.ok, error: res.error };
}

export async function sendServisToDisServis(input: {
  servisId: number;
  isimSoyisim: string;
  cepTelefonu: string;
  marka: string;
  model: string;
  ariza: string;
  yetkiliBayi: string;
  ilgiliTeknisyen: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'DisServis', {
    IsimSoyisim: input.isimSoyisim.trim(),
    CepTelefonu: input.cepTelefonu.replace(/\D/g, ''),
    Marka: input.marka.trim(),
    Model: input.model.trim(),
    Ariza: input.ariza.trim(),
    YetkiliBayi: input.yetkiliBayi.trim(),
    IlgiliTeknisyen: input.ilgiliTeknisyen.trim(),
    KayitTarihi: new Date().toISOString(),
  });
  if (!res.ok) return { ok: false, error: res.error };
  await updateServisDurumu(input.servisId, "Dış Servis'te");
  return { ok: true, error: '' };
}

export async function createToptanci(input: {
  firmaAdi: string;
  telefon?: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Toptanci/kaydet', {
    FirmaAdi: input.firmaAdi.trim(),
    Telefon: (input.telefon ?? '').trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function resetCariBakiye(
  cariId: number
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', `Cariler/${cariId}/sifirla`, {});
  return { ok: res.ok, error: res.error };
}

export async function getCompanySettings(): Promise<{
  ok: boolean;
  data: Record<string, unknown> | null;
}> {
  const res = await request<Record<string, unknown>>('GET', 'Settings/company');
  return { ok: res.ok, data: res.data };
}

export async function saveCompanySettings(
  payload: Record<string, unknown>
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', 'Settings/company', payload);
  return { ok: res.ok, error: res.error };
}

export async function getSmsSettings(): Promise<{
  ok: boolean;
  data: Record<string, unknown> | null;
}> {
  const res = await request<Record<string, unknown>>('GET', 'Settings/sms');
  return { ok: res.ok, data: res.data };
}

export async function saveSmsSettings(
  payload: Record<string, unknown>
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', 'Settings/sms', payload);
  return { ok: res.ok, error: res.error };
}

export async function getWhatsAppStatus(): Promise<{
  ok: boolean;
  connected: boolean;
  gatewayConfigured: boolean;
  state: string;
  phoneNumber: string;
  profileName: string;
  message: string;
}> {
  const res = await request<AnyRecord>('GET', 'WhatsApp/status');
  const d = res.data ?? {};
  return {
    ok: res.ok,
    connected: pickBool(d, 'connected', 'Connected'),
    gatewayConfigured: pickBool(d, 'gatewayConfigured', 'GatewayConfigured', true),
    state: pickStr(d, 'state', 'State', 'close'),
    phoneNumber: pickStr(d, 'phoneNumber', 'PhoneNumber'),
    profileName: pickStr(d, 'profileName', 'ProfileName'),
    message: pickStr(d, 'message', 'Message'),
  };
}

export async function sendWhatsAppTest(phone: string): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'WhatsApp/test', { Phone: phone.trim() });
  return { ok: res.ok, error: res.error };
}

export async function connectWhatsAppQr(): Promise<{
  ok: boolean;
  qrBase64: string;
  pairingCode: string;
  connected: boolean;
  error: string;
}> {
  const res = await request<AnyRecord>('POST', 'WhatsApp/connect', {});
  const d = res.data ?? {};
  return {
    ok: res.ok,
    qrBase64: pickStr(d, 'qrBase64', 'QrBase64'),
    pairingCode: pickStr(d, 'pairingCode', 'PairingCode'),
    connected: pickBool(d, 'connected', 'Connected'),
    error: res.error,
  };
}

export async function disconnectWhatsApp(): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'WhatsApp/disconnect', {});
  return { ok: res.ok, error: res.error };
}

export async function getGunSonuOzet(): Promise<{
  ok: boolean;
  mesaj: string;
  error: string;
}> {
  const res = await request<AnyRecord>('GET', 'Muhasebe/gun-sonu-patron-ozet');
  const d = res.data ?? {};
  return {
    ok: res.ok,
    mesaj: pickStr(d, 'whatsAppMesaj', 'WhatsAppMesaj'),
    error: res.error,
  };
}

export async function addKategori(ad: string): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Stok/KategoriEkle', {
    KategoriAd: ad.trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function addMarka(ad: string): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Stok/MarkaEkle', {
    MarkaAd: ad.trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function sellTelefon(input: {
  id: number;
  musteri: string;
  telefon?: string;
  tcNo?: string;
  satisFiyati: number;
  odemeTuru: string;
  vadeTarihi?: string | null;
  kasayaGelirIsle?: boolean;
  notlar?: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'TelefonEnvanter/satis', {
    EnvanterKayitId: input.id,
    SatisMusteriAdSoyad: input.musteri.trim(),
    SatisMusteriTelefon: (input.telefon ?? '').trim(),
    SatisTcKimlik: (input.tcNo ?? '').trim(),
    SatisFiyati: input.satisFiyati,
    OdemeTuru: input.odemeTuru,
    VadeTarihi: input.vadeTarihi || null,
    KasayaGelirIsle: input.kasayaGelirIsle ?? true,
    SatisNotlari: (input.notlar ?? '').trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function createVeresiyeBorc(input: {
  fullName: string;
  phone: string;
  tutar: number;
  aciklama: string;
}): Promise<{ ok: boolean; error: string }> {
  const custRes = await request<number>('POST', 'Veresiye/customers/get-or-create', {
    FullName: input.fullName.trim(),
    Phone: input.phone.trim(),
  });
  if (!custRes.ok || !custRes.data) {
    return { ok: false, error: custRes.error || 'Müşteri oluşturulamadı.' };
  }
  const due = new Date();
  due.setDate(due.getDate() + 7);
  const debtRes = await request<unknown>('POST', 'Veresiye/debts', {
    CustomerID: custRes.data,
    TotalAmount: input.tutar,
    Description: input.aciklama.trim() || 'Veresiye Kaydı',
    DueDate: due.toISOString(),
  });
  return { ok: debtRes.ok, error: debtRes.error };
}

export async function updateRandevuDurum(
  id: number,
  durum: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'randevu/durum-guncelle', {
    Id: id,
    Durum: durum,
  });
  return { ok: res.ok, error: res.error };
}

export async function getBranchStocks(branchId: number): Promise<AnyRecord[]> {
  const res = await request<AnyRecord[]>('GET', `Branch/stocks?branchId=${branchId}`);
  return res.ok && Array.isArray(res.data) ? res.data : [];
}

export async function getBranchTransfers(): Promise<AnyRecord[]> {
  const res = await request<AnyRecord[]>('GET', 'Branch/transfers?limit=50');
  return res.ok && Array.isArray(res.data) ? res.data : [];
}

function sha256Hex(str: string): string {
  const K = [
    0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
    0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
    0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
    0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
    0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
    0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
    0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
    0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2,
  ];
  const utf8 = unescape(encodeURIComponent(str));
  const bytes: number[] = [];
  for (let i = 0; i < utf8.length; i++) bytes.push(utf8.charCodeAt(i));
  const bitLen = bytes.length * 8;
  bytes.push(0x80);
  while ((bytes.length % 64) !== 56) bytes.push(0);
  for (let i = 7; i >= 0; i--) bytes.push((bitLen / Math.pow(2, i * 8)) & 0xff);

  const H = [0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19];
  const rotr = (n: number, x: number) => (x >>> n) | (x << (32 - n));

  for (let i = 0; i < bytes.length; i += 64) {
    const W: number[] = new Array(64);
    for (let t = 0; t < 16; t++) {
      W[t] = (bytes[i + t * 4] << 24) | (bytes[i + t * 4 + 1] << 16) | (bytes[i + t * 4 + 2] << 8) | bytes[i + t * 4 + 3];
    }
    for (let t = 16; t < 64; t++) {
      const s0 = rotr(7, W[t - 15]) ^ rotr(18, W[t - 15]) ^ (W[t - 15] >>> 3);
      const s1 = rotr(17, W[t - 2]) ^ rotr(19, W[t - 2]) ^ (W[t - 2] >>> 10);
      W[t] = (W[t - 16] + s0 + W[t - 7] + s1) | 0;
    }
    let [a, b, c, d, e, f, g, h] = H;
    for (let t = 0; t < 64; t++) {
      const S1 = rotr(6, e) ^ rotr(11, e) ^ rotr(25, e);
      const ch = (e & f) ^ ((~e) & g);
      const t1 = (h + S1 + ch + K[t] + W[t]) | 0;
      const S0 = rotr(2, a) ^ rotr(13, a) ^ rotr(22, a);
      const maj = (a & b) ^ (a & c) ^ (b & c);
      const t2 = (S0 + maj) | 0;
      h = g; g = f; f = e; e = (d + t1) | 0; d = c; c = b; b = a; a = (t1 + t2) | 0;
    }
    H[0] = (H[0] + a) | 0; H[1] = (H[1] + b) | 0; H[2] = (H[2] + c) | 0; H[3] = (H[3] + d) | 0;
    H[4] = (H[4] + e) | 0; H[5] = (H[5] + f) | 0; H[6] = (H[6] + g) | 0; H[7] = (H[7] + h) | 0;
  }
  return H.map((x) => (x >>> 0).toString(16).padStart(8, '0')).join('');
}

export async function registerAccount(input: {
  fullName: string;
  email: string;
  password: string;
  companyName: string;
  branchName?: string;
  address?: string;
  activationCode?: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>(
    'POST',
    'Auth/register',
    {
      FullName: input.fullName.trim(),
      Email: input.email.trim().toLowerCase(),
      PasswordHash: sha256Hex(input.password),
      CompanyName: input.companyName.trim(),
      BranchName: (input.branchName || 'Merkez').trim(),
      Address: (input.address || '').trim(),
      ActivationCode: (input.activationCode || '').trim(),
    },
    { includeBranch: false }
  );
  return { ok: res.ok, error: res.error };
}

export async function demoLogin(
  name: string,
  phone: string
): Promise<{ ok: boolean; session: UserSession | null; error: string }> {
  const dto = { Name: name.trim(), PhoneNumber: phone.trim() };
  try {
    await request<unknown>('POST', 'DemoLogin/demo-login', dto, {
      includeBranch: false,
    });
  } catch {
    // audit best-effort
  }

  const demoRes = await request<AnyRecord>('POST', 'Auth/demo-login', dto, {
    includeBranch: false,
  });
  if (demoRes.ok && demoRes.data && pickStr(demoRes.data, 'token', 'Token')) {
    const d = demoRes.data;
    return {
      ok: true,
      error: '',
      session: {
        token: pickStr(d, 'token', 'Token'),
        fullName: pickStr(d, 'fullName', 'FullName') || name.trim(),
        role: pickStr(d, 'role', 'Role') || 'Demo',
        userId: pickNum(d, 'userId', 'UserId') || -1,
        companyId: pickNum(d, 'companyId', 'CompanyId'),
        companyName: pickStr(d, 'companyName', 'CompanyName') || 'AlpSoft Demo',
        email: pickStr(d, 'email', 'Email') || 'alpsoft41@gmail.com',
        hasStokTakibi: pickBool(d, 'hasStokTakibi', 'HasStokTakibi', true),
        permissions: pickStr(d, 'permissions', 'Permissions'),
        maxUsers: pickNum(d, 'maxUsers', 'MaxUsers', 5),
        maxBranches: pickNum(d, 'maxBranches', 'MaxBranches', 3),
        activeBranchId: 0,
        activeBranchName: 'Tüm Şubeler',
      },
    };
  }

  return login('alpsoft41@gmail.com', '1234', true);
}

export async function activateStockLicense(
  licenseKey: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Lisans/stok-aktiflestir', {
    LicenseKey: licenseKey.trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function getMusteriOnayBildirimleri(
  companyId: number
): Promise<AnyRecord[]> {
  const ep =
    companyId > 0
      ? `takip/yeni-onay-bildirimleri?companyId=${companyId}`
      : 'takip/yeni-onay-bildirimleri';
  const res = await request<AnyRecord[]>('GET', ep);
  return res.ok && Array.isArray(res.data) ? res.data : [];
}

export async function verifyResetCode(
  email: string,
  code: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>(
    'POST',
    'Auth/verify-reset-code',
    { Email: email.trim().toLowerCase(), Code: code.trim().toUpperCase() },
    { includeBranch: false }
  );
  return { ok: res.ok, error: res.error || 'Doğrulama kodu geçersiz.' };
}

export async function sendResetCode(
  email: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>(
    'POST',
    'Auth/send-reset-code',
    { Email: email.trim().toLowerCase() },
    { includeBranch: false }
  );
  return { ok: res.ok, error: res.error };
}

export async function resetPasswordWithCode(
  email: string,
  code: string,
  newPassword: string
): Promise<{ ok: boolean; error: string }> {
  const cleanEmail = email.trim().toLowerCase();
  const cleanCode = code.trim();
  const ver = await request<unknown>(
    'POST',
    'Auth/verify-reset-code',
    { Email: cleanEmail, Code: cleanCode },
    { includeBranch: false }
  );
  if (!ver.ok) return { ok: false, error: ver.error || 'Doğrulama kodu geçersiz.' };

  const res = await request<unknown>(
    'POST',
    'Auth/reset-password',
    {
      Email: cleanEmail,
      Code: cleanCode,
      PasswordHash: sha256Hex(newPassword),
    },
    { includeBranch: false }
  );
  return { ok: res.ok, error: res.error };
}

export async function createWorker(input: {
  fullName: string;
  email: string;
  password: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Users/workers', {
    FullName: input.fullName.trim(),
    Email: input.email.trim().toLowerCase(),
    Password: input.password,
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteWorker(
  email: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>(
    'DELETE',
    `Users/workers/${encodeURIComponent(email)}`
  );
  if (res.ok || res.status !== 404) return { ok: res.ok, error: res.error };
  const fb = await request<unknown>('DELETE', `Auth/sil/${encodeURIComponent(email)}`);
  return { ok: fb.ok, error: fb.error };
}

export async function getModeller(): Promise<{ id: number; modelAd: string; markaId: number }[]> {
  const res = await request<AnyRecord[]>('GET', 'Stok/modeller');
  if (!res.ok || !Array.isArray(res.data)) return [];
  return res.data.map((m) => ({
    id: pickNum(m, 'id', 'Id'),
    modelAd: pickStr(m, 'modelAd', 'ModelAd'),
    markaId: pickNum(m, 'markaId', 'MarkaId'),
  }));
}

export async function addModel(
  modelAd: string,
  markaId: number
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Stok/ModelEkle', {
    ModelAd: modelAd.trim(),
    MarkaId: markaId,
  });
  return { ok: res.ok, error: res.error };
}

export async function getVeresiyeKismi(): Promise<VeresiyeDebtDto[]> {
  const res = await request<AnyRecord[]>('GET', 'Veresiye/kismi-odemeler');
  if (!res.ok || !Array.isArray(res.data)) return [];
  return res.data.map((k) => ({
    debtID: pickNum(k, 'debtID', 'DebtID'),
    customerID: pickNum(k, 'customerID', 'CustomerID'),
    customerName: pickStr(k, 'musteriAdi', 'MusteriAdi'),
    phone: pickStr(k, 'telefon', 'Telefon'),
    totalAmount: pickNum(k, 'toplamTutar', 'ToplamTutar'),
    paidAmount: pickNum(k, 'odenenTutar', 'OdenenTutar'),
    remainingBalance: pickNum(k, 'kalanBorc', 'KalanBorc'),
    dueDate: pickStr(k, 'vadeTarihi', 'VadeTarihi'),
    description: pickStr(k, 'aciklama', 'Aciklama') || 'Kısmi Ödeme',
    refTag: pickStr(k, 'refTag', 'RefTag'),
  }));
}

export async function getAylikMuhasebeDetay(
  yil: number,
  ay: number
): Promise<{
  ok: boolean;
  ozet: AylikMuhasebeOzetDto;
  toptanciAlimlari: AnyRecord[];
  digerGiderler: AnyRecord[];
  gunlukKasa: AnyRecord[];
  cariAlacaklar: AnyRecord[];
  veresiyeAlacaklar: AnyRecord[];
  error: string;
}> {
  const branchParam =
    currentBranchId > 0 ? `&branchId=${currentBranchId}` : '';
  const res = await request<AnyRecord>(
    'GET',
    `Muhasebe/aylik?yil=${yil}&ay=${ay}${branchParam}`
  );
  const d = res.data ?? {};
  return {
    ok: res.ok,
    ozet: {
      toplamGelir: pickNum(d, 'toplamGelir', 'ToplamGelir'),
      netKar: pickNum(d, 'netKar', 'NetKar'),
      toptanciGideri: pickNum(d, 'toptanciGideri', 'ToptanciGideri'),
      digerGiderler: pickNum(d, 'digerGiderler', 'DigerGiderler'),
      toplamCariAlacak: pickNum(d, 'toplamCariAlacak', 'ToplamCariAlacak'),
      toplamVeresiyeAlacak: pickNum(
        d,
        'toplamVeresiyeAlacak',
        'ToplamVeresiyeAlacak'
      ),
      genelKalanToptanciBorcu: pickNum(
        d,
        'genelKalanToptanciBorcu',
        'GenelKalanToptanciBorcu'
      ),
    },
    toptanciAlimlari: pick<AnyRecord[]>(d, 'toptanciAlimlari', 'ToptanciAlimlari', []),
    digerGiderler: pick<AnyRecord[]>(d, 'digerGiderlerListesi', 'DigerGiderlerListesi', []),
    gunlukKasa: pick<AnyRecord[]>(d, 'gunlukKasaListesi', 'GunlukKasaListesi', []),
    cariAlacaklar: pick<AnyRecord[]>(d, 'cariAlacaklar', 'CariAlacaklar', []),
    veresiyeAlacaklar: pick<AnyRecord[]>(d, 'veresiyeAlacaklar', 'VeresiyeAlacaklar', []),
    error: res.error,
  };
}

export async function resolveVeresiyeServis(
  phone: string,
  name: string
): Promise<{ ok: boolean; kayitId: number; error: string }> {
  const res = await request<AnyRecord | number>(
    'GET',
    `Veresiye/servis-coz?phone=${encodeURIComponent(phone.trim())}&name=${encodeURIComponent(name.trim())}`
  );
  if (!res.ok || !res.data) return { ok: false, kayitId: 0, error: res.error };
  const kayitId =
    typeof res.data === 'number'
      ? res.data
      : pickNum(res.data, 'kayitId', 'KayitId') || pickNum(res.data, 'id', 'ID');
  return { ok: kayitId > 0, kayitId, error: res.error };
}

export async function updateCari(
  id: number,
  payload: {
    adSoyadUnvan: string;
    yetkiliAdSoyad?: string;
    bayiAdi?: string;
    telefon: string;
    ePosta?: string;
    adres?: string;
    iban?: string;
    vergiDairesi?: string;
    vergiNo?: string;
    odemeTarihiStr?: string;
  }
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `Cariler/${id}`, {
    CariID: id,
    AdSoyadUnvan: payload.adSoyadUnvan.trim(),
    YetkiliAdSoyad: (payload.yetkiliAdSoyad ?? '').trim(),
    BayiAdi: (payload.bayiAdi ?? '').trim(),
    Telefon: payload.telefon.trim(),
    EPosta: (payload.ePosta ?? '').trim() || 'yok@alpsoft.local',
    Adres: (payload.adres ?? '').trim() || '-',
    Iban: (payload.iban ?? '').trim() || '-',
    VergiDairesi: (payload.vergiDairesi ?? '').trim() || '-',
    VergiNo: (payload.vergiNo ?? '').trim() || '-',
    OdemeTarihiStr: (payload.odemeTarihiStr ?? '').trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteCari(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Cariler/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function deleteCariHareket(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Cariler/hareket/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function kismiOdemeCari(payload: {
  cariId: number;
  hareketIds: number[];
  odenenTutar: number;
  odemeTuru: string;
  kasayaEkle: boolean;
  kalanVadeTarihi?: string | null;
  aciklama?: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Cariler/hareket/kismi-odeme', {
    CariID: payload.cariId,
    HareketIds: payload.hareketIds,
    OdenenTutar: payload.odenenTutar,
    OdemeTuru: payload.odemeTuru,
    KasayaEkle: payload.kasayaEkle,
    KalanVadeTarihi: payload.kalanVadeTarihi || null,
    Aciklama: payload.aciklama || 'Kısmi Tahsilat',
  });
  return { ok: res.ok, error: res.error };
}

export async function topluOdendiCari(payload: {
  hareketIds: number[];
  odendiMi: boolean;
  kasayaEkle: boolean;
  odemeTuru: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Cariler/hareket/toplu-odendi', {
    HareketIds: payload.hareketIds,
    OdendiMi: payload.odendiMi,
    KasayaEkle: payload.kasayaEkle,
    OdemeTuru: payload.odemeTuru,
  });
  return { ok: res.ok, error: res.error };
}

export async function resolveCariServis(
  hareketId: number,
  cariId: number
): Promise<{ ok: boolean; kayitId: number; error: string }> {
  const res = await request<AnyRecord | number>(
    'GET',
    `Cariler/servis-coz?hareketId=${hareketId}&cariId=${cariId}`
  );
  if (!res.ok || !res.data) return { ok: false, kayitId: 0, error: res.error };
  const kayitId =
    typeof res.data === 'number'
      ? res.data
      : pickNum(res.data, 'kayitId', 'KayitId') || pickNum(res.data, 'id', 'ID');
  return { ok: kayitId > 0, kayitId, error: res.error };
}

export async function updateToptanci(
  id: number,
  payload: { firmaAdi: string; telefon?: string; iban?: string; aciklama?: string }
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Toptanci/kaydet', {
    ID: id,
    FirmaAdi: payload.firmaAdi.trim(),
    Telefon: (payload.telefon ?? '').trim(),
    IBAN: (payload.iban ?? '').trim(),
    Aciklama: (payload.aciklama ?? '').trim(),
    BranchID: currentBranchId > 0 ? currentBranchId : null,
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteToptanci(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Toptanci/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function addToptanciParcaAlim(payload: {
  toptanciId: number;
  parcaAdi: string;
  adet: number;
  birimFiyati: number;
  odenenTutar: number;
  aciklama?: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Toptanci/parcaalim-ekle', {
    ToptanciID: payload.toptanciId,
    ParcaAdi: payload.parcaAdi.trim(),
    Adet: payload.adet,
    BirimFiyati: payload.birimFiyati,
    OdenenTutar: payload.odenenTutar,
    Aciklama: (payload.aciklama ?? '').trim(),
    BranchID: currentBranchId > 0 ? currentBranchId : null,
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteToptanciParcaAlim(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Toptanci/parcaalim/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function updateKategori(id: number, ad: string): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `Kategoriler/${id}`, { Id: id, Ad: ad.trim(), KategoriAd: ad.trim() });
  return { ok: res.ok, error: res.error };
}

export async function deleteKategori(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Kategoriler/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function updateMarka(id: number, ad: string): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `Kategoriler/markalar/${id}`, { Id: id, MarkaAd: ad.trim() });
  return { ok: res.ok, error: res.error };
}

export async function deleteMarka(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Kategoriler/markalar/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function updateModel(id: number, markaId: number, ad: string): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `Kategoriler/modeller/${id}`, { Id: id, MarkaId: markaId, ModelAd: ad.trim() });
  return { ok: res.ok, error: res.error };
}

export async function deleteModel(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Kategoriler/modeller/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function deleteTelefon(id: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `TelefonEnvanter/${id}`);
  return { ok: res.ok, error: res.error };
}

export async function updateTelefon(
  id: number,
  payload: Record<string, unknown>
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `TelefonEnvanter/${id}`, payload);
  return { ok: res.ok, error: res.error };
}

export async function updateBranch(
  branchId: number,
  branchName: string,
  isActive = true
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('PUT', `Branch/${branchId}`, {
    BranchId: branchId,
    BranchName: branchName.trim(),
    IsActive: isActive,
  });
  return { ok: res.ok, error: res.error };
}

export async function deleteBranch(branchId: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('DELETE', `Branch/${branchId}`);
  return { ok: res.ok, error: res.error };
}

export async function setMerkezBranch(branchId: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', `Branch/${branchId}/set-merkez`);
  return { ok: res.ok, error: res.error };
}

export async function transferStock(payload: {
  sourceBranchId: number;
  targetBranchId: number;
  urunId: number;
  quantity: number;
  notes?: string;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Branch/transfer', {
    SourceBranchId: payload.sourceBranchId,
    TargetBranchId: payload.targetBranchId,
    UrunId: payload.urunId,
    Quantity: payload.quantity,
    Notes: (payload.notes ?? '').trim(),
  });
  return { ok: res.ok, error: res.error };
}

export async function receiveTransfer(transferId: number): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Branch/receive-transfer', { TransferId: transferId });
  return { ok: res.ok, error: res.error };
}

export async function getUnassignedCounts(): Promise<{
  servisCount: number;
  toptanciCount: number;
  stokCount: number;
}> {
  const res = await request<AnyRecord>('GET', 'Branch/unassigned-counts');
  const d = res.data ?? {};
  return {
    servisCount: pickNum(d, 'servisCount', 'ServisCount'),
    toptanciCount: pickNum(d, 'toptanciCount', 'ToptanciCount'),
    stokCount: pickNum(d, 'stokCount', 'StokCount'),
  };
}

export async function assignUnassignedRecords(payload: {
  targetBranchId: number;
  assignServis: boolean;
  assignToptanci: boolean;
  assignStok: boolean;
}): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Branch/assign-unassigned', {
    TargetBranchId: payload.targetBranchId,
    AssignServis: payload.assignServis,
    AssignToptanci: payload.assignToptanci,
    AssignStok: payload.assignStok,
  });
  return { ok: res.ok, error: res.error };
}

export async function updateWorkerPermissions(
  userId: number,
  email: string,
  permissions: string
): Promise<{ ok: boolean; error: string }> {
  const res = await request<unknown>('POST', 'Auth/yetki-guncelle', {
    UserId: userId,
    Email: email,
    Permissions: permissions,
  });
  return { ok: res.ok, error: res.error };
}

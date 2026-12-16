export interface UserSession {
  token: string;
  fullName: string;
  role: string;
  userId: number;
  companyId: number;
  companyName: string;
  email: string;
  hasStokTakibi: boolean;
  permissions: string;
  maxUsers: number;
  maxBranches: number;
  activeBranchId: number;
  activeBranchName: string;
}

export interface SavedAccount {
  email: string;
  fullName: string;
  companyName: string;
  role: string;
  lastUsedIso: string;
}

export interface BranchDto {
  branchId: number;
  branchName: string;
  isMerkez: boolean;
  isActive: boolean;
}

export interface DashboardOzet {
  bekleyenServisler: number;
  islemdekiServisler: number;
  bugunTamamlanan: number;
  toplamKayit: number;
}

export interface KayitliCihazDto {
  id: number;
  kayitTarihi: string;
  isimSoyisim: string;
  cepTelefonu: string;
  bayiAdi: string;
  adres?: string;
  ePosta?: string;
  cihazTuru: string;
  marka: string;
  model: string;
  imei?: string;
  arizaAciklamasi: string;
  servisDurumu: string;
  odemeTuru: string;
  servisTeknisyen: string;
  fiyatBilgisi: string;
  yapilanIslem: string;
  ekBilgiler: string;
  sonOdemeTarihi?: string;
  odenenTutar?: number;
  pesinOdemeYontemi?: string;
  branchId?: number;
  branchName?: string;
  yeni?: boolean;
  eski?: boolean;
  tamirGormus?: boolean;
  garantili?: boolean;
  garantisiz?: boolean;
  servisGarantili?: boolean;
  yedeklemeYapilsin?: boolean;
  parcalar?: ServisParcaItem[];
}

export interface KasaOzetDto {
  toplamGelir: number;
  toplamGider: number;
  netKasa: number;
  nakitNet: number;
  kartNet: number;
  havaleNet: number;
  toplamKar: number;
}

export interface KasaHareketDto {
  id: number;
  tarih: string;
  saatFormatli?: string;
  tip: string;
  kategori: string;
  isim?: string;
  odemeTuru: string;
  tutar: number;
  maliyet?: number;
  kar?: number;
  kayitId?: number;
  aciklama: string;
}

export interface StokUrunDto {
  urunID: number;
  urunAdi: string;
  urunKodu?: string;
  urunTuru?: string;
  barkod: string;
  kategori: string;
  marka: string;
  model?: string;
  toptanciID?: number;
  toptanciAdi?: string;
  aciklama?: string;
  branchId?: number;
  mevcutStok: number;
  kritikStok: number;
  satisFiyati: number;
  alisFiyati: number;
}

export interface CariListeDto {
  cariID: number;
  adSoyadUnvan: string;
  yetkiliAdSoyad?: string;
  bayiAdi: string;
  telefon: string;
  ePosta?: string;
  adres?: string;
  iban?: string;
  vergiDairesi?: string;
  vergiNo?: string;
  odemeTarihiStr?: string;
  toplamIsSayisi?: number;
  toplamIsTutari?: number;
  toplamOdemeTutari?: number;
  bakiye: number;
}

export interface ToptanciListeDto {
  id: number;
  firmaAdi: string;
  telefon: string;
  guncelBorc: number;
}

export interface SatisKalem {
  urunId: number;
  urunAdi: string;
  miktar: number;
  birimSatisFiyati: number;
}

export interface CariHareketDto {
  hareketID: number;
  cariID: number;
  islemTipi: string;
  tutar: number;
  odemeTuru: string;
  aciklama: string;
  islemTarihi: string;
  odemeTarihi?: string;
  vadeTarihi?: string;
  odendiMi: boolean;
}

export interface VeresiyeOzetDto {
  toplamAcikBorc: number;
  buAyTahsilat: number;
}

export interface VeresiyeDebtDto {
  debtID: number;
  customerID: number;
  customerName: string;
  phone: string;
  totalAmount: number;
  paidAmount: number;
  remainingBalance: number;
  dueDate?: string;
  transactionDate?: string;
  status?: string;
  description: string;
  refTag: string;
}

export interface AylikMuhasebeOzetDto {
  toplamGelir: number;
  netKar: number;
  toptanciGideri: number;
  digerGiderler: number;
  toplamCariAlacak: number;
  toplamVeresiyeAlacak: number;
  genelKalanToptanciBorcu?: number;
}

export interface DisServisDto {
  id: number;
  kayitTarihi: string;
  isimSoyisim: string;
  cepTelefonu: string;
  bayiAdi: string;
  yetkiliBayi: string;
  ilgiliTeknisyen: string;
  marka: string;
  model: string;
  ariza: string;
  durum: string;
  fiyat: number;
}

export interface RandevuDto {
  id: number;
  musteriAdi: string;
  telefon: string;
  cihazOzet: string;
  marka: string;
  model: string;
  islemTuru: string;
  notlar: string;
  randevuTarihi: string;
  randevuSaati: string;
  durum: string;
}

export interface RandevuAyarDto {
  companyId: number;
  address: string;
  baslangicSaati: string;
  bitisSaati: string;
  randevuAraligiDk: number;
  calismaGunleri: string;
  ayniSaatteMaksimum: number;
  aktif: boolean;
  otoOnay: boolean;
}

export interface TelefonEnvanterDto {
  id: number;
  marka: string;
  model: string;
  imei: string;
  renk?: string;
  hafiza?: string;
  ram?: string;
  garantiDurumu?: string;
  pilSagligi?: string;
  kozmetikDurum?: string;
  adet?: number;
  alisFiyati: number;
  satisFiyati: number;
  alisDurumu: number;
  kimdenAlindi?: string;
  saticiTelefon?: string;
  tcKimlik?: string;
  satisMusteri?: string;
  satisTarihi?: string;
  notlar?: string;
  fotoBase64?: string;
}

export interface ServisParcaItem {
  toptanciID: number;
  toptanciAdi: string;
  parcaAdi: string;
  adet: number;
  birimFiyati: number;
}

export interface StokMalAlimKayitDto {
  id: number;
  urunAdi: string;
  adet: number;
  birimAlisFiyati: number;
  toptanciAdi: string;
  alimTarihi: string;
  odemeDurumu: string;
}

export interface SatisListeDto {
  id: number;
  urunAdi: string;
  miktar: number;
  birimFiyat?: number;
  toplamTutar: number;
  odemeTuru: string;
  musteriAdSoyad?: string;
  notlar?: string;
  tarih: string;
}

export interface ToptanciParcaAlimDto {
  id: number;
  parcaAdi: string;
  adet: number;
  birimFiyati: number;
  toplamTutar: number;
  odenenTutar: number;
  islemTarihi: string;
}

export interface ToptanciDetayDto {
  id: number;
  firmaAdi: string;
  telefon: string;
  iban: string;
  toplamBorc: number;
  parcaAlimlari: ToptanciParcaAlimDto[];
}

export interface BranchSummaryDto {
  branchId: number;
  branchName: string;
  isMerkez: boolean;
  activeServicesCount: number;
  stockCount: number;
  dailyCashBalance: number;
}

export interface WorkerDto {
  id?: number;
  fullName: string;
  email: string;
  role: string;
  permissions?: string;
  allowMobileAccess: boolean;
}

export interface KategoriDto {
  id: number;
  ad: string;
}

export interface MarkaDto {
  id: number;
  markaAd: string;
}


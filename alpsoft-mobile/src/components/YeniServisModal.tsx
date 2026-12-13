import React, { useEffect, useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  KeyboardAvoidingView,
  Linking,
  Modal,
  Platform,
  Pressable,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import {
  BranchDto,
  CariListeDto,
  KayitliCihazDto,
  ServisParcaItem,
  ToptanciListeDto,
} from '../types/api';
import { BarcodeModal } from './BarcodeModal';
import { FisEtiketModal } from './FisEtiketModal';
import { MusteriBildirimModal } from './MusteriBildirimModal';

interface YeniServisModalProps {
  visible: boolean;
  editingServis?: KayitliCihazDto | null;
  onClose: () => void;
  onCreated: () => void;
}

const CIHAZ_TURLERI = ['Cep Telefonu', 'Tablet', 'Bilgisayar / Laptop', 'Akıllı Saat', 'Diğer'];
const DURUMLAR = [
  'Kabul Edildi',
  'Bekliyor',
  'İşlemde',
  'Parça Bekliyor',
  'Fiyat Teklifi Verildi',
  'Fiyat Onayı Bekliyor',
  'Onaylandı - Tamir Aşamasında',
  'Onaylanmadı - İade Edilecek',
  "Dış Servis'te",
  'Tamamlandı',
  'Teslim Edildi',
  'İade Edildi',
];
const ODEMELER = ['Nakit', 'Kredi Kartı', 'Havale / EFT', 'Veresiye', 'Kısmi Ödeme'];

type MusteriSourceTab = 'Tümü' | 'Cari' | 'Servis' | 'Veresiye';
interface UnifiedMusteri {
  key: string;
  source: 'Cari' | 'Servis' | 'Veresiye';
  adSoyad: string;
  telefon: string;
  bayiAdi: string;
  ePosta: string;
  adres: string;
  bakiye?: number;
}

export function YeniServisModal({
  visible,
  editingServis,
  onClose,
  onCreated,
}: YeniServisModalProps) {
  const { session } = useAuth();
  const [isimSoyisim, setIsimSoyisim] = useState('');
  const [cepTelefonu, setCepTelefonu] = useState('');
  const [bayiAdi, setBayiAdi] = useState('');
  const [ePosta, setEPosta] = useState('');
  const [adres, setAdres] = useState('');
  const [kayitTarihiStr, setKayitTarihiStr] = useState('');
  const [kayitSaatiStr, setKayitSaatiStr] = useState('');
  const [siradakiNo, setSiradakiNo] = useState('');
  const [seciliBranchId, setSeciliBranchId] = useState<number>(session?.activeBranchId || 0);
  const [branches, setBranches] = useState<BranchDto[]>([]);
  const [branchPickerOpen, setBranchPickerOpen] = useState(false);

  const [cihazTuru, setCihazTuru] = useState(CIHAZ_TURLERI[0]);
  const [marka, setMarka] = useState('');
  const [model, setModel] = useState('');
  const [imei, setImei] = useState('');
  const [ariza, setAriza] = useState('');
  const [yapilanIslem, setYapilanIslem] = useState('');
  const [ekBilgiler, setEkBilgiler] = useState('');
  const [fiyatBilgisi, setFiyatBilgisi] = useState('');
  const [odemeTuru, setOdemeTuru] = useState(ODEMELER[0]);
  const [pesinOdenen, setPesinOdenen] = useState('');
  const [pesinYontem, setPesinYontem] = useState('Nakit');
  const [sonOdemeTarihiStr, setSonOdemeTarihiStr] = useState('');
  const [servisDurumu, setServisDurumu] = useState(DURUMLAR[0]);
  const [teknisyen, setTeknisyen] = useState(session?.fullName || '');
  const [teknisyenler, setTeknisyenler] = useState<string[]>([]);
  const [tekPickerOpen, setTekPickerOpen] = useState(false);

  const [flags, setFlags] = useState({
    yeni: false,
    eski: false,
    tamirGormus: false,
    garantili: false,
    garantisiz: false,
    servisGarantili: false,
    yedekleme: false,
  });

  const [toptancilar, setToptancilar] = useState<ToptanciListeDto[]>([]);
  const [seciliTop, setSeciliTop] = useState<ToptanciListeDto | null>(null);
  const [topPickerOpen, setTopPickerOpen] = useState(false);
  const [topQuery, setTopQuery] = useState('');
  const [parcaAdi, setParcaAdi] = useState('');
  const [parcaAdet, setParcaAdet] = useState('1');
  const [parcaUsd, setParcaUsd] = useState('');
  const [parcalar, setParcalar] = useState<ServisParcaItem[]>([]);
  const [usdKur, setUsdKur] = useState(38.5);
  const [saving, setSaving] = useState(false);
  const [scannerOpen, setScannerOpen] = useState(false);

  // Gelişmiş Müşteri Arama Rehberi
  const [musteriPickerOpen, setMusteriPickerOpen] = useState(false);
  const [musteriTab, setMusteriTab] = useState<MusteriSourceTab>('Tümü');
  const [musteriQuery, setMusteriQuery] = useState('');
  const [unifiedMusteriler, setUnifiedMusteriler] = useState<UnifiedMusteri[]>([]);

  // Bayi seçici
  const [bayiler, setBayiler] = useState<CariListeDto[]>([]);
  const [bayiPickerOpen, setBayiPickerOpen] = useState(false);

  // Dış Servis Sevk Popup
  const [disServisOpen, setDisServisOpen] = useState(false);
  const [disBayi, setDisBayi] = useState('');
  const [disTeknisyen, setDisTeknisyen] = useState('');

  // Fiş / Etiket / Bildirim alt modalları (düzenleme modunda)
  const [bildirimOpen, setBildirimOpen] = useState(false);
  const [fisMode, setFisMode] = useState<'fis' | 'etiket' | null>(null);

  const applyServisDtoToForm = (s: KayitliCihazDto) => {
    setIsimSoyisim(s.isimSoyisim || '');
    setCepTelefonu(s.cepTelefonu || '');
    setBayiAdi(s.bayiAdi || '');
    setEPosta(s.ePosta || '');
    setAdres(s.adres || '');
    setCihazTuru(s.cihazTuru || CIHAZ_TURLERI[0]);
    setMarka(s.marka || '');
    setModel(s.model || '');
    setImei(s.imei || '');
    setAriza(s.arizaAciklamasi || '');
    setYapilanIslem(s.yapilanIslem || '');
    setEkBilgiler(s.ekBilgiler || '');
    setFiyatBilgisi(s.fiyatBilgisi || '');
    setOdemeTuru(s.odemeTuru || ODEMELER[0]);
    setPesinOdenen(s.odenenTutar && s.odenenTutar > 0 ? String(s.odenenTutar) : '');
    setPesinYontem(s.pesinOdemeYontemi || 'Nakit');
    setServisDurumu(s.servisDurumu || DURUMLAR[0]);
    setTeknisyen(s.servisTeknisyen || session?.fullName || '');
    setSeciliBranchId(s.branchId || session?.activeBranchId || 0);
    if (s.kayitTarihi) {
      const dt = new Date(s.kayitTarihi);
      if (!isNaN(dt.getTime())) {
        setKayitTarihiStr(dt.toISOString().slice(0, 10));
        setKayitSaatiStr(
          `${String(dt.getHours()).padStart(2, '0')}:${String(dt.getMinutes()).padStart(2, '0')}`
        );
      }
    }
    if (s.sonOdemeTarihi && new Date(s.sonOdemeTarihi).getFullYear() > 2000) {
      setSonOdemeTarihiStr(new Date(s.sonOdemeTarihi).toISOString().slice(0, 10));
    } else {
      setSonOdemeTarihiStr('');
    }
    setFlags({
      yeni: Boolean(s.yeni),
      eski: Boolean(s.eski),
      tamirGormus: Boolean(s.tamirGormus),
      garantili: Boolean(s.garantili),
      garantisiz: Boolean(s.garantisiz),
      servisGarantili: Boolean(s.servisGarantili),
      yedekleme: Boolean(s.yedeklemeYapilsin),
    });
    setParcalar(s.parcalar ?? []);
  };

  useEffect(() => {
    if (!visible) return;
    const now = new Date();
    if (editingServis) {
      applyServisDtoToForm(editingServis);
      api.getServisDetay(editingServis.id).then((res) => {
        if (res.ok && res.data) applyServisDtoToForm({ ...editingServis, ...res.data });
      });
    } else {
      setIsimSoyisim('');
      setCepTelefonu('');
      setBayiAdi('');
      setEPosta('');
      setAdres('');
      setKayitTarihiStr(now.toISOString().slice(0, 10));
      setKayitSaatiStr(
        `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`
      );
      setSeciliBranchId(session?.activeBranchId || 0);
      setCihazTuru(CIHAZ_TURLERI[0]);
      setMarka('');
      setModel('');
      setImei('');
      setAriza('');
      setYapilanIslem('');
      setEkBilgiler('');
      setFiyatBilgisi('');
      setOdemeTuru(ODEMELER[0]);
      setPesinOdenen('');
      setPesinYontem('Nakit');
      const defVade = new Date();
      defVade.setDate(defVade.getDate() + 15);
      setSonOdemeTarihiStr(defVade.toISOString().slice(0, 10));
      setServisDurumu(DURUMLAR[0]);
      setTeknisyen(session?.fullName || '');
      setFlags({
        yeni: false,
        eski: false,
        tamirGormus: false,
        garantili: false,
        garantisiz: false,
        servisGarantili: false,
        yedekleme: false,
      });
      setParcalar([]);
      api.getSiradakiServisNo().then((no) => {
        if (no) setSiradakiNo(no);
      });
    }
    (async () => {
      const [topRes, kur, brRes, tekList, bayList] = await Promise.all([
        api.getToptancilar(),
        api.getUsdKur(),
        api.getBranches(),
        api.getTeknisyenler(),
        api.getBayilerDetay(),
      ]);
      if (topRes.ok) setToptancilar(topRes.data);
      if (kur && kur > 0) setUsdKur(kur);
      if (brRes.ok) setBranches(brRes.data);
      setTeknisyenler(tekList);
      setBayiler(bayList);
    })();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visible, editingServis]);

  const openMusteriRehber = async () => {
    setMusteriQuery('');
    setMusteriTab('Tümü');
    setMusteriPickerOpen(true);
    const [cariRes, srvRes, verRes] = await Promise.all([
      api.getCariler(),
      api.getServisler(),
      api.getVeresiyeData(),
    ]);
    const list: UnifiedMusteri[] = [];
    if (cariRes.ok) {
      cariRes.data.forEach((c) =>
        list.push({
          key: `c-${c.cariID}`,
          source: 'Cari',
          adSoyad: c.adSoyadUnvan,
          telefon: c.telefon,
          bayiAdi: c.bayiAdi,
          ePosta: c.ePosta || '',
          adres: c.adres || '',
          bakiye: c.bakiye,
        })
      );
    }
    if (srvRes.ok) {
      const seen = new Set<string>();
      srvRes.data.forEach((s) => {
        const k = `${s.isimSoyisim}|${s.cepTelefonu}`;
        if (!seen.has(k) && s.isimSoyisim) {
          seen.add(k);
          list.push({
            key: `s-${s.id}`,
            source: 'Servis',
            adSoyad: s.isimSoyisim,
            telefon: s.cepTelefonu,
            bayiAdi: s.bayiAdi,
            ePosta: s.ePosta || '',
            adres: s.adres || '',
          });
        }
      });
    }
    if (verRes.ok) {
      verRes.debts.forEach((v) =>
        list.push({
          key: `v-${v.debtID}`,
          source: 'Veresiye',
          adSoyad: v.customerName,
          telefon: v.phone,
          bayiAdi: '',
          ePosta: '',
          adres: '',
          bakiye: v.remainingBalance,
        })
      );
    }
    setUnifiedMusteriler(list);
  };

  const filteredMusteriler = useMemo(() => {
    const q = musteriQuery.trim().toLowerCase();
    return unifiedMusteriler.filter((m) => {
      if (musteriTab !== 'Tümü' && m.source !== musteriTab) return false;
      if (!q) return true;
      return (
        m.adSoyad.toLowerCase().includes(q) ||
        m.telefon.toLowerCase().includes(q) ||
        m.bayiAdi.toLowerCase().includes(q)
      );
    });
  }, [unifiedMusteriler, musteriTab, musteriQuery]);

  const filteredToptancilar = useMemo(() => {
    const q = topQuery.trim().toLowerCase();
    if (!q) return toptancilar;
    return toptancilar.filter((t) => t.firmaAdi.toLowerCase().includes(q));
  }, [toptancilar, topQuery]);

  const addParca = () => {
    if (!seciliTop) {
      Alert.alert('Uyarı', 'Lütfen önce bir toptancı seçin.');
      return;
    }
    if (!parcaAdi.trim()) {
      Alert.alert('Uyarı', 'Lütfen parça adını girin.');
      return;
    }
    const adet = Math.max(1, parseInt(parcaAdet || '1', 10) || 1);
    const birim = parseFloat((parcaUsd || '0').replace(',', '.')) || 0;
    if (birim <= 0) {
      Alert.alert('Uyarı', 'Geçerli bir birim fiyat ($) girin.');
      return;
    }
    setParcalar((prev) => [
      ...prev,
      {
        toptanciID: seciliTop.id,
        toptanciAdi: seciliTop.firmaAdi,
        parcaAdi: parcaAdi.trim(),
        adet,
        birimFiyati: birim,
      },
    ]);
    setParcaAdi('');
    setParcaAdet('1');
    setParcaUsd('');
  };

  const setVadeGun = (days: number) => {
    const d = new Date();
    d.setDate(d.getDate() + days);
    setSonOdemeTarihiStr(d.toISOString().slice(0, 10));
  };

  const vadeBilgiMetni = useMemo(() => {
    if (!sonOdemeTarihiStr.trim()) return 'Vade belirlenmedi';
    const d = new Date(`${sonOdemeTarihiStr.trim()}T00:00:00`);
    if (isNaN(d.getTime())) return 'Geçersiz tarih formatı (YYYY-AA-GG)';
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const diff = Math.round((d.getTime() - today.getTime()) / (1000 * 60 * 60 * 24));
    return `${diff} gün sonra (${d.toLocaleDateString('tr-TR')})`;
  }, [sonOdemeTarihiStr]);

  const ucretTl = parseFloat((fiyatBilgisi || '0').replace(',', '.')) || 0;
  const pesinTl = parseFloat((pesinOdenen || '0').replace(',', '.')) || 0;
  const kismiKalan = Math.max(0, ucretTl - pesinTl);

  const buildKayitTarihiIso = () => {
    const datePart = /^\d{4}-\d{2}-\d{2}$/.test(kayitTarihiStr.trim())
      ? kayitTarihiStr.trim()
      : new Date().toISOString().slice(0, 10);
    const timePart = /^\d{2}:\d{2}$/.test(kayitSaatiStr.trim())
      ? kayitSaatiStr.trim()
      : '12:00';
    return `${datePart}T${timePart}:00`;
  };

  const buildVadeIso = () => {
    if (odemeTuru !== 'Veresiye' && odemeTuru !== 'Kısmi Ödeme') return null;
    if (/^\d{4}-\d{2}-\d{2}$/.test(sonOdemeTarihiStr.trim())) {
      return `${sonOdemeTarihiStr.trim()}T00:00:00`;
    }
    const d = new Date();
    d.setDate(d.getDate() + 15);
    return d.toISOString();
  };

  const handleSave = async () => {
    if (!isimSoyisim.trim() || !cepTelefonu.trim()) {
      Alert.alert('Uyarı', 'Müşteri adı ve telefon numarası zorunludur.');
      return;
    }
    if (!marka.trim() || !model.trim() || !ariza.trim()) {
      Alert.alert('Uyarı', 'Marka, model ve arıza açıklaması zorunludur.');
      return;
    }
    setSaving(true);
    const kayitTarihiIso = buildKayitTarihiIso();
    const vadeIso = buildVadeIso();
    const res = editingServis
      ? await api.updateServisFields(editingServis.id, {
          isimSoyisim,
          cepTelefonu,
          bayiAdi,
          ePosta,
          adres,
          kayitTarihi: kayitTarihiIso,
          cihazTuru,
          marka,
          model,
          imei,
          ariza,
          yapilanIslem,
          ekBilgiler,
          teknisyen: teknisyen || session?.fullName || 'Teknisyen',
          fiyatBilgisi,
          odemeTuru,
          sonOdemeTarihi: vadeIso,
          pesinOdenen: pesinTl,
          pesinYontem,
          servisDurumu,
          branchId: seciliBranchId,
          parcalar,
          flags,
        })
      : await api.createServis({
          isimSoyisim,
          cepTelefonu,
          bayiAdi,
          ePosta,
          adres,
          kayitTarihi: kayitTarihiIso,
          cihazTuru,
          marka,
          model,
          imei,
          ariza,
          yapilanIslem,
          ekBilgiler,
          servisDurumu,
          fiyatBilgisi,
          odemeTuru,
          sonOdemeTarihi: vadeIso,
          pesinOdenen: pesinTl,
          pesinYontem,
          teknisyen: teknisyen || session?.fullName || 'Teknisyen',
          branchId: seciliBranchId,
          parcalar,
          flags,
        });
    setSaving(false);

    if (res.ok) {
      onCreated();
      onClose();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const handleCopyKayit = async () => {
    const srvNo = editingServis
      ? `SRV-${String(editingServis.id).padStart(6, '0')}`
      : siradakiNo || 'YENİ';
    const text = `Servis No: ${srvNo}\nMüşteri: ${isimSoyisim} (${cepTelefonu})\nCihaz: ${cihazTuru} - ${marka} ${model}${imei ? ` | IMEI: ${imei}` : ''}\nArıza: ${ariza}\nDurum: ${servisDurumu}\nÜcret: ${fiyatBilgisi || '0'} ₺ (${odemeTuru})`;
    await Share.share({ message: text });
  };

  const handleDelete = () => {
    if (!editingServis) return;
    const srvNo = `SRV-${String(editingServis.id).padStart(6, '0')}`;
    Alert.alert('Kaydı Sil', `${srvNo} kaydı kalıcı olarak silinsin mi?`, [
      { text: 'İptal', style: 'cancel' },
      {
        text: 'Sil',
        style: 'destructive',
        onPress: async () => {
          const res = await api.deleteServis(editingServis.id);
          if (res.ok) {
            onCreated();
            onClose();
          } else {
            Alert.alert('Hata', res.error);
          }
        },
      },
    ]);
  };

  const handleSendDisServis = async () => {
    if (!editingServis) return;
    if (!disBayi.trim()) {
      Alert.alert('Uyarı', 'Dış servis adı/yeri giriniz.');
      return;
    }
    const res = await api.sendServisToDisServis({
      servisId: editingServis.id,
      isimSoyisim,
      cepTelefonu,
      marka,
      model,
      ariza,
      yetkiliBayi: disBayi,
      ilgiliTeknisyen: disTeknisyen || teknisyen,
    });
    if (res.ok) {
      setDisServisOpen(false);
      setServisDurumu("Dış Servis'te");
      Alert.alert('Başarılı', "Cihaz dış servise sevk edildi ve durumu 'Dış Servis'te' yapıldı.");
      onCreated();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const toplamUsd = parcalar.reduce((s, p) => s + p.adet * p.birimFiyati, 0);
  const toplamMaliyetTl = toplamUsd * usdKur;
  const netKar = ucretTl - toplamMaliyetTl;
  const srvBadgeText = editingServis
    ? `SRV-${String(editingServis.id).padStart(6, '0')}`
    : siradakiNo || 'YENİ KAYIT';
  const seciliBranchName =
    branches.find((b) => b.branchId === seciliBranchId)?.branchName ||
    session?.activeBranchName ||
    'Varsayılan Şube';

  const currentSnapshot: KayitliCihazDto | null = editingServis
    ? {
        ...editingServis,
        isimSoyisim,
        cepTelefonu,
        bayiAdi,
        adres,
        ePosta,
        cihazTuru,
        marka,
        model,
        imei,
        arizaAciklamasi: ariza,
        yapilanIslem,
        ekBilgiler,
        fiyatBilgisi,
        odemeTuru,
        servisDurumu,
        servisTeknisyen: teknisyen,
      }
    : null;

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <KeyboardAvoidingView
        style={styles.root}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <View style={styles.header}>
          <View style={{ flex: 1 }}>
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
              <Text style={styles.title}>{srvBadgeText}</Text>
              <View style={styles.modeBadge}>
                <Text style={styles.modeBadgeText}>
                  {editingServis ? 'Düzenleme Modu' : 'Kabul Modu'}
                </Text>
              </View>
            </View>
            <Text style={{ color: COLORS.muted, fontSize: 11, marginTop: 2 }}>
              {kayitTarihiStr} {kayitSaatiStr} · {seciliBranchName}
            </Text>
          </View>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>

        {/* Üst Komut Çubuğu */}
        <ScrollView
          horizontal
          showsHorizontalScrollIndicator={false}
          style={styles.cmdBar}
          contentContainerStyle={{ gap: 8, paddingHorizontal: 16, alignItems: 'center' }}
        >
          <Pressable style={styles.cmdBtn} onPress={() => setBranchPickerOpen(true)}>
            <Ionicons name="business-outline" size={14} color={COLORS.accent} />
            <Text style={styles.cmdText}>{seciliBranchName}</Text>
          </Pressable>
          <Pressable style={styles.cmdBtn} onPress={handleCopyKayit}>
            <Ionicons name="copy-outline" size={14} color={COLORS.info} />
            <Text style={styles.cmdText}>Kopyala</Text>
          </Pressable>
          {editingServis && (
            <>
              <Pressable style={styles.cmdBtn} onPress={() => setDisServisOpen(true)}>
                <Ionicons name="send-outline" size={14} color={COLORS.accent} />
                <Text style={styles.cmdText}>Dış Servis</Text>
              </Pressable>
              <Pressable style={styles.cmdBtn} onPress={() => setFisMode('fis')}>
                <Ionicons name="receipt-outline" size={14} color={COLORS.text} />
                <Text style={styles.cmdText}>Fiş</Text>
              </Pressable>
              <Pressable style={styles.cmdBtn} onPress={() => setFisMode('etiket')}>
                <Ionicons name="pricetag-outline" size={14} color={COLORS.text} />
                <Text style={styles.cmdText}>Etiket</Text>
              </Pressable>
              <Pressable style={styles.cmdBtn} onPress={() => setBildirimOpen(true)}>
                <Ionicons name="chatbubble-outline" size={14} color={COLORS.success} />
                <Text style={styles.cmdText}>Bildir</Text>
              </Pressable>
              <Pressable
                style={[styles.cmdBtn, { borderColor: COLORS.dangerSoft }]}
                onPress={handleDelete}
              >
                <Ionicons name="trash-outline" size={14} color={COLORS.danger} />
                <Text style={[styles.cmdText, { color: COLORS.danger }]}>Sil</Text>
              </Pressable>
            </>
          )}
        </ScrollView>

        <ScrollView contentContainerStyle={styles.body} keyboardShouldPersistTaps="handled">
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
            <Text style={styles.section}>MÜŞTERİ BİLGİLERİ</Text>
            <View style={{ flexDirection: 'row', gap: 12 }}>
              <Pressable onPress={() => setBayiPickerOpen(true)}>
                <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 12 }}>
                  Bayi Seç
                </Text>
              </Pressable>
              <Pressable onPress={openMusteriRehber}>
                <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
                  🔍 Müşteri Ara
                </Text>
              </Pressable>
            </View>
          </View>

          <View style={styles.row}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={kayitTarihiStr}
              onChangeText={setKayitTarihiStr}
              placeholder="Tarih (YYYY-AA-GG)"
              placeholderTextColor={COLORS.dim}
            />
            <TextInput
              style={[styles.input, { width: 100 }]}
              value={kayitSaatiStr}
              onChangeText={setKayitSaatiStr}
              placeholder="SS:DD"
              placeholderTextColor={COLORS.dim}
            />
          </View>

          <TextInput
            style={styles.input}
            value={isimSoyisim}
            onChangeText={setIsimSoyisim}
            placeholder="Müşteri Adı Soyadı *"
            placeholderTextColor={COLORS.dim}
          />
          <TextInput
            style={styles.input}
            value={cepTelefonu}
            onChangeText={setCepTelefonu}
            placeholder="Cep Telefonu *"
            placeholderTextColor={COLORS.dim}
            keyboardType="phone-pad"
          />
          <View style={styles.row}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={bayiAdi}
              onChangeText={setBayiAdi}
              placeholder="Bayi / Kurum Adı"
              placeholderTextColor={COLORS.dim}
            />
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={ePosta}
              onChangeText={setEPosta}
              placeholder="E-Posta Adresi"
              placeholderTextColor={COLORS.dim}
              keyboardType="email-address"
              autoCapitalize="none"
            />
          </View>
          <TextInput
            style={[styles.input, { height: 64, paddingTop: 10 }]}
            value={adres}
            onChangeText={setAdres}
            placeholder="Açık Adres"
            placeholderTextColor={COLORS.dim}
            multiline
            textAlignVertical="top"
          />

          <Text style={styles.section}>CİHAZ & ARIZA</Text>
          <View style={styles.chipRow}>
            {CIHAZ_TURLERI.map((c) => (
              <Pressable
                key={c}
                style={[styles.chip, cihazTuru === c && styles.chipActive]}
                onPress={() => setCihazTuru(c)}
              >
                <Text style={[styles.chipText, cihazTuru === c && { color: COLORS.bg }]}>
                  {c}
                </Text>
              </Pressable>
            ))}
          </View>

          <View style={styles.row}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={marka}
              onChangeText={setMarka}
              placeholder="Marka *"
              placeholderTextColor={COLORS.dim}
            />
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={model}
              onChangeText={setModel}
              placeholder="Model *"
              placeholderTextColor={COLORS.dim}
            />
          </View>

          <View style={{ flexDirection: 'row', gap: 8 }}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={imei}
              onChangeText={setImei}
              placeholder="IMEI / Seri No"
              placeholderTextColor={COLORS.dim}
              keyboardType="number-pad"
            />
            <Pressable style={styles.scanBtn} onPress={() => setScannerOpen(true)}>
              <Ionicons name="barcode-outline" size={20} color={COLORS.bg} />
            </Pressable>
            <Pressable
              style={styles.btkBtn}
              onPress={() =>
                Linking.openURL('https://www.turkiye.gov.tr/imei-sorgulama').catch(() => {})
              }
            >
              <Text style={styles.btkText}>BTK</Text>
            </Pressable>
          </View>

          <TextInput
            style={[styles.input, { height: 76, paddingTop: 10 }]}
            value={ariza}
            onChangeText={setAriza}
            placeholder="Arıza Açıklaması *"
            placeholderTextColor={COLORS.dim}
            multiline
            textAlignVertical="top"
          />
          <TextInput
            style={styles.input}
            value={yapilanIslem}
            onChangeText={setYapilanIslem}
            placeholder="Yapılan İşlem"
            placeholderTextColor={COLORS.dim}
          />
          <TextInput
            style={[styles.input, { height: 64, paddingTop: 10 }]}
            value={ekBilgiler}
            onChangeText={setEkBilgiler}
            placeholder="Ek Notlar (Kilit Parolası, Aksesuarlar vb.)"
            placeholderTextColor={COLORS.dim}
            multiline
            textAlignVertical="top"
          />

          <Text style={styles.section}>CİHAZ & GARANTİ DURUMU</Text>
          <View style={styles.chipRow}>
            {(
              [
                ['yeni', 'Yeni Cihaz'],
                ['eski', 'Eski / Kullanılmış'],
                ['tamirGormus', 'Tamir Görmüş'],
                ['garantili', 'Garantili'],
                ['garantisiz', 'Garantisiz'],
                ['servisGarantili', 'Servis Garantili'],
                ['yedekleme', 'Yedekleme İstendi'],
              ] as const
            ).map(([key, label]) => {
              const active = flags[key];
              return (
                <Pressable
                  key={key}
                  style={[styles.chip, active && styles.chipActive]}
                  onPress={() =>
                    setFlags((prev) => {
                      const nextVal = !prev[key];
                      const next = { ...prev, [key]: nextVal };
                      if (key === 'yeni' && nextVal) next.eski = false;
                      if (key === 'eski' && nextVal) next.yeni = false;
                      if (key === 'garantili' && nextVal) next.garantisiz = false;
                      if (key === 'garantisiz' && nextVal) next.garantili = false;
                      return next;
                    })
                  }
                >
                  <Text style={[styles.chipText, active && { color: COLORS.bg }]}>
                    {active ? '✓ ' : ''}
                    {label}
                  </Text>
                </Pressable>
              );
            })}
          </View>

          <Text style={styles.section}>İLGİLİ TEKNİSYEN</Text>
          <Pressable style={styles.pickerBtn} onPress={() => setTekPickerOpen(true)}>
            <Text style={{ color: teknisyen ? COLORS.text : COLORS.dim, fontSize: 13.5 }}>
              {teknisyen || 'Teknisyen Seçin'}
            </Text>
            <Ionicons name="chevron-down" size={18} color={COLORS.muted} />
          </Pressable>

          <Text style={styles.section}>KULLANILAN PARÇALAR (TOPTANCI STOĞU)</Text>
          <View style={styles.parcaBox}>
            <Pressable style={styles.pickerBtn} onPress={() => setTopPickerOpen(true)}>
              <Text style={{ color: seciliTop ? COLORS.text : COLORS.dim, fontSize: 13.5 }}>
                {seciliTop ? seciliTop.firmaAdi : 'Toptancı Seçin'}
              </Text>
              <Ionicons name="chevron-down" size={18} color={COLORS.muted} />
            </Pressable>
            <TextInput
              style={styles.input}
              value={parcaAdi}
              onChangeText={setParcaAdi}
              placeholder="Parça Adı (örn: iPhone 13 Ekran)"
              placeholderTextColor={COLORS.dim}
            />
            <View style={styles.row}>
              <TextInput
                style={[styles.input, { flex: 1 }]}
                value={parcaAdet}
                onChangeText={setParcaAdet}
                placeholder="Adet"
                placeholderTextColor={COLORS.dim}
                keyboardType="numeric"
              />
              <TextInput
                style={[styles.input, { flex: 1 }]}
                value={parcaUsd}
                onChangeText={setParcaUsd}
                placeholder="Birim Fiyat ($)"
                placeholderTextColor={COLORS.dim}
                keyboardType="decimal-pad"
              />
              <Pressable style={styles.addParcaBtn} onPress={addParca}>
                <Text style={{ color: COLORS.bg, fontWeight: '900', fontSize: 13 }}>+ Ekle</Text>
              </Pressable>
            </View>
            {parcalar.map((p, idx) => (
              <View key={idx} style={styles.parcaItem}>
                <View style={{ flex: 1 }}>
                  <Text style={{ color: COLORS.text, fontWeight: '700', fontSize: 12.5 }}>
                    {p.parcaAdi} ({p.adet} x ${p.birimFiyati.toFixed(2)})
                  </Text>
                  <Text style={{ color: COLORS.muted, fontSize: 11 }}>{p.toptanciAdi}</Text>
                </View>
                <Pressable onPress={() => setParcalar((prev) => prev.filter((_, i) => i !== idx))}>
                  <Ionicons name="trash-outline" size={18} color={COLORS.danger} />
                </Pressable>
              </View>
            ))}
            {parcalar.length > 0 && (
              <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
                Toplam Maliyet: ${toplamUsd.toFixed(2)} (≈ {toplamMaliyetTl.toFixed(0)} ₺) · Net
                Kar: {netKar.toFixed(0)} ₺
              </Text>
            )}
          </View>

          <Text style={styles.section}>ÜCRET, ÖDEME & DURUM</Text>
          <TextInput
            style={styles.input}
            value={fiyatBilgisi}
            onChangeText={setFiyatBilgisi}
            placeholder="Servis Ücreti (₺)"
            placeholderTextColor={COLORS.dim}
            keyboardType="decimal-pad"
          />

          <View style={styles.chipRow}>
            {ODEMELER.map((o) => (
              <Pressable
                key={o}
                style={[styles.chip, odemeTuru === o && styles.chipActive]}
                onPress={() => setOdemeTuru(o)}
              >
                <Text style={[styles.chipText, odemeTuru === o && { color: COLORS.bg }]}>
                  {o}
                </Text>
              </Pressable>
            ))}
          </View>

          {(odemeTuru === 'Kısmi Ödeme' || odemeTuru === 'Veresiye') && (
            <View style={styles.parcaBox}>
              {odemeTuru === 'Kısmi Ödeme' && (
                <>
                  <TextInput
                    style={styles.input}
                    value={pesinOdenen}
                    onChangeText={setPesinOdenen}
                    placeholder="Peşin Alınan Tutar (₺)"
                    placeholderTextColor={COLORS.dim}
                    keyboardType="decimal-pad"
                  />
                  <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
                    Kalan Borç: {kismiKalan.toFixed(2)} ₺
                  </Text>
                  <View style={styles.chipRow}>
                    {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((m) => (
                      <Pressable
                        key={m}
                        style={[styles.chip, pesinYontem === m && styles.chipActive]}
                        onPress={() => setPesinYontem(m)}
                      >
                        <Text
                          style={[styles.chipText, pesinYontem === m && { color: COLORS.bg }]}
                        >
                          {m}
                        </Text>
                      </Pressable>
                    ))}
                  </View>
                </>
              )}

              <Text style={{ color: COLORS.muted, fontSize: 11.5, fontWeight: '700' }}>
                Son Ödeme (Vade) Tarihi · {vadeBilgiMetni}
              </Text>
              <TextInput
                style={styles.input}
                value={sonOdemeTarihiStr}
                onChangeText={setSonOdemeTarihiStr}
                placeholder="YYYY-AA-GG"
                placeholderTextColor={COLORS.dim}
              />
              <View style={{ flexDirection: 'row', gap: 8 }}>
                {[7, 15, 30].map((g) => (
                  <Pressable key={g} style={styles.vadeBtn} onPress={() => setVadeGun(g)}>
                    <Text style={styles.vadeText}>+{g} Gün</Text>
                  </Pressable>
                ))}
              </View>
            </View>
          )}

          <Text style={styles.section}>SERVİS DURUMU</Text>
          <View style={styles.chipRow}>
            {DURUMLAR.map((d) => (
              <Pressable
                key={d}
                style={[styles.chip, servisDurumu === d && styles.chipActive]}
                onPress={() => setServisDurumu(d)}
              >
                <Text style={[styles.chipText, servisDurumu === d && { color: COLORS.bg }]}>
                  {d}
                </Text>
              </Pressable>
            ))}
          </View>

          <Pressable
            style={[styles.saveBtn, saving && { opacity: 0.7 }]}
            disabled={saving}
            onPress={handleSave}
          >
            {saving ? (
              <ActivityIndicator color={COLORS.bg} />
            ) : (
              <Text style={styles.saveText}>
                {editingServis ? 'Değişiklikleri Kaydet' : 'Servis Kaydını Oluştur'}
              </Text>
            )}
          </Pressable>
        </ScrollView>

        {/* Toptancı Seçici (Kaydırılabilir & Aramalı) */}
        <Modal
          visible={topPickerOpen}
          transparent
          animationType="fade"
          onRequestClose={() => setTopPickerOpen(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setTopPickerOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Toptancı Seçin</Text>
              <TextInput
                style={styles.input}
                value={topQuery}
                onChangeText={setTopQuery}
                placeholder="Toptancı ara..."
                placeholderTextColor={COLORS.dim}
              />
              <ScrollView style={{ maxHeight: 300 }}>
                {filteredToptancilar.map((t) => (
                  <Pressable
                    key={t.id}
                    style={[styles.modalRow, { marginTop: 6 }]}
                    onPress={() => {
                      setSeciliTop(t);
                      setTopPickerOpen(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>{t.firmaAdi}</Text>
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        {/* Şube Seçici */}
        <Modal
          visible={branchPickerOpen}
          transparent
          animationType="fade"
          onRequestClose={() => setBranchPickerOpen(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setBranchPickerOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Şube Seçin</Text>
              <ScrollView style={{ maxHeight: 300 }}>
                {branches.map((b) => (
                  <Pressable
                    key={b.branchId}
                    style={[styles.modalRow, { marginTop: 6 }]}
                    onPress={() => {
                      setSeciliBranchId(b.branchId);
                      setBranchPickerOpen(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>
                      {b.branchName} {b.isMerkez ? '(Merkez)' : ''}
                    </Text>
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        {/* Teknisyen Seçici */}
        <Modal
          visible={tekPickerOpen}
          transparent
          animationType="fade"
          onRequestClose={() => setTekPickerOpen(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setTekPickerOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>İlgili Teknisyen</Text>
              <TextInput
                style={styles.input}
                value={teknisyen}
                onChangeText={setTeknisyen}
                placeholder="Veya elle yazın..."
                placeholderTextColor={COLORS.dim}
              />
              <ScrollView style={{ maxHeight: 260 }}>
                {teknisyenler.map((tk) => (
                  <Pressable
                    key={tk}
                    style={[styles.modalRow, { marginTop: 6 }]}
                    onPress={() => {
                      setTeknisyen(tk);
                      setTekPickerOpen(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>{tk}</Text>
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        {/* Bayi / Kurum Seçici */}
        <Modal
          visible={bayiPickerOpen}
          transparent
          animationType="fade"
          onRequestClose={() => setBayiPickerOpen(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setBayiPickerOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Bayi / Kurum Seç</Text>
              <ScrollView style={{ maxHeight: 300 }}>
                {bayiler.map((b) => (
                  <Pressable
                    key={b.cariID}
                    style={[styles.modalRow, { marginTop: 6 }]}
                    onPress={() => {
                      setBayiAdi(b.bayiAdi || b.adSoyadUnvan);
                      if (!isimSoyisim.trim()) setIsimSoyisim(b.adSoyadUnvan);
                      if (!cepTelefonu.trim()) setCepTelefonu(b.telefon);
                      if (!ePosta.trim() && b.ePosta) setEPosta(b.ePosta);
                      if (!adres.trim() && b.adres) setAdres(b.adres);
                      setBayiPickerOpen(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>
                      {b.bayiAdi || b.adSoyadUnvan} · {b.telefon}
                    </Text>
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        {/* Gelişmiş Müşteri Arama Rehberi (MusteriSecimWindow) */}
        <Modal
          visible={musteriPickerOpen}
          transparent
          animationType="fade"
          onRequestClose={() => setMusteriPickerOpen(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setMusteriPickerOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Müşteri Ara (Rehber)</Text>
              <ScrollView
                horizontal
                showsHorizontalScrollIndicator={false}
                contentContainerStyle={{ gap: 6, marginVertical: 4 }}
              >
                {(['Tümü', 'Cari', 'Servis', 'Veresiye'] as const).map((tab) => (
                  <Pressable
                    key={tab}
                    style={[styles.chip, musteriTab === tab && styles.chipActive]}
                    onPress={() => setMusteriTab(tab)}
                  >
                    <Text style={[styles.chipText, musteriTab === tab && { color: COLORS.bg }]}>
                      {tab}
                    </Text>
                  </Pressable>
                ))}
              </ScrollView>
              <TextInput
                style={styles.input}
                value={musteriQuery}
                onChangeText={setMusteriQuery}
                placeholder="Ad, telefon veya bayi ara..."
                placeholderTextColor={COLORS.dim}
              />
              <ScrollView style={{ maxHeight: 300 }}>
                {filteredMusteriler.map((m) => (
                  <Pressable
                    key={m.key}
                    style={[styles.modalRow, { marginTop: 6 }]}
                    onPress={() => {
                      setIsimSoyisim(m.adSoyad);
                      setCepTelefonu(m.telefon);
                      if (m.bayiAdi) setBayiAdi(m.bayiAdi);
                      if (m.ePosta) setEPosta(m.ePosta);
                      if (m.adres) setAdres(m.adres);
                      setMusteriPickerOpen(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>
                      [{m.source}] {m.adSoyad} · {m.telefon}
                    </Text>
                    {(m.bakiye !== undefined || m.adres || m.ePosta) && (
                      <Text style={{ color: COLORS.muted, fontSize: 11, marginTop: 2 }}>
                        {m.bakiye !== undefined ? `Bakiye: ${m.bakiye.toFixed(2)} ₺ ` : ''}
                        {m.ePosta ? `· ${m.ePosta} ` : ''}
                        {m.adres ? `· ${m.adres}` : ''}
                      </Text>
                    )}
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        {/* Dış Servise Gönder Popup */}
        <Modal
          visible={disServisOpen}
          transparent
          animationType="fade"
          onRequestClose={() => setDisServisOpen(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setDisServisOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Dış Servise Gönder</Text>
              <TextInput
                style={styles.input}
                value={disBayi}
                onChangeText={setDisBayi}
                placeholder="Dış Servis Adı / Yeri *"
                placeholderTextColor={COLORS.dim}
              />
              <TextInput
                style={styles.input}
                value={disTeknisyen}
                onChangeText={setDisTeknisyen}
                placeholder="İlgili Kişi / Teknisyen"
                placeholderTextColor={COLORS.dim}
              />
              <Pressable style={styles.saveBtn} onPress={handleSendDisServis}>
                <Text style={styles.saveText}>Sevk Et</Text>
              </Pressable>
            </Pressable>
          </Pressable>
        </Modal>

        <BarcodeModal
          visible={scannerOpen}
          onClose={() => setScannerOpen(false)}
          onScanned={(code) => setImei(code)}
        />

        <MusteriBildirimModal
          visible={bildirimOpen}
          servis={currentSnapshot}
          onClose={() => setBildirimOpen(false)}
          onFiyatOnaySent={() => setServisDurumu('Fiyat Onayı Bekliyor')}
        />

        <FisEtiketModal
          visible={fisMode !== null}
          mode={fisMode || 'fis'}
          servis={currentSnapshot}
          onClose={() => setFisMode(null)}
        />
      </KeyboardAvoidingView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 },
  header: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingHorizontal: 18,
    paddingBottom: 10,
    borderBottomWidth: 1,
    borderColor: COLORS.border,
  },
  title: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  modeBadge: {
    backgroundColor: COLORS.infoSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 8,
    paddingVertical: 2,
  },
  modeBadgeText: { color: COLORS.info, fontSize: 10.5, fontWeight: '800' },
  cmdBar: {
    maxHeight: 46,
    borderBottomWidth: 1,
    borderColor: COLORS.border,
    backgroundColor: COLORS.surface,
  },
  cmdBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 5,
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  cmdText: { color: COLORS.text, fontSize: 11.5, fontWeight: '700' },
  body: { padding: 16, gap: 10, paddingBottom: 42 },
  section: { color: COLORS.accent, fontSize: 11, fontWeight: '800', letterSpacing: 1, marginTop: 6 },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 46,
    color: COLORS.text,
    fontSize: 14,
  },
  row: { flexDirection: 'row', gap: 8 },
  chipRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 6 },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 11,
    paddingVertical: 7,
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  scanBtn: {
    width: 46,
    height: 46,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    alignItems: 'center',
    justifyContent: 'center',
  },
  btkBtn: {
    paddingHorizontal: 12,
    height: 46,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.infoSoft,
    borderWidth: 1,
    borderColor: COLORS.info,
    alignItems: 'center',
    justifyContent: 'center',
  },
  btkText: { color: COLORS.info, fontWeight: '900', fontSize: 12 },
  parcaBox: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 12,
    gap: 8,
  },
  pickerBtn: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 42,
  },
  addParcaBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    paddingHorizontal: 14,
    justifyContent: 'center',
    height: 46,
  },
  parcaItem: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 10,
  },
  vadeBtn: {
    flex: 1,
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingVertical: 8,
    alignItems: 'center',
  },
  vadeText: { color: COLORS.accent, fontWeight: '800', fontSize: 12 },
  saveBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 50,
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 10,
  },
  saveText: { color: COLORS.bg, fontWeight: '900', fontSize: 15 },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.72)',
    justifyContent: 'center',
    padding: 20,
  },
  modalCard: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.xl,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 16,
    gap: 8,
  },
  modalTitle: { color: COLORS.accent, fontSize: 15, fontWeight: '800' },
  modalRow: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.md, padding: 12 },
  modalRowText: { color: COLORS.text, fontWeight: '700', fontSize: 13.5 },
});

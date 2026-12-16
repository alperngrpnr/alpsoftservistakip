import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Alert,
  FlatList,
  KeyboardAvoidingView,
  Modal,
  Platform,
  Pressable,
  RefreshControl,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { BarcodeModal } from '../components/BarcodeModal';
import { MalAlimModal } from '../components/MalAlimModal';
import { ModuleKind, ModulesModal } from '../components/ModulesModal';
import {
  BarkodYazdirModal,
  ExcelStokAktarModal,
  SatisFisiModal,
} from '../components/StokAraclarModals';
import { StokUrunEkleModal } from '../components/StokUrunEkleModal';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import {
  CariListeDto,
  SatisKalem,
  SatisListeDto,
  StokMalAlimKayitDto,
  StokUrunDto,
  ToptanciListeDto,
} from '../types/api';

type TabKey = 'stok' | 'alim' | 'satis';

export function StokScreen({
  initialTab,
  initialSubTab,
  onTabHandled,
  onOpenModule,
}: {
  initialTab?: TabKey;
  initialSubTab?: TabKey;
  onTabHandled?: () => void;
  onOpenModule?: (m: ModuleKind) => void;
} = {}) {
  const { session, branchVersion } = useAuth();
  const [tab, setTab] = useState<TabKey>(initialTab || initialSubTab || 'stok');
  const [subModule, setSubModule] = useState<ModuleKind | null>(null);
  const [urunler, setUrunler] = useState<StokUrunDto[]>([]);
  const [alimlar, setAlimlar] = useState<StokMalAlimKayitDto[]>([]);
  const [satislar, setSatislar] = useState<SatisListeDto[]>([]);
  const [toptancilar, setToptancilar] = useState<ToptanciListeDto[]>([]);
  const [usdKur, setUsdKur] = useState(38.5);
  const [bugunSatisUsd, setBugunSatisUsd] = useState(0);

  const [refreshing, setRefreshing] = useState(false);
  const [netError, setNetError] = useState<string | null>(null);
  const [savingCart, setSavingCart] = useState(false);
  const [query, setQuery] = useState('');
  const [onlyCritical, setOnlyCritical] = useState(false);
  const [onlyInStock, setOnlyInStock] = useState(false);
  const [katFilter, setKatFilter] = useState('Tümü');
  const [topFilter, setTopFilter] = useState('Tümü');

  // Modals
  const [scannerOpen, setScannerOpen] = useState(false);
  const [urunEkleOpen, setUrunEkleOpen] = useState(false);
  const [editingUrun, setEditingUrun] = useState<StokUrunDto | null>(null);
  const [malAlimOpen, setMalAlimOpen] = useState(false);
  const [malAlimUrun, setMalAlimUrun] = useState<StokUrunDto | null>(null);
  const [excelOpen, setExcelOpen] = useState(false);
  const [barkodYazdirOpen, setBarkodYazdirOpen] = useState(false);
  const [barkodUrun, setBarkodUrun] = useState<StokUrunDto | null>(null);
  const [araclarOpen, setAraclarOpen] = useState(false);
  const [advSearchOpen, setAdvSearchOpen] = useState(false);
  const [advKat, setAdvKat] = useState('Tümü');
  const [advMarka, setAdvMarka] = useState('Tümü');

  // Hareket Geçmişi Modal
  const [gecmisUrun, setGecmisUrun] = useState<StokUrunDto | null>(null);
  const [gecmisList, setGecmisList] = useState<Record<string, unknown>[]>([]);

  // Hızlı Satış Tekli Modal
  const [hizliSatUrun, setHizliSatUrun] = useState<StokUrunDto | null>(null);
  const [hizliAdet, setHizliAdet] = useState('1');
  const [hizliFiyatUsd, setHizliFiyatUsd] = useState('');
  const [hizliNot, setHizliNot] = useState('');
  const [hizliOdeme, setHizliOdeme] = useState('Nakit');

  // Sepet / Cari Satış
  const [sepet, setSepet] = useState<SatisKalem[]>([]);
  const [cartModal, setCartModal] = useState(false);
  const [odeme, setOdeme] = useState('Nakit');
  const [satisNot, setSatisNot] = useState('');
  const [pesinOdenen, setPesinOdenen] = useState('');
  const [pesinYontem, setPesinYontem] = useState('Nakit');
  const [vadeTarih, setVadeTarih] = useState('');
  const [fisPreviewOpen, setFisPreviewOpen] = useState(false);
  const [cariler, setCariler] = useState<CariListeDto[]>([]);
  const [cariPicker, setCariPicker] = useState(false);
  const [cariSearch, setCariSearch] = useState('');
  const [seciliCari, setSeciliCari] = useState<CariListeDto | null>(null);

  // Alım & Satış Geçmişi Filtreleri
  const [alimQuery, setAlimQuery] = useState('');
  const [alimOnlyOpen, setAlimOnlyOpen] = useState(false);
  const [satisQuery, setSatisQuery] = useState('');
  const [satisStart, setSatisStart] = useState('');
  const [satisEnd, setSatisEnd] = useState('');

  useEffect(() => {
    const next = initialTab || initialSubTab;
    if (next) {
      setTab(next);
      onTabHandled?.();
    }
  }, [initialTab, initialSubTab, onTabHandled]);

  const load = useCallback(async () => {
    setRefreshing(true);
    setNetError(null);
    try {
      const [u, a, s, t, kur, bugun] = await Promise.all([
        api.getStokListele(),
        api.getMalAlimlari(),
        api.getSatisGecmisi(),
        api.getToptancilar(),
        api.getUsdKur(),
        api.getBugunSatislar(),
      ]);
      if (u.ok) setUrunler(u.data);
      else setNetError(u.error || 'Stok verileri yüklenemedi. İnternet bağlantınızı kontrol edin.');
      if (a.ok) setAlimlar(a.data);
      if (s.ok) setSatislar(s.data);
      if (t.ok) setToptancilar(t.data);
      if (kur && kur > 0) setUsdKur(kur);
      if (bugun) {
        const val = Number((bugun as Record<string, unknown>).toplamTutarUsd || (bugun as Record<string, unknown>).ToplamTutarUsd || 0);
        setBugunSatisUsd(val);
      }
    } catch {
      setNetError('Sunucuya bağlanılamadı. Lütfen internet bağlantınızı kontrol edin.');
    }
    setRefreshing(false);
  }, []);

  useEffect(() => {
    load();
  }, [load, session?.activeBranchId, branchVersion]);

  const kategorilerUnique = useMemo(() => {
    const set = new Set<string>(['Tümü']);
    urunler.forEach((u) => u.kategori && set.add(u.kategori));
    return Array.from(set);
  }, [urunler]);

  const markalarUnique = useMemo(() => {
    const set = new Set<string>(['Tümü']);
    urunler.forEach((u) => u.marka && set.add(u.marka));
    return Array.from(set);
  }, [urunler]);

  const kpis = useMemo(() => {
    const toplamEnvanter = urunler.reduce((s, u) => s + Math.max(0, u.mevcutStok), 0);
    const toplamMaliyetUsd = urunler.reduce(
      (s, u) => s + Math.max(0, u.mevcutStok) * u.alisFiyati,
      0
    );
    const kritikCount = urunler.filter((u) => u.mevcutStok <= u.kritikStok).length;
    return { toplamEnvanter, toplamMaliyetUsd, kritikCount };
  }, [urunler]);

  const filteredUrunler = useMemo(() => {
    const q = query.trim().toLowerCase();
    return urunler.filter((u) => {
      if (onlyCritical && u.mevcutStok > u.kritikStok) return false;
      if (onlyInStock && u.mevcutStok <= 0) return false;
      if (katFilter !== 'Tümü' && u.kategori !== katFilter) return false;
      if (topFilter !== 'Tümü' && u.toptanciAdi !== topFilter) return false;
      if (!q) return true;
      return (
        u.urunAdi.toLowerCase().includes(q) ||
        (u.barkod || '').toLowerCase().includes(q) ||
        (u.urunKodu || '').toLowerCase().includes(q) ||
        (u.marka || '').toLowerCase().includes(q) ||
        (u.toptanciAdi || '').toLowerCase().includes(q)
      );
    });
  }, [urunler, query, onlyCritical, onlyInStock, katFilter, topFilter]);

  const addToCart = (u: StokUrunDto, customPriceUsd?: number) => {
    if (u.mevcutStok <= 0) {
      Alert.alert('Stok Yetersiz', `${u.urunAdi} stokta tükenmiş. Eksi stoğa düşerek sepete eklensin mi?`, [
        { text: 'İptal', style: 'cancel' },
        { text: 'Ekle', onPress: () => forceAddToCart(u, customPriceUsd) },
      ]);
      return;
    }
    forceAddToCart(u, customPriceUsd);
  };

  const forceAddToCart = (u: StokUrunDto, customPriceUsd?: number) => {
    setSepet((prev) => {
      const idx = prev.findIndex((x) => x.urunId === u.urunID);
      if (idx >= 0) {
        if (prev[idx].miktar >= u.mevcutStok && u.mevcutStok > 0) {
          Alert.alert('Stok Sınırı', `Mevcut stok (${u.mevcutStok}) adedini aşamazsınız.`);
          return prev;
        }
        const copy = [...prev];
        copy[idx] = { ...copy[idx], miktar: copy[idx].miktar + 1 };
        return copy;
      }
      return [
        ...prev,
        {
          urunId: u.urunID,
          urunAdi: u.urunAdi,
          miktar: 1,
          birimSatisFiyati: customPriceUsd ?? u.satisFiyati,
        },
      ];
    });
  };

  const handleBarcodeSubmit = (code: string) => {
    const clean = code.trim().toLowerCase();
    const match = urunler.find(
      (u) =>
        (u.barkod || '').toLowerCase() === clean ||
        (u.urunKodu || '').toLowerCase() === clean
    );
    if (match) {
      addToCart(match);
      Alert.alert('Sepete Eklendi', `${match.urunAdi} sepete eklendi.`);
    } else {
      setQuery(code);
    }
  };

  const openCariPicker = async () => {
    const res = await api.getCariler();
    if (res.ok) setCariler(res.data);
    setCariSearch('');
    setCariPicker(true);
  };

  const openUrunGecmis = async (u: StokUrunDto) => {
    setGecmisUrun(u);
    const list = await api.getUrunHareketleri(u.urunID);
    setGecmisList(list);
  };

  const openRowMenu = (u: StokUrunDto) => {
    Alert.alert(u.urunAdi, `Stok: ${u.mevcutStok} · $${u.satisFiyati.toFixed(2)}`, [
      {
        text: 'Düzenle',
        onPress: () => {
          setEditingUrun(u);
          setUrunEkleOpen(true);
        },
      },
      {
        text: 'Barkod Yazdır',
        onPress: () => {
          setBarkodUrun(u);
          setBarkodYazdirOpen(true);
        },
      },
      {
        text: 'Ürünü Sil',
        style: 'destructive',
        onPress: () =>
          Alert.alert('Ürünü Sil', `${u.urunAdi} silinsin mi?`, [
            { text: 'İptal', style: 'cancel' },
            {
              text: 'Sil',
              style: 'destructive',
              onPress: async () => {
                const r = await api.deleteStokUrun(u.urunID);
                if (r.ok) await load();
                else Alert.alert('Hata', r.error);
              },
            },
          ]),
      },
      { text: 'Kapat', style: 'cancel' },
    ]);
  };

  const submitCart = async () => {
    if (sepet.length === 0 || savingCart) return;
    let vadeToSend = vadeTarih;
    if (seciliCari && (odeme === 'Veresiye' || odeme === 'Kısmi Ödeme') && !vadeToSend.trim()) {
      const d = new Date();
      d.setDate(d.getDate() + 15);
      vadeToSend = d.toISOString().slice(0, 10);
      setVadeTarih(vadeToSend);
    }
    setSavingCart(true);
    const res = await api.completeSatis({
      kalemler: sepet,
      odemeTuru: odeme,
      cari: seciliCari,
      aciklama: satisNot,
      pesinOdenen: parseFloat((pesinOdenen || '0').replace(',', '.')) || 0,
      pesinYontem,
      sonOdemeTarihi: vadeToSend ? `${vadeToSend}T00:00:00` : null,
    });
    setSavingCart(false);
    if (res.ok) {
      setSepet([]);
      setCartModal(false);
      setSeciliCari(null);
      setSatisNot('');
      Alert.alert('Başarılı', 'Satış kaydedildi.');
      await load();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const sepetToplamUsd = sepet.reduce((s, x) => s + x.miktar * x.birimSatisFiyati, 0);
  const sepetToplamTl = sepetToplamUsd * usdKur;

  const filteredAlimlar = useMemo(() => {
    const q = alimQuery.trim().toLowerCase();
    return alimlar.filter((a) => {
      if (alimOnlyOpen && a.odemeDurumu !== 'Açık Hesap' && a.odemeDurumu !== 'Kısmi Ödeme') {
        return false;
      }
      if (!q) return true;
      return `${a.urunAdi} ${a.toptanciAdi}`.toLowerCase().includes(q);
    });
  }, [alimlar, alimQuery, alimOnlyOpen]);

  const filteredSatislar = useMemo(() => {
    const q = satisQuery.trim().toLowerCase();
    return satislar.filter((s) => {
      const d = (s.tarih || '').slice(0, 10);
      if (satisStart.trim() && d < satisStart.trim()) return false;
      if (satisEnd.trim() && d > satisEnd.trim()) return false;
      if (!q) return true;
      return `${s.urunAdi} ${s.musteriAdSoyad || ''} ${s.odemeTuru}`.toLowerCase().includes(q);
    });
  }, [satislar, satisQuery, satisStart, satisEnd]);

  return (
    <View style={styles.root}>
      {/* Başlık + Araçlar + Ekle */}
      <View style={styles.headerRow}>
        <Text style={styles.title}>Stok & Satış</Text>
        <View style={{ flexDirection: 'row', gap: 6, alignItems: 'center' }}>
          <Pressable style={styles.hdrBtn} onPress={() => setAraclarOpen(true)}>
            <Ionicons name="construct-outline" size={14} color={COLORS.info} />
            <Text style={[styles.hdrBtnText, { color: COLORS.info }]}>Araçlar</Text>
          </Pressable>
          <Pressable
            style={[styles.hdrBtn, { backgroundColor: COLORS.accent, borderColor: COLORS.accent }]}
            onPress={() => {
              setEditingUrun(null);
              setUrunEkleOpen(true);
            }}
          >
            <Text style={[styles.hdrBtnText, { color: COLORS.bg }]}>+ Ürün</Text>
          </Pressable>
          <Pressable
            style={styles.hdrBtn}
            onPress={() => {
              setMalAlimUrun(null);
              setMalAlimOpen(true);
            }}
          >
            <Text style={styles.hdrBtnText}>+ Mal Al</Text>
          </Pressable>
        </View>
      </View>

      {/* Sekmeler */}
      <View style={styles.tabRow}>
        {(
          [
            ['stok', `Stok (${urunler.length})`],
            ['alim', `Mal Alımları (${alimlar.length})`],
            ['satis', `Satış Geçmişi (${satislar.length})`],
          ] as const
        ).map(([k, lbl]) => (
          <Pressable
            key={k}
            style={[styles.tabPill, tab === k && styles.tabPillActive]}
            onPress={() => setTab(k)}
          >
            <Text style={[styles.tabText, tab === k && { color: COLORS.bg }]}>{lbl}</Text>
          </Pressable>
        ))}
      </View>

      {netError && (
        <View style={{ backgroundColor: 'rgba(239,68,68,0.14)', borderColor: 'rgba(239,68,68,0.4)', borderWidth: 1, borderRadius: 12, padding: 10, marginHorizontal: 14, marginBottom: 8, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
          <Text style={{ color: '#FCA5A5', fontSize: 12, fontWeight: '700', flex: 1 }}>⚠️ {netError}</Text>
          <Pressable
            style={{ backgroundColor: '#EF4444', paddingHorizontal: 12, paddingVertical: 6, borderRadius: 8 }}
            onPress={load}
          >
            <Text style={{ color: '#FFF', fontSize: 11.5, fontWeight: '800' }}>Tekrar Dene</Text>
          </Pressable>
        </View>
      )}

      {/* STOK SEKMESİ */}
      {tab === 'stok' && (
        <>
          {/* 4'lü KPI Şeridi */}
          <View style={styles.kpiRow}>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>ENVANTER</Text>
              <Text style={[styles.kpiVal, { color: COLORS.text }]}>{kpis.toplamEnvanter}</Text>
            </View>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>MALİYET</Text>
              <Text style={[styles.kpiVal, { color: COLORS.accent }]}>
                ${kpis.toplamMaliyetUsd.toFixed(0)}
              </Text>
            </View>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>KRİTİK</Text>
              <Text style={[styles.kpiVal, { color: COLORS.danger }]}>{kpis.kritikCount}</Text>
            </View>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>BUGÜN SATIŞ</Text>
              <Text style={[styles.kpiVal, { color: COLORS.success }]}>
                ${bugunSatisUsd.toFixed(0)}
              </Text>
            </View>
          </View>

          <View style={styles.searchRow}>
            <View style={styles.searchWrap}>
              <Ionicons name="search" size={18} color={COLORS.dim} />
              <TextInput
                style={styles.searchInput}
                value={query}
                onChangeText={setQuery}
                onSubmitEditing={() => query.trim() && handleBarcodeSubmit(query)}
                placeholder="Ürün, barkod (Enter ile ekle), marka..."
                placeholderTextColor={COLORS.dim}
              />
            </View>
            <Pressable style={styles.scanBtn} onPress={() => setScannerOpen(true)}>
              <Ionicons name="barcode-outline" size={22} color={COLORS.bg} />
            </Pressable>
          </View>

          {/* Sarılabilir Araç Çubuğu */}
          <View style={styles.toolsRow}>
            <Pressable style={styles.toolBtn} onPress={() => setAdvSearchOpen(true)}>
              <Text style={styles.toolText}>🔍 Gelişmiş Ara</Text>
            </Pressable>
            <Pressable
              style={[styles.toolBtn, seciliCari && styles.toolBtnActive]}
              onPress={openCariPicker}
            >
              <Text style={[styles.toolText, seciliCari && { color: COLORS.bg }]}>
                {seciliCari ? `Cari: ${seciliCari.adSoyadUnvan}` : 'Cari Satış Seç'}
              </Text>
            </Pressable>
            <Pressable
              style={[styles.toolBtn, onlyInStock && styles.toolBtnActive]}
              onPress={() => setOnlyInStock((p) => !p)}
            >
              <Text style={[styles.toolText, onlyInStock && { color: COLORS.bg }]}>Stokta Var</Text>
            </Pressable>
            <Pressable
              style={[styles.toolBtn, onlyCritical && styles.toolBtnActive]}
              onPress={() => setOnlyCritical((p) => !p)}
            >
              <Text style={[styles.toolText, onlyCritical && { color: COLORS.bg }]}>Kritik</Text>
            </Pressable>
            {(katFilter !== 'Tümü' || topFilter !== 'Tümü' || onlyCritical || onlyInStock || !!query) && (
              <Pressable
                style={[styles.toolBtn, { borderColor: COLORS.danger }]}
                onPress={() => {
                  setKatFilter('Tümü');
                  setTopFilter('Tümü');
                  setOnlyCritical(false);
                  setOnlyInStock(false);
                  setQuery('');
                }}
              >
                <Text style={[styles.toolText, { color: COLORS.danger }]}>Sıfırla</Text>
              </Pressable>
            )}
          </View>

          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            style={{ flexGrow: 0 }}
            contentContainerStyle={{ gap: 6, paddingVertical: 3 }}
          >
            {kategorilerUnique.map((k) => (
              <Pressable
                key={k}
                style={[styles.filterChip, katFilter === k && styles.filterChipActive]}
                onPress={() => setKatFilter(k)}
              >
                <Text style={[styles.filterChipText, katFilter === k && { color: COLORS.bg }]}>
                  {k}
                </Text>
              </Pressable>
            ))}
            {toptancilar.slice(0, 6).map((t) => (
              <Pressable
                key={t.id}
                style={[styles.filterChip, topFilter === t.firmaAdi && styles.filterChipActive]}
                onPress={() => setTopFilter(topFilter === t.firmaAdi ? 'Tümü' : t.firmaAdi)}
              >
                <Text
                  style={[styles.filterChipText, topFilter === t.firmaAdi && { color: COLORS.bg }]}
                >
                  🏢 {t.firmaAdi}
                </Text>
              </Pressable>
            ))}
          </ScrollView>

          <FlatList
            data={filteredUrunler}
            keyExtractor={(u) => String(u.urunID)}
            initialNumToRender={15}
            maxToRenderPerBatch={15}
            windowSize={7}
            removeClippedSubviews={Platform.OS === 'android'}
            contentContainerStyle={{ paddingBottom: sepet.length > 0 ? 150 : 110, gap: 8 }}
            refreshControl={
              <RefreshControl refreshing={refreshing} onRefresh={load} tintColor={COLORS.accent} />
            }
            renderItem={({ item }) => {
              const kritik = item.mevcutStok <= item.kritikStok;
              return (
                <View style={styles.card}>
                  <View style={styles.cardTop}>
                    <View style={{ flex: 1 }}>
                      <Text style={styles.urunAdi}>{item.urunAdi}</Text>
                      <Text style={styles.meta}>
                        {item.barkod || item.urunKodu || '-'} · {item.kategori}
                        {item.marka ? ` · ${item.marka}` : ''}
                        {item.model ? ` ${item.model}` : ''}
                      </Text>
                      {!!item.toptanciAdi && (
                        <Text style={styles.meta}>Tedarikçi: {item.toptanciAdi}</Text>
                      )}
                    </View>
                    <View style={{ alignItems: 'flex-end' }}>
                      <Text style={[styles.stokBadge, kritik && { color: COLORS.danger }]}>
                        {item.mevcutStok} adet
                      </Text>
                      <Text style={styles.fiyatUsd}>${item.satisFiyati.toFixed(2)}</Text>
                      <Text style={styles.fiyatTl}>
                        ≈ {(item.satisFiyati * usdKur).toFixed(0)} ₺
                      </Text>
                    </View>
                  </View>

                  <View style={styles.cardActions}>
                    <Pressable
                      style={styles.qtyMini}
                      onPress={async () => {
                        await api.hizliStokDegistir(item.urunID, -1);
                        await load();
                      }}
                    >
                      <Text style={styles.qtyMiniText}>-</Text>
                    </Pressable>
                    <Pressable
                      style={styles.qtyMini}
                      onPress={async () => {
                        await api.hizliStokDegistir(item.urunID, 1);
                        await load();
                      }}
                    >
                      <Text style={styles.qtyMiniText}>+</Text>
                    </Pressable>
                    <Pressable
                      style={styles.cardActBtn}
                      onPress={() => {
                        setMalAlimUrun(item);
                        setMalAlimOpen(true);
                      }}
                    >
                      <Text style={styles.cardActText}>Mal Al</Text>
                    </Pressable>
                    <Pressable
                      style={[styles.cardActBtn, { backgroundColor: COLORS.accentSoft }]}
                      onPress={() => {
                        setHizliSatUrun(item);
                        setHizliAdet('1');
                        setHizliFiyatUsd(String(item.satisFiyati));
                        setHizliNot('');
                        setHizliOdeme('Nakit');
                      }}
                    >
                      <Text style={[styles.cardActText, { color: COLORS.accent }]}>Hızlı Sat</Text>
                    </Pressable>
                    <Pressable
                      style={styles.cardActBtn}
                      onPress={() => addToCart(item)}
                    >
                      <Text style={[styles.cardActText, { color: COLORS.success }]}>+ Sepet</Text>
                    </Pressable>
                    <Pressable style={styles.cardActBtn} onPress={() => openUrunGecmis(item)}>
                      <Text style={[styles.cardActText, { color: COLORS.info }]}>Geçmiş</Text>
                    </Pressable>
                    <Pressable style={styles.qtyMini} onPress={() => openRowMenu(item)}>
                      <Text style={styles.qtyMiniText}>⋯</Text>
                    </Pressable>
                  </View>
                </View>
              );
            }}
          />

          {sepet.length > 0 && (
            <Pressable style={styles.cartBar} onPress={() => setCartModal(true)}>
              <View>
                <Text style={styles.cartTitle}>
                  Sepet ({sepet.reduce((s, x) => s + x.miktar, 0)} ürün)
                  {seciliCari ? ` · ${seciliCari.adSoyadUnvan}` : ''}
                </Text>
                <Text style={styles.cartSub}>
                  ${sepetToplamUsd.toFixed(2)} (≈ {sepetToplamTl.toFixed(0)} ₺)
                </Text>
              </View>
              <Text style={styles.cartBtn}>Satışı Tamamla ›</Text>
            </Pressable>
          )}
        </>
      )}

      {/* MAL ALIMLARI SEKMESİ */}
      {tab === 'alim' && (
        <>
          <View style={{ flexDirection: 'row', gap: 6, alignItems: 'center' }}>
            <TextInput
              style={[styles.input, { flex: 1, height: 38 }]}
              value={alimQuery}
              onChangeText={setAlimQuery}
              placeholder="Ürün veya toptancı ara..."
              placeholderTextColor={COLORS.dim}
            />
            <Pressable
              style={[styles.toolBtn, alimOnlyOpen && styles.toolBtnActive]}
              onPress={() => setAlimOnlyOpen((p) => !p)}
            >
              <Text style={[styles.toolText, alimOnlyOpen && { color: COLORS.bg }]}>
                Açık Borçlar
              </Text>
            </Pressable>
          </View>
          <FlatList
            data={filteredAlimlar}
            keyExtractor={(a) => String(a.id)}
            initialNumToRender={15}
            maxToRenderPerBatch={15}
            windowSize={7}
            removeClippedSubviews={Platform.OS === 'android'}
            contentContainerStyle={{ paddingBottom: 110, gap: 8 }}
            refreshControl={
              <RefreshControl refreshing={refreshing} onRefresh={load} tintColor={COLORS.accent} />
            }
            renderItem={({ item }) => (
              <View style={styles.card}>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.urunAdi}>{item.urunAdi}</Text>
                    <Text style={styles.meta}>
                      {item.toptanciAdi || 'Toptancı'} · {item.adet} adet · {item.odemeDurumu}
                    </Text>
                    <Text style={styles.meta}>{(item.alimTarihi || '').slice(0, 10)}</Text>
                  </View>
                  <View style={{ alignItems: 'flex-end', gap: 4 }}>
                    <Text style={styles.fiyatUsd}>
                      ${(item.adet * item.birimAlisFiyati).toFixed(2)}
                    </Text>
                    {(item.odemeDurumu === 'Açık Hesap' || item.odemeDurumu === 'Kısmi Ödeme') && (
                      <Pressable
                        style={[styles.cardActBtn, { backgroundColor: COLORS.successSoft }]}
                        onPress={async () => {
                          const r = await api.malAlimBorcKapat(item.id);
                          if (r.ok) await load();
                          else Alert.alert('Hata', r.error);
                        }}
                      >
                        <Text style={[styles.cardActText, { color: COLORS.success }]}>✓ Öde</Text>
                      </Pressable>
                    )}
                  </View>
                </View>
              </View>
            )}
          />
        </>
      )}

      {/* SATIŞ GEÇMİŞİ SEKMESİ */}
      {tab === 'satis' && (
        <>
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
            <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 11.5 }}>
              TCMB USD: {usdKur.toFixed(2)} ₺
            </Text>
            <View style={{ flexDirection: 'row', gap: 6 }}>
              <Pressable
                style={styles.toolBtn}
                onPress={() => {
                  const t = new Date().toISOString().slice(0, 10);
                  setSatisStart(t);
                  setSatisEnd(t);
                }}
              >
                <Text style={styles.toolText}>Bugün</Text>
              </Pressable>
              <Pressable
                style={styles.toolBtn}
                onPress={() => {
                  setSatisStart('');
                  setSatisEnd('');
                  setSatisQuery('');
                }}
              >
                <Text style={styles.toolText}>Tümü</Text>
              </Pressable>
              <Pressable
                style={styles.toolBtn}
                onPress={() =>
                  Share.share({
                    message: filteredSatislar
                      .map(
                        (s) =>
                          `${(s.tarih || '').slice(0, 10)};${s.urunAdi};${s.miktar};${s.toplamTutar};${s.odemeTuru}`
                      )
                      .join('\n'),
                  })
                }
              >
                <Text style={styles.toolText}>CSV</Text>
              </Pressable>
            </View>
          </View>
          <View style={{ flexDirection: 'row', gap: 6 }}>
            <TextInput
              style={[styles.input, { flex: 1.3, height: 36 }]}
              value={satisQuery}
              onChangeText={setSatisQuery}
              placeholder="Ürün veya müşteri ara..."
              placeholderTextColor={COLORS.dim}
            />
            <TextInput
              style={[styles.input, { flex: 1, height: 36 }]}
              value={satisStart}
              onChangeText={setSatisStart}
              placeholder="Başlangıç"
              placeholderTextColor={COLORS.dim}
            />
            <TextInput
              style={[styles.input, { flex: 1, height: 36 }]}
              value={satisEnd}
              onChangeText={setSatisEnd}
              placeholder="Bitiş"
              placeholderTextColor={COLORS.dim}
            />
          </View>
          <FlatList
            data={filteredSatislar}
            keyExtractor={(s) => String(s.id)}
            initialNumToRender={15}
            maxToRenderPerBatch={15}
            windowSize={7}
            removeClippedSubviews={Platform.OS === 'android'}
            contentContainerStyle={{ paddingBottom: 110, gap: 8 }}
            refreshControl={
              <RefreshControl refreshing={refreshing} onRefresh={load} tintColor={COLORS.accent} />
            }
            renderItem={({ item }) => (
              <View style={styles.card}>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.urunAdi}>{item.urunAdi}</Text>
                    <Text style={styles.meta}>
                      {item.miktar} adet · {item.odemeTuru} · {(item.tarih || '').slice(0, 16).replace('T', ' ')}
                    </Text>
                    {!!item.musteriAdSoyad && (
                      <Text style={styles.meta}>Müşteri: {item.musteriAdSoyad}</Text>
                    )}
                    {!!item.notlar && <Text style={styles.meta}>Not: {item.notlar}</Text>}
                  </View>
                  <View style={{ alignItems: 'flex-end', gap: 4 }}>
                    <Text style={[styles.fiyatUsd, { color: COLORS.success }]}>
                      {item.toplamTutar.toFixed(2)} ₺
                    </Text>
                    <Pressable
                      style={[styles.cardActBtn, { backgroundColor: COLORS.dangerSoft }]}
                      onPress={() =>
                        Alert.alert('Satış İade Al', `${item.urunAdi} iade alınsın mı?`, [
                          { text: 'İptal', style: 'cancel' },
                          {
                            text: 'İade Al',
                            style: 'destructive',
                            onPress: async () => {
                              const r = await api.iadeAlSatis(item.id);
                              if (r.ok) await load();
                              else Alert.alert('Hata', r.error);
                            },
                          },
                        ])
                      }
                    >
                      <Text style={[styles.cardActText, { color: COLORS.danger }]}>İade Al</Text>
                    </Pressable>
                  </View>
                </View>
              </View>
            )}
          />
        </>
      )}

      {/* Araçlar Menüsü */}
      <Modal visible={araclarOpen} transparent animationType="fade" onRequestClose={() => setAraclarOpen(false)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setAraclarOpen(false)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <Text style={styles.modalTitle}>Stok Araçları</Text>
            <Pressable style={styles.menuRow} onPress={() => { setAraclarOpen(false); setExcelOpen(true); }}>
              <Text style={styles.menuRowText}>📥 Excel / CSV&apos;den Toplu Ürün Aktar</Text>
            </Pressable>
            <Pressable style={styles.menuRow} onPress={() => { setAraclarOpen(false); setBarkodUrun(null); setBarkodYazdirOpen(true); }}>
              <Text style={styles.menuRowText}>🏷️ Toplu Barkod Etiketi Merkezi</Text>
            </Pressable>
            <Pressable style={styles.menuRow} onPress={() => { setAraclarOpen(false); if (onOpenModule) onOpenModule('subeler'); else setSubModule('subeler'); }}>
              <Text style={styles.menuRowText}>🔁 Şubeler Arası Stok Transferi</Text>
            </Pressable>
            <Pressable style={styles.menuRow} onPress={() => { setAraclarOpen(false); if (onOpenModule) onOpenModule('kategoriler'); else setSubModule('kategoriler'); }}>
              <Text style={styles.menuRowText}>🗂️ Kategori / Marka / Model Yönetimi</Text>
            </Pressable>
            <Pressable style={styles.menuRow} onPress={() => { setAraclarOpen(false); setTab('satis'); }}>
              <Text style={styles.menuRowText}>📜 Tüm Satış Geçmişi</Text>
            </Pressable>
          </Pressable>
        </Pressable>
      </Modal>

      {/* Gelişmiş Ürün Arama Modalı */}
      <Modal visible={advSearchOpen} animationType="slide" onRequestClose={() => setAdvSearchOpen(false)}>
        <View style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52, paddingHorizontal: 16, gap: 8 }}>
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
            <Text style={styles.modalTitle}>Gelişmiş Ürün Arama</Text>
            <Pressable onPress={() => setAdvSearchOpen(false)}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
          <TextInput style={styles.input} value={query} onChangeText={setQuery} placeholder="Ara..." placeholderTextColor={COLORS.dim} />
          <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
            {kategorilerUnique.map((k) => (
              <Pressable key={k} style={[styles.filterChip, advKat === k && styles.filterChipActive]} onPress={() => setAdvKat(k)}>
                <Text style={[styles.filterChipText, advKat === k && { color: COLORS.bg }]}>{k}</Text>
              </Pressable>
            ))}
          </ScrollView>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
            {markalarUnique.map((m) => (
              <Pressable key={m} style={[styles.filterChip, advMarka === m && styles.filterChipActive]} onPress={() => setAdvMarka(m)}>
                <Text style={[styles.filterChipText, advMarka === m && { color: COLORS.bg }]}>{m}</Text>
              </Pressable>
            ))}
          </ScrollView>
          <FlatList
            data={urunler.filter((u) => {
              if (advKat !== 'Tümü' && u.kategori !== advKat) return false;
              if (advMarka !== 'Tümü' && u.marka !== advMarka) return false;
              const q = query.trim().toLowerCase();
              return !q || `${u.urunAdi} ${u.barkod} ${u.marka}`.toLowerCase().includes(q);
            })}
            keyExtractor={(u) => String(u.urunID)}
            initialNumToRender={15}
            maxToRenderPerBatch={15}
            windowSize={7}
            removeClippedSubviews={Platform.OS === 'android'}
            renderItem={({ item }) => (
              <Pressable
                style={[styles.card, { marginBottom: 8 }]}
                onPress={() => {
                  addToCart(item);
                  setAdvSearchOpen(false);
                }}
              >
                <Text style={styles.urunAdi}>{item.urunAdi}</Text>
                <Text style={styles.meta}>
                  Stok: {item.mevcutStok} · ${item.satisFiyati.toFixed(2)} ({(item.satisFiyati * usdKur).toFixed(0)} ₺) · Sepete Ekle
                </Text>
              </Pressable>
            )}
          />
        </View>
      </Modal>

      {/* Ürün Hareket Geçmişi Modal */}
      <Modal visible={gecmisUrun !== null} transparent animationType="fade" onRequestClose={() => setGecmisUrun(null)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setGecmisUrun(null)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <Text style={styles.modalTitle}>{gecmisUrun?.urunAdi} — Hareket Geçmişi</Text>
            <ScrollView style={{ maxHeight: 340 }}>
              {gecmisList.length === 0 ? (
                <Text style={styles.meta}>Hareket kaydı yok.</Text>
              ) : (
                gecmisList.map((g, i) => (
                  <View key={i} style={styles.menuRow}>
                    <Text style={styles.menuRowText}>
                      {String(g.islemTipi || g.IslemTipi || 'İşlem')} · {String(g.miktar || g.Miktar || 0)} adet
                    </Text>
                    <Text style={styles.meta}>
                      {String(g.tarih || g.Tarih || '').slice(0, 10)} · {String(g.aciklama || g.Aciklama || '')}
                    </Text>
                  </View>
                ))
              )}
            </ScrollView>
          </Pressable>
        </Pressable>
      </Modal>

      {/* Hızlı Satış Tekli Modal */}
      <Modal visible={hizliSatUrun !== null} transparent animationType="fade" onRequestClose={() => setHizliSatUrun(null)}>
        <KeyboardAvoidingView style={styles.modalBackdrop} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            {hizliSatUrun && (
              <ScrollView contentContainerStyle={{ gap: 8 }} keyboardShouldPersistTaps="handled">
                <Text style={styles.modalTitle}>Hızlı Satış: {hizliSatUrun.urunAdi}</Text>
                <Text style={styles.meta}>Mevcut Stok: {hizliSatUrun.mevcutStok} adet</Text>
                <View style={{ flexDirection: 'row', gap: 8 }}>
                  <TextInput style={[styles.input, { flex: 1 }]} value={hizliAdet} onChangeText={setHizliAdet} placeholder="Adet" keyboardType="numeric" />
                  <TextInput style={[styles.input, { flex: 1 }]} value={hizliFiyatUsd} onChangeText={setHizliFiyatUsd} placeholder="Birim Fiyat ($)" keyboardType="decimal-pad" />
                </View>
                <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12.5 }}>
                  Toplam: ${((parseInt(hizliAdet || '1', 10) || 1) * (parseFloat((hizliFiyatUsd || '0').replace(',', '.')) || 0)).toFixed(2)} (≈{' '}
                  {(((parseInt(hizliAdet || '1', 10) || 1) * (parseFloat((hizliFiyatUsd || '0').replace(',', '.')) || 0)) * usdKur).toFixed(2)} ₺)
                </Text>
                <View style={styles.chipRow}>
                  {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                    <Pressable key={o} style={[styles.payChip, hizliOdeme === o && styles.payChipActive]} onPress={() => setHizliOdeme(o)}>
                      <Text style={[styles.payText, hizliOdeme === o && { color: COLORS.bg }]}>{o}</Text>
                    </Pressable>
                  ))}
                </View>
                <TextInput style={styles.input} value={hizliNot} onChangeText={setHizliNot} placeholder="Satış Notu" placeholderTextColor={COLORS.dim} />
                <Pressable
                  style={styles.confirmBtn}
                  onPress={async () => {
                    const adet = Math.max(1, parseInt(hizliAdet || '1', 10) || 1);
                    const fiyat = parseFloat((hizliFiyatUsd || '0').replace(',', '.')) || 0;
                    const exec = async () => {
                      const r = await api.completeSatis({
                        kalemler: [{ urunId: hizliSatUrun.urunID, urunAdi: hizliSatUrun.urunAdi, miktar: adet, birimSatisFiyati: fiyat }],
                        odemeTuru: hizliOdeme,
                        aciklama: hizliNot,
                      });
                      if (r.ok) { setHizliSatUrun(null); await load(); }
                      else Alert.alert('Hata', r.error);
                    };
                    if (adet > hizliSatUrun.mevcutStok) {
                      Alert.alert('Yetersiz Stok', 'Stok eksiye düşecek, devam edilsin mi?', [
                        { text: 'İptal', style: 'cancel' },
                        { text: 'Evet, Sat', onPress: exec },
                      ]);
                    } else {
                      await exec();
                    }
                  }}
                >
                  <Text style={styles.confirmText}>Satışı Tamamla</Text>
                </Pressable>
              </ScrollView>
            )}
          </Pressable>
        </KeyboardAvoidingView>
      </Modal>

      {/* Sepet & Ödeme Modal */}
      <Modal visible={cartModal} transparent animationType="slide" onRequestClose={() => setCartModal(false)}>
        <KeyboardAvoidingView style={styles.modalBackdrop} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <ScrollView contentContainerStyle={{ gap: 8 }} keyboardShouldPersistTaps="handled">
              <View style={styles.modalHead}>
                <Text style={styles.modalTitle}>Sepet &amp; Ödeme</Text>
                <Pressable onPress={() => setCartModal(false)}>
                  <Ionicons name="close" size={22} color={COLORS.muted} />
                </Pressable>
              </View>

              {sepet.map((k) => {
                const src = urunler.find((u) => u.urunID === k.urunId);
                return (
                  <View key={k.urunId} style={styles.cartRow}>
                    <View style={{ flex: 1 }}>
                      <Text style={{ color: COLORS.text, fontWeight: '700' }}>{k.urunAdi}</Text>
                      <Text style={styles.meta}>
                        ${k.birimSatisFiyati.toFixed(2)} x {k.miktar} = ${(k.miktar * k.birimSatisFiyati).toFixed(2)}
                      </Text>
                    </View>
                    <View style={{ flexDirection: 'row', gap: 10, alignItems: 'center' }}>
                      <Pressable
                        onPress={() =>
                          setSepet((prev) =>
                            prev.map((x) => (x.urunId === k.urunId ? { ...x, miktar: x.miktar - 1 } : x)).filter((x) => x.miktar > 0)
                          )
                        }
                      >
                        <Text style={styles.qtyBtn}>-</Text>
                      </Pressable>
                      <Pressable
                        onPress={() => {
                          if (src && src.mevcutStok > 0 && k.miktar >= src.mevcutStok) {
                            Alert.alert('Stok Sınırı', `Mevcut stok (${src.mevcutStok}) adedini aşamazsınız.`);
                            return;
                          }
                          setSepet((prev) =>
                            prev.map((x) => (x.urunId === k.urunId ? { ...x, miktar: x.miktar + 1 } : x))
                          );
                        }}
                      >
                        <Text style={styles.qtyBtn}>+</Text>
                      </Pressable>
                    </View>
                  </View>
                );
              })}

              <View style={styles.chipRow}>
                {['Nakit', 'Kredi Kartı', 'Havale / EFT', 'Veresiye', 'Kısmi Ödeme'].map((o) => (
                  <Pressable key={o} style={[styles.payChip, odeme === o && styles.payChipActive]} onPress={() => setOdeme(o)}>
                    <Text style={[styles.payText, odeme === o && { color: COLORS.bg }]}>{o}</Text>
                  </Pressable>
                ))}
              </View>

              {odeme === 'Kısmi Ödeme' && (
                <>
                  <TextInput style={styles.input} value={pesinOdenen} onChangeText={setPesinOdenen} placeholder="Şimdi Ödenen (₺)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
                  <View style={styles.chipRow}>
                    {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((m) => (
                      <Pressable key={m} style={[styles.payChip, pesinYontem === m && styles.payChipActive]} onPress={() => setPesinYontem(m)}>
                        <Text style={[styles.payText, pesinYontem === m && { color: COLORS.bg }]}>{m}</Text>
                      </Pressable>
                    ))}
                  </View>
                </>
              )}

              {(odeme === 'Veresiye' || odeme === 'Kısmi Ödeme') && (
                <TextInput style={styles.input} value={vadeTarih} onChangeText={setVadeTarih} placeholder="Son Ödeme Tarihi (YYYY-AA-GG)" placeholderTextColor={COLORS.dim} />
              )}

              <TextInput style={styles.input} value={satisNot} onChangeText={setSatisNot} placeholder="Sipariş / Satış Notu" placeholderTextColor={COLORS.dim} />

              <View style={{ flexDirection: 'row', gap: 8 }}>
                <Pressable style={[styles.confirmBtn, { flex: 1, backgroundColor: COLORS.surface2 }]} onPress={() => setFisPreviewOpen(true)}>
                  <Text style={{ color: COLORS.text, fontWeight: '800' }}>🧾 Fiş Önizle</Text>
                </Pressable>
                <Pressable style={[styles.confirmBtn, { flex: 1.5 }]} onPress={submitCart}>
                  <Text style={styles.confirmText}>
                    Onayla (${sepetToplamUsd.toFixed(2)} / {sepetToplamTl.toFixed(0)} ₺)
                  </Text>
                </Pressable>
              </View>
            </ScrollView>
          </Pressable>
        </KeyboardAvoidingView>
      </Modal>

      {/* Cari Seçici */}
      <Modal visible={cariPicker} transparent animationType="fade" onRequestClose={() => setCariPicker(false)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setCariPicker(false)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
              <Text style={styles.modalTitle}>Cari Seç</Text>
              {seciliCari && (
                <Pressable onPress={() => { setSeciliCari(null); setCariPicker(false); }}>
                  <Text style={{ color: COLORS.danger, fontSize: 12, fontWeight: '800' }}>Cariyi Kaldır</Text>
                </Pressable>
              )}
            </View>
            <TextInput style={styles.input} value={cariSearch} onChangeText={setCariSearch} placeholder="Cari ara..." placeholderTextColor={COLORS.dim} />
            <ScrollView style={{ maxHeight: 300 }}>
              {cariler
                .filter((c) => !cariSearch.trim() || c.adSoyadUnvan.toLowerCase().includes(cariSearch.toLowerCase()))
                .map((c) => (
                  <Pressable key={c.cariID} style={styles.menuRow} onPress={() => { setSeciliCari(c); setOdeme('Veresiye'); setCariPicker(false); }}>
                    <Text style={styles.menuRowText}>{c.adSoyadUnvan} ({c.bakiye.toFixed(2)} ₺)</Text>
                  </Pressable>
                ))}
            </ScrollView>
          </Pressable>
        </Pressable>
      </Modal>

      <BarcodeModal visible={scannerOpen} onClose={() => setScannerOpen(false)} onScanned={handleBarcodeSubmit} />
      <StokUrunEkleModal
        visible={urunEkleOpen}
        editingUrun={editingUrun}
        onClose={() => { setUrunEkleOpen(false); setEditingUrun(null); }}
        onSaved={load}
        onOpenBarkodYazdir={(u) => { setBarkodUrun(u); setBarkodYazdirOpen(true); }}
      />
      <MalAlimModal visible={malAlimOpen} initialUrun={malAlimUrun} onClose={() => setMalAlimOpen(false)} onSaved={load} />
      <ExcelStokAktarModal visible={excelOpen} onClose={() => setExcelOpen(false)} onImported={load} />
      <BarkodYazdirModal visible={barkodYazdirOpen} urunler={urunler} initialUrun={barkodUrun} usdKur={usdKur} onClose={() => setBarkodYazdirOpen(false)} />
      <SatisFisiModal visible={fisPreviewOpen} kalemler={sepet} usdKur={usdKur} odemeTuru={odeme} cari={seciliCari} not={satisNot} onClose={() => setFisPreviewOpen(false)} />
      <ModulesModal module={subModule} onClose={() => setSubModule(null)} />
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, paddingHorizontal: 16, paddingTop: 12, gap: 8 },
  headerRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  title: { color: COLORS.text, fontSize: 20, fontWeight: '900' },
  hdrBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  hdrBtnText: { color: COLORS.text, fontWeight: '800', fontSize: 11.5 },
  tabRow: { flexDirection: 'row', gap: 6 },
  tabPill: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingVertical: 7,
    alignItems: 'center',
  },
  tabPillActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tabText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '800' },
  kpiRow: { flexDirection: 'row', gap: 6 },
  kpiBox: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 7,
    alignItems: 'center',
  },
  kpiLbl: { color: COLORS.muted, fontSize: 8.5, fontWeight: '800' },
  kpiVal: { fontSize: 13.5, fontWeight: '900', marginTop: 1 },
  searchRow: { flexDirection: 'row', gap: 8 },
  searchWrap: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 42,
  },
  searchInput: { flex: 1, color: COLORS.text, fontSize: 13 },
  scanBtn: {
    width: 42,
    height: 42,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    alignItems: 'center',
    justifyContent: 'center',
  },
  toolsRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 6 },
  toolBtn: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  toolBtnActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  toolText: { color: COLORS.text, fontSize: 11, fontWeight: '700' },
  filterChip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 5,
  },
  filterChipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  filterChipText: { color: COLORS.muted, fontSize: 11, fontWeight: '700' },
  card: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
    gap: 6,
  },
  cardTop: { flexDirection: 'row', alignItems: 'center', gap: 8 },
  urunAdi: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  meta: { color: COLORS.muted, fontSize: 11 },
  stokBadge: { color: COLORS.text, fontWeight: '700', fontSize: 11.5 },
  fiyatUsd: { color: COLORS.accent, fontWeight: '900', fontSize: 14 },
  fiyatTl: { color: COLORS.muted, fontSize: 10.5 },
  cardActions: { flexDirection: 'row', flexWrap: 'wrap', gap: 5, alignItems: 'center' },
  qtyMini: {
    width: 28,
    height: 28,
    borderRadius: RADIUS.sm,
    backgroundColor: COLORS.surface2,
    alignItems: 'center',
    justifyContent: 'center',
  },
  qtyMiniText: { color: COLORS.text, fontWeight: '900', fontSize: 14 },
  cardActBtn: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.sm,
    paddingHorizontal: 9,
    paddingVertical: 5,
  },
  cardActText: { color: COLORS.text, fontWeight: '800', fontSize: 11 },
  cartBar: {
    position: 'absolute',
    left: 16,
    right: 16,
    bottom: 92,
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.lg,
    paddingHorizontal: 16,
    paddingVertical: 11,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  cartTitle: { color: COLORS.bg, fontWeight: '900', fontSize: 13.5 },
  cartSub: { color: COLORS.bg, fontSize: 11.5, opacity: 0.85 },
  cartBtn: { color: COLORS.bg, fontWeight: '900', fontSize: 13.5 },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.75)',
    justifyContent: 'center',
    padding: 18,
  },
  modalCard: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.xl,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 16,
    gap: 8,
    maxHeight: '88%',
  },
  modalHead: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  modalTitle: { color: COLORS.accent, fontSize: 16, fontWeight: '900' },
  cartRow: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 10,
  },
  qtyBtn: { color: COLORS.accent, fontSize: 20, fontWeight: '900', paddingHorizontal: 8 },
  chipRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 6 },
  payChip: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 7,
  },
  payChipActive: { backgroundColor: COLORS.accent },
  payText: { color: COLORS.text, fontWeight: '700', fontSize: 11.5 },
  input: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 42,
    color: COLORS.text,
    fontSize: 13,
  },
  confirmBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 46,
    alignItems: 'center',
    justifyContent: 'center',
  },
  confirmText: { color: COLORS.bg, fontWeight: '900', fontSize: 13.5 },
  menuRow: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 11,
    marginTop: 6,
  },
  menuRowText: { color: COLORS.text, fontWeight: '700', fontSize: 13 },
});

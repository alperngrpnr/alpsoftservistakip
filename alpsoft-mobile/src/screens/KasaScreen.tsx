import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  KeyboardAvoidingView,
  Modal,
  Platform,
  Pressable,
  RefreshControl,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { KasaHareketDto, KasaOzetDto, KayitliCihazDto } from '../types/api';
import { ServisDetayModal } from '../components/ServisDetayModal';

type RangeKey = 'bugun' | 'dun' | 'hafta' | 'ay' | 'tumu' | 'ozel';

const RANGES: { key: RangeKey; label: string }[] = [
  { key: 'bugun', label: 'Bugün' },
  { key: 'dun', label: 'Dün' },
  { key: 'hafta', label: 'Hafta' },
  { key: 'ay', label: 'Ay' },
  { key: 'tumu', label: 'Tümü' },
  { key: 'ozel', label: 'Özel Tarih' },
];

const GELIR_KATEGORILER = ['Servis Geliri', 'Satış Geliri', 'Cari Tahsilat', 'Diğer'];
const GIDER_KATEGORILER = [
  'Kira',
  'Elektrik / Su / Doğalgaz',
  'Personel / Maaş / Avans',
  'Çay / Mutfak / Yemek',
  'Ofis / Sarf Malzemesi',
  'Kargo / Ulaşım',
  'Genel Gider',
  'Diğer',
];

function getDates(key: RangeKey, customStart: string, customEnd: string): [string?, string?] {
  const now = new Date();
  const fmt = (d: Date) => d.toISOString().slice(0, 10);
  if (key === 'bugun') return [fmt(now), fmt(now)];
  if (key === 'dun') {
    const d = new Date(now);
    d.setDate(d.getDate() - 1);
    return [fmt(d), fmt(d)];
  }
  if (key === 'hafta') {
    const d = new Date(now);
    d.setDate(d.getDate() - 7);
    return [fmt(d), fmt(now)];
  }
  if (key === 'ay') {
    const d = new Date(now.getFullYear(), now.getMonth(), 1);
    return [fmt(d), fmt(now)];
  }
  if (key === 'ozel') {
    return [customStart.trim() || undefined, customEnd.trim() || undefined];
  }
  return [undefined, undefined];
}

const kasaCache = new Map<string, { ozet: KasaOzetDto; hareketler: KasaHareketDto[] }>();

export function KasaScreen() {
  const { session, branchVersion } = useAuth();
  const [range, setRange] = useState<RangeKey>('bugun');
  const [customStart, setCustomStart] = useState(new Date().toISOString().slice(0, 10));
  const [customEnd, setCustomEnd] = useState(new Date().toISOString().slice(0, 10));
  const [tipFiltre, setTipFiltre] = useState<'Tümü' | 'Gelir' | 'Gider'>('Tümü');
  const [arama, setArama] = useState('');
  const [debouncedArama, setDebouncedArama] = useState('');

  const [ozet, setOzet] = useState<KasaOzetDto>({
    toplamGelir: 0,
    toplamGider: 0,
    netKasa: 0,
    nakitNet: 0,
    kartNet: 0,
    havaleNet: 0,
    toplamKar: 0,
  });
  const [hareketler, setHareketler] = useState<KasaHareketDto[]>([]);
  const [usdKur, setUsdKur] = useState<number>(0);
  const [refreshing, setRefreshing] = useState(false);
  const [netError, setNetError] = useState('');
  const [syncing, setSyncing] = useState(false);
  const [saving, setSaving] = useState(false);

  const [addTip, setAddTip] = useState<'Gelir' | 'Gider' | null>(null);
  const [kategoriInput, setKategoriInput] = useState('');
  const [tutarInput, setTutarInput] = useState('');
  const [odemeInput, setOdemeInput] = useState('Nakit');
  const [aciklamaInput, setAciklamaInput] = useState('');

  const [detayHareket, setDetayHareket] = useState<KasaHareketDto | null>(null);
  const [linkedServis, setLinkedServis] = useState<KayitliCihazDto | null>(null);

  useEffect(() => {
    const t = setTimeout(() => setDebouncedArama(arama), 350);
    return () => clearTimeout(t);
  }, [arama]);

  useEffect(() => {
    let active = true;
    api.getUsdKur().then((kur) => {
      if (active && kur !== null && kur > 0) setUsdKur(kur);
    });
    return () => {
      active = false;
    };
  }, []);

  const load = useCallback(async () => {
    const [b, e] = getDates(range, customStart, customEnd);
    const cacheKey = `${session?.activeBranchId ?? 0}:${range}:${b ?? ''}:${e ?? ''}:${tipFiltre}:${debouncedArama}`;
    const cached = kasaCache.get(cacheKey);
    if (cached) {
      setOzet(cached.ozet);
      setHareketler(cached.hareketler);
    } else {
      setRefreshing(true);
    }
    setNetError('');
    const res = await api.getKasaData(b, e, tipFiltre, debouncedArama);
    if (res.ok) {
      kasaCache.set(cacheKey, { ozet: res.ozet, hareketler: res.hareketler });
      setOzet(res.ozet);
      setHareketler(res.hareketler);
    } else if (res.error) {
      setNetError(res.error);
    }
    setRefreshing(false);
  }, [range, customStart, customEnd, tipFiltre, debouncedArama, session?.activeBranchId]);

  useEffect(() => {
    load();
  }, [load, session?.activeBranchId, branchVersion]);

  const tl = (v: number) =>
    `${v.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ₺`;

  const handleSync = async () => {
    setSyncing(true);
    const res = await api.senkronizeKasa();
    setSyncing(false);
    if (res.ok) {
      Alert.alert(
        'Senkronizasyon Tamamlandı',
        res.count > 0
          ? `${res.count} adet teslim edilen servis/satış/tahsilat kasaya aktarıldı.`
          : 'Tüm kayıtlar zaten güncel.'
      );
      await load();
    } else {
      Alert.alert('Hata', res.error || 'Senkronizasyon başarısız.');
    }
  };

  const openAddModal = (tip: 'Gelir' | 'Gider') => {
    setAddTip(tip);
    setKategoriInput(tip === 'Gelir' ? GELIR_KATEGORILER[0] : GIDER_KATEGORILER[6]);
    setTutarInput('');
    setOdemeInput('Nakit');
    setAciklamaInput('');
  };

  const handleAddHareket = async () => {
    if (!addTip || saving) return;
    const tutar = parseFloat((tutarInput || '0').replace(',', '.'));
    if (!tutar || tutar <= 0) {
      Alert.alert('Uyarı', 'Geçerli bir tutar girin.');
      return;
    }
    setSaving(true);
    const res = await api.addKasaHareket({
      tip: addTip,
      kategori: kategoriInput || (addTip === 'Gelir' ? 'Servis Geliri' : 'Genel Gider'),
      tutar,
      odemeTuru: odemeInput,
      aciklama: aciklamaInput || `Mobil ${addTip}`,
    });
    setSaving(false);
    if (res.ok) {
      setAddTip(null);
      await load();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const handleDeleteHareket = (h: KasaHareketDto) => {
    Alert.alert('Hareketi Sil', `${h.aciklama || h.tip} (${tl(h.tutar)}) silinsin mi?`, [
      { text: 'İptal', style: 'cancel' },
      {
        text: 'Sil',
        style: 'destructive',
        onPress: async () => {
          const res = await api.deleteKasaHareket(h.id);
          if (res.ok) {
            setDetayHareket(null);
            await load();
          } else {
            Alert.alert('Hata', res.error);
          }
        },
      },
    ]);
  };

  const openLinkedService = async (h: KasaHareketDto) => {
    let targetId = h.kayitId || 0;
    if (!targetId) {
      const m = (h.aciklama || '').match(/SRV-0*(\d+)/i);
      if (m) targetId = parseInt(m[1], 10);
    }
    if (!targetId) {
      const resolved = await api.resolveKasaServis(h.id);
      if (resolved.ok) targetId = resolved.kayitId;
    }
    if (!targetId) {
      Alert.alert('Bilgi', 'Bu kasa hareketine bağlı bir teknik servis kaydı bulunamadı.');
      return;
    }
    const det = await api.getServisDetay(targetId);
    if (det.ok && det.data) {
      setDetayHareket(null);
      setLinkedServis(det.data);
    } else {
      Alert.alert('Hata', 'Bağlı servis kaydı yüklenemedi.');
    }
  };

  const filteredHareketler = useMemo(() => {
    const q = arama.trim().toLowerCase();
    return hareketler.filter((h) => {
      if (tipFiltre !== 'Tümü' && h.tip !== tipFiltre) return false;
      if (!q) return true;
      return `${h.aciklama} ${h.kategori} ${h.isim || ''} ${h.odemeTuru}`
        .toLowerCase()
        .includes(q);
    });
  }, [hareketler, tipFiltre, arama]);

  const gelirAdet = filteredHareketler.filter((x) => x.tip === 'Gelir').length;
  const giderAdet = filteredHareketler.filter((x) => x.tip === 'Gider').length;

  return (
    <View style={styles.root}>
      <View style={styles.headerRow}>
        <View>
          <Text style={styles.title}>Günlük Kasa</Text>
          {usdKur > 0 && (
            <Text style={{ color: COLORS.accent, fontSize: 11, fontWeight: '800' }}>
              TCMB USD: {usdKur.toFixed(2)} ₺
            </Text>
          )}
        </View>
        <View style={{ flexDirection: 'row', gap: 6, alignItems: 'center' }}>
          <Pressable style={styles.hdrBtn} onPress={handleSync} disabled={syncing}>
            {syncing ? (
              <ActivityIndicator size="small" color={COLORS.accent} />
            ) : (
              <>
                <Ionicons name="sync-outline" size={14} color={COLORS.accent} />
                <Text style={styles.hdrBtnText}>Kayıtları Aktar</Text>
              </>
            )}
          </Pressable>
          <Pressable style={styles.hdrIconBtn} onPress={load}>
            <Ionicons name="refresh" size={16} color={COLORS.text} />
          </Pressable>
        </View>
      </View>

      {/* Tarih Aralığı */}
      <ScrollView
        horizontal
        showsHorizontalScrollIndicator={false}
        style={{ flexGrow: 0 }}
        contentContainerStyle={{ gap: 6, alignItems: 'center', paddingVertical: 3 }}
      >
        {RANGES.map((r) => (
          <Pressable
            key={r.key}
            style={[styles.chip, range === r.key && styles.chipActive]}
            onPress={() => setRange(r.key)}
          >
            <Text style={[styles.chipText, range === r.key && { color: COLORS.bg }]}>
              {r.label}
            </Text>
          </Pressable>
        ))}
      </ScrollView>

      {range === 'ozel' && (
        <View style={{ flexDirection: 'row', gap: 8 }}>
          <TextInput
            style={[styles.input, { flex: 1, height: 38 }]}
            value={customStart}
            onChangeText={setCustomStart}
            placeholder="Başlangıç (YYYY-AA-GG)"
            placeholderTextColor={COLORS.dim}
          />
          <TextInput
            style={[styles.input, { flex: 1, height: 38 }]}
            value={customEnd}
            onChangeText={setCustomEnd}
            placeholder="Bitiş (YYYY-AA-GG)"
            placeholderTextColor={COLORS.dim}
          />
        </View>
      )}

      {/* KPI Şeridi */}
      <View style={styles.kpiRow}>
        <View style={[styles.kpi, { borderColor: COLORS.successSoft }]}>
          <Text style={styles.kpiLabel}>GELİR ({gelirAdet} işlem)</Text>
          <Text style={[styles.kpiVal, { color: COLORS.success }]}>{tl(ozet.toplamGelir)}</Text>
        </View>
        <View style={[styles.kpi, { borderColor: COLORS.dangerSoft }]}>
          <Text style={styles.kpiLabel}>GİDER ({giderAdet} işlem)</Text>
          <Text style={[styles.kpiVal, { color: COLORS.danger }]}>{tl(ozet.toplamGider)}</Text>
        </View>
      </View>

      <View style={styles.kpiRow}>
        <View style={[styles.kpi, { borderColor: COLORS.accentSoft }]}>
          <Text style={styles.kpiLabel}>NET KASA</Text>
          <Text
            style={[
              styles.kpiVal,
              { color: ozet.netKasa >= 0 ? COLORS.success : COLORS.danger },
            ]}
          >
            {tl(ozet.netKasa)}
          </Text>
          <Text style={styles.kpiSub}>Toplam Ciro: {tl(ozet.toplamGelir)}</Text>
        </View>
        <View style={styles.kpi}>
          <Text style={styles.kpiLabel}>
            {range === 'bugun' ? 'GÜNLÜK NET KÂR' : 'NET KÂR'}
          </Text>
          <Text style={[styles.kpiVal, { color: COLORS.accent }]}>{tl(ozet.toplamKar)}</Text>
          <Text style={styles.kpiSub}>
            Brüt: {tl(ozet.toplamGelir)} | Gider: {tl(ozet.toplamGider)}
          </Text>
        </View>
      </View>

      {/* Ödeme Dağılımı (2 ondalık) */}
      <View style={styles.payStrip}>
        <Text style={styles.payItem}>Nakit: {ozet.nakitNet.toFixed(2)} ₺</Text>
        <Text style={styles.payItem}>Kart: {ozet.kartNet.toFixed(2)} ₺</Text>
        <Text style={styles.payItem}>Havale: {ozet.havaleNet.toFixed(2)} ₺</Text>
      </View>

      {/* Arama + Tip Filtresi + Gelir/Gider Ekle */}
      <View style={{ flexDirection: 'row', gap: 6, alignItems: 'center' }}>
        <TextInput
          style={[styles.input, { flex: 1, height: 38 }]}
          value={arama}
          onChangeText={setArama}
          placeholder="Açıklama, isim veya kategori ara..."
          placeholderTextColor={COLORS.dim}
        />
        {(['Tümü', 'Gelir', 'Gider'] as const).map((t) => (
          <Pressable
            key={t}
            style={[styles.miniChip, tipFiltre === t && styles.chipActive]}
            onPress={() => setTipFiltre(t)}
          >
            <Text style={[styles.chipText, tipFiltre === t && { color: COLORS.bg }]}>{t}</Text>
          </Pressable>
        ))}
      </View>

      <View style={{ flexDirection: 'row', gap: 8 }}>
        <Pressable
          style={[styles.addBtn, { backgroundColor: COLORS.successSoft }]}
          onPress={() => openAddModal('Gelir')}
        >
          <Text style={{ color: COLORS.success, fontWeight: '900', fontSize: 13 }}>+ Gelir Ekle</Text>
        </Pressable>
        <Pressable
          style={[styles.addBtn, { backgroundColor: COLORS.dangerSoft }]}
          onPress={() => openAddModal('Gider')}
        >
          <Text style={{ color: COLORS.danger, fontWeight: '900', fontSize: 13 }}>- Gider Ekle</Text>
        </Pressable>
      </View>

      {!!netError && (
        <View style={styles.errBanner}>
          <Text style={styles.errText} numberOfLines={2}>⚠️ {netError}</Text>
          <Pressable style={styles.retryBtn} onPress={load}>
            <Text style={styles.retryText}>Tekrar Dene</Text>
          </Pressable>
        </View>
      )}

      <FlatList
        data={filteredHareketler}
        keyExtractor={(item) => String(item.id)}
        initialNumToRender={15}
        maxToRenderPerBatch={15}
        windowSize={7}
        removeClippedSubviews={Platform.OS === 'android'}
        contentContainerStyle={{ paddingBottom: 110, gap: 8 }}
        refreshControl={
          <RefreshControl refreshing={refreshing} onRefresh={load} tintColor={COLORS.accent} />
        }
        ListEmptyComponent={<Text style={styles.empty}>Bu aralıkta hareket yok.</Text>}
        renderItem={({ item }) => {
          const isGelir = item.tip === 'Gelir';
          const saat =
            item.saatFormatli ||
            (item.tarih ? item.tarih.slice(11, 16) : '');
          return (
            <Pressable style={styles.row} onPress={() => setDetayHareket(item)}>
              <View style={{ flex: 1, gap: 2 }}>
                <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
                  <View
                    style={[
                      styles.tipBadge,
                      { backgroundColor: isGelir ? COLORS.successSoft : COLORS.dangerSoft },
                    ]}
                  >
                    <Text
                      style={{
                        color: isGelir ? COLORS.success : COLORS.danger,
                        fontSize: 10,
                        fontWeight: '800',
                      }}
                    >
                      {item.tip}
                    </Text>
                  </View>
                  <Text style={styles.rowKat}>{item.kategori || 'Genel'}</Text>
                  {!!saat && <Text style={styles.rowTime}>· {saat}</Text>}
                </View>
                <Text style={styles.rowTitle}>{item.aciklama || item.isim || item.kategori}</Text>
                <Text style={styles.rowSub}>
                  {item.odemeTuru}
                  {item.isim ? ` · ${item.isim}` : ''}
                  {item.maliyet ? ` · Maliyet: ${item.maliyet.toFixed(2)} ₺` : ''}
                  {item.kar ? ` · Kâr: ${item.kar.toFixed(2)} ₺` : ''}
                </Text>
              </View>
              <View style={{ alignItems: 'flex-end', gap: 4 }}>
                <Text
                  style={[
                    styles.rowAmt,
                    { color: isGelir ? COLORS.success : COLORS.danger },
                  ]}
                >
                  {isGelir ? '+' : '-'}
                  {tl(item.tutar)}
                </Text>
                <Text style={{ color: COLORS.info, fontSize: 10.5, fontWeight: '800' }}>Detay ›</Text>
              </View>
            </Pressable>
          );
        }}
      />

      {/* Gelir / Gider Ekleme Modalı */}
      <Modal
        visible={addTip !== null}
        transparent
        animationType="fade"
        onRequestClose={() => setAddTip(null)}
      >
        <KeyboardAvoidingView
          style={styles.modalBackdrop}
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        >
          <Pressable style={styles.modalBackdropInner} onPress={() => setAddTip(null)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <ScrollView contentContainerStyle={{ gap: 10 }} keyboardShouldPersistTaps="handled">
                <Text style={styles.modalTitle}>{addTip} Ekle</Text>

                <Text style={styles.lbl}>Kategori</Text>
                <ScrollView
                  horizontal
                  showsHorizontalScrollIndicator={false}
                  contentContainerStyle={{ gap: 6 }}
                >
                  {(addTip === 'Gelir' ? GELIR_KATEGORILER : GIDER_KATEGORILER).map((k) => (
                    <Pressable
                      key={k}
                      style={[styles.chip, kategoriInput === k && styles.chipActive]}
                      onPress={() => setKategoriInput(k)}
                    >
                      <Text style={[styles.chipText, kategoriInput === k && { color: COLORS.bg }]}>
                        {k}
                      </Text>
                    </Pressable>
                  ))}
                </ScrollView>

                <TextInput
                  style={styles.input}
                  value={tutarInput}
                  onChangeText={setTutarInput}
                  placeholder="Tutar (₺)"
                  placeholderTextColor={COLORS.dim}
                  keyboardType="decimal-pad"
                />

                <Text style={styles.lbl}>Ödeme Türü</Text>
                <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
                  {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                    <Pressable
                      key={o}
                      style={[styles.chip, odemeInput === o && styles.chipActive]}
                      onPress={() => setOdemeInput(o)}
                    >
                      <Text style={[styles.chipText, odemeInput === o && { color: COLORS.bg }]}>
                        {o}
                      </Text>
                    </Pressable>
                  ))}
                </View>

                <TextInput
                  style={styles.input}
                  value={aciklamaInput}
                  onChangeText={setAciklamaInput}
                  placeholder="Açıklama"
                  placeholderTextColor={COLORS.dim}
                />

                <View style={{ flexDirection: 'row', gap: 8, marginTop: 4 }}>
                  <Pressable style={styles.cancelBtn} onPress={() => setAddTip(null)}>
                    <Text style={{ color: COLORS.text, fontWeight: '700' }}>İptal</Text>
                  </Pressable>
                  <Pressable style={styles.saveBtn} onPress={handleAddHareket}>
                    <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Kaydet</Text>
                  </Pressable>
                </View>
              </ScrollView>
            </Pressable>
          </Pressable>
        </KeyboardAvoidingView>
      </Modal>

      {/* Hareket Detay Modalı */}
      <Modal
        visible={detayHareket !== null}
        transparent
        animationType="fade"
        onRequestClose={() => setDetayHareket(null)}
      >
        <Pressable style={styles.modalBackdropInner} onPress={() => setDetayHareket(null)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            {detayHareket && (
              <View style={{ gap: 8 }}>
                <Text style={styles.modalTitle}>
                  Kasa Hareketi #{detayHareket.id} ({detayHareket.tip})
                </Text>
                <Text style={styles.detayLine}>Kategori: {detayHareket.kategori || '-'}</Text>
                <Text style={styles.detayLine}>Ödeme Türü: {detayHareket.odemeTuru}</Text>
                <Text style={styles.detayLine}>Tutar: {tl(detayHareket.tutar)}</Text>
                {!!detayHareket.maliyet && (
                  <Text style={styles.detayLine}>Maliyet: {tl(detayHareket.maliyet)}</Text>
                )}
                {!!detayHareket.kar && (
                  <Text style={styles.detayLine}>Kâr: {tl(detayHareket.kar)}</Text>
                )}
                <Text style={styles.detayLine}>Açıklama: {detayHareket.aciklama || '-'}</Text>
                <View style={{ flexDirection: 'row', gap: 8, marginTop: 6 }}>
                  <Pressable
                    style={[styles.saveBtn, { backgroundColor: COLORS.infoSoft }]}
                    onPress={() => openLinkedService(detayHareket)}
                  >
                    <Text style={{ color: COLORS.info, fontWeight: '900' }}>🔧 Servisi Aç</Text>
                  </Pressable>
                  <Pressable
                    style={[styles.saveBtn, { backgroundColor: COLORS.dangerSoft }]}
                    onPress={() => handleDeleteHareket(detayHareket)}
                  >
                    <Text style={{ color: COLORS.danger, fontWeight: '900' }}>🗑 Sil</Text>
                  </Pressable>
                </View>
              </View>
            )}
          </Pressable>
        </Pressable>
      </Modal>

      <ServisDetayModal
        servis={linkedServis}
        onClose={() => setLinkedServis(null)}
        onEdit={() => setLinkedServis(null)}
        onUpdated={load}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, paddingHorizontal: 16, paddingTop: 12, gap: 8 },
  headerRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  title: { color: COLORS.text, fontSize: 21, fontWeight: '900' },
  hdrBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 5,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    height: 34,
  },
  hdrBtnText: { color: COLORS.accent, fontSize: 11.5, fontWeight: '800' },
  hdrIconBtn: {
    width: 34,
    height: 34,
    borderRadius: RADIUS.pill,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 11,
    paddingVertical: 6,
  },
  miniChip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 9,
    height: 38,
    justifyContent: 'center',
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  kpiRow: { flexDirection: 'row', gap: 8 },
  kpi: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 10,
  },
  kpiLabel: { color: COLORS.muted, fontSize: 9.5, fontWeight: '800', letterSpacing: 0.4 },
  kpiVal: { fontSize: 16, fontWeight: '900', marginTop: 3 },
  kpiSub: { color: COLORS.dim, fontSize: 10, marginTop: 2 },
  payStrip: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  payItem: { color: COLORS.muted, fontSize: 11, fontWeight: '700' },
  addBtn: {
    flex: 1,
    height: 40,
    borderRadius: RADIUS.md,
    alignItems: 'center',
    justifyContent: 'center',
  },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 11,
    gap: 8,
  },
  tipBadge: { borderRadius: RADIUS.pill, paddingHorizontal: 7, paddingVertical: 2 },
  rowKat: { color: COLORS.accent, fontSize: 11, fontWeight: '800' },
  rowTime: { color: COLORS.dim, fontSize: 10.5 },
  rowTitle: { color: COLORS.text, fontSize: 13.5, fontWeight: '700' },
  rowSub: { color: COLORS.muted, fontSize: 11 },
  rowAmt: { fontSize: 14, fontWeight: '900' },
  empty: { color: COLORS.muted, textAlign: 'center', marginTop: 40 },
  modalBackdrop: { flex: 1 },
  modalBackdropInner: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.75)',
    justifyContent: 'center',
    padding: 20,
  },
  modalCard: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.xl,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 16,
    maxHeight: '88%',
  },
  modalTitle: { color: COLORS.accent, fontSize: 16, fontWeight: '900' },
  lbl: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  input: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
    color: COLORS.text,
  },
  cancelBtn: {
    flex: 1,
    height: 44,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.surface2,
    alignItems: 'center',
    justifyContent: 'center',
  },
  saveBtn: {
    flex: 1,
    height: 44,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    alignItems: 'center',
    justifyContent: 'center',
  },
  detayLine: { color: COLORS.text, fontSize: 13, fontWeight: '600' },
  errBanner: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
    backgroundColor: COLORS.dangerSoft,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    paddingVertical: 8,
  },
  errText: { color: COLORS.danger, fontSize: 12, fontWeight: '700', flex: 1 },
  retryBtn: {
    backgroundColor: COLORS.danger,
    borderRadius: RADIUS.sm,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  retryText: { color: '#FFF', fontWeight: '900', fontSize: 11.5 },
});

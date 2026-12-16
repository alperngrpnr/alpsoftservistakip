import React, { useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  KeyboardAvoidingView,
  Linking,
  Modal,
  Platform,
  Pressable,
  ScrollView,
  Share,
  StyleSheet,
  Switch,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { RandevuDto } from '../types/api';
import { openWhatsApp } from '../utils/deviceUtils';

interface RandevularSectionProps {
  list: RandevuDto[];
  onRefresh: () => Promise<void>;
}

type SegmentType = 'bugun' | 'bekleyen' | 'tumu';

const GUNLER = [
  { id: '1', label: 'Pazartesi' },
  { id: '2', label: 'Salı' },
  { id: '3', label: 'Çarşamba' },
  { id: '4', label: 'Perşembe' },
  { id: '5', label: 'Cuma' },
  { id: '6', label: 'Cumartesi' },
  { id: '7', label: 'Pazar' },
];
const SAATLER = Array.from({ length: 15 }, (_, i) => `${String(i + 8).padStart(2, '0')}:00`);
const ARALIKLAR = [15, 30, 45, 60];
const KAPASITELER = [1, 2, 3, 4];

export function RandevularSection({ list, onRefresh }: RandevularSectionProps) {
  const { session } = useAuth();
  const [search, setSearch] = useState('');
  const [segment, setSegment] = useState<SegmentType>('tumu');
  const [dateFilter, setDateFilter] = useState('');

  // Ayarlar modal
  const [ayarOpen, setAyarOpen] = useState(false);
  const [ayarLoading, setAyarLoading] = useState(false);
  const [aktif, setAktif] = useState(true);
  const [adres, setAdres] = useState('');
  const [gunler, setGunler] = useState<string[]>(['1', '2', '3', '4', '5', '6']);
  const [baslangic, setBaslangic] = useState('09:00');
  const [bitis, setBitis] = useState('19:00');
  const [aralik, setAralik] = useState(30);
  const [kapasite, setKapasite] = useState(1);

  const todayIso = new Date().toISOString().slice(0, 10);

  const stats = useMemo(() => {
    const bugun = list.filter((r) => (r.randevuTarihi || '').slice(0, 10) === todayIso).length;
    const bekleyen = list.filter((r) =>
      (r.durum || '').toLowerCase().includes('bekl')
    ).length;
    const onaylanan = list.filter((r) =>
      (r.durum || '').toLowerCase().includes('onay')
    ).length;
    return { bugun, bekleyen, onaylanan, toplam: list.length };
  }, [list, todayIso]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    const df = dateFilter.trim();
    return list.filter((x) => {
      if (df && (x.randevuTarihi || '').slice(0, 10) !== df) return false;
      if (segment === 'bugun' && (x.randevuTarihi || '').slice(0, 10) !== todayIso) {
        return false;
      }
      if (segment === 'bekleyen' && !(x.durum || '').toLowerCase().includes('bekl')) {
        return false;
      }
      if (!q) return true;
      return `${x.musteriAdi} ${x.telefon} ${x.cihazOzet} ${x.marka} ${x.islemTuru}`
        .toLowerCase()
        .includes(q);
    });
  }, [list, search, segment, dateFilter, todayIso]);

  const copyBookingLink = async () => {
    const companyId = session?.companyId || 1;
    const url = `https://alpsoftservistakip.com/randevu/${companyId}`;
    await Share.share({
      message: `Online Servis Randevu Linkimiz:\n${url}`,
    });
  };

  const openAyarlar = async () => {
    setAyarOpen(true);
    setAyarLoading(true);
    const res = await api.getRandevuAyarlar(session?.companyId || 1);
    setAyarLoading(false);
    if (res.ok && res.data) {
      setAktif(res.data.aktif);
      setAdres(res.data.address);
      setGunler(
        res.data.calismaGunleri
          ? res.data.calismaGunleri.split(',').filter(Boolean)
          : ['1', '2', '3', '4', '5', '6']
      );
      setBaslangic(res.data.baslangicSaati || '09:00');
      setBitis(res.data.bitisSaati || '19:00');
      setAralik(res.data.randevuAraligiDk || 30);
      setKapasite(res.data.ayniSaatteMaksimum || 1);
    }
  };

  const saveAyarlar = async () => {
    setAyarLoading(true);
    const res = await api.saveRandevuAyarlar({
      companyId: session?.companyId || 1,
      address: adres.trim(),
      baslangicSaati: baslangic,
      bitisSaati: bitis,
      randevuAraligiDk: aralik,
      calismaGunleri: gunler.join(','),
      ayniSaatteMaksimum: kapasite,
      aktif,
      otoOnay: true,
    });
    setAyarLoading(false);
    if (res.ok) {
      Alert.alert('Başarılı', 'Randevu ve çalışma saatleri ayarları kaydedildi!');
      setAyarOpen(false);
    } else {
      Alert.alert('Hata', res.error || 'Ayarlar kaydedilemedi.');
    }
  };

  const sendWhatsAppTeyit = (item: RandevuDto) => {
    const msg = `Merhaba Sn. ${item.musteriAdi}, ${item.randevuTarihi} ${item.randevuSaati ? `saat ${item.randevuSaati}` : ''} tarihli ${item.cihazOzet} cihazınız için servis randevunuz oluşturulmuştur. Belirtilen saatte servisimize bekleriz. - ${session?.companyName || 'Alpsoft'}`;
    openWhatsApp(item.telefon, msg);
  };

  const changeDurum = async (id: number, durum: string) => {
    const res = await api.updateRandevuDurum(id, durum);
    if (res.ok) await onRefresh();
    else Alert.alert('Hata', res.error);
  };

  return (
    <View style={{ flex: 1, gap: 10 }}>
      {/* Özet İstatistik Kartları */}
      <View style={styles.kpiRow}>
        <StatBox label="BUGÜN" value={stats.bugun} color={COLORS.accent} />
        <StatBox label="BEKLEYEN" value={stats.bekleyen} color={COLORS.warning} />
        <StatBox label="ONAYLI" value={stats.onaylanan} color={COLORS.success} />
        <StatBox label="TOPLAM" value={stats.toplam} color={COLORS.info} />
      </View>

      {/* Link & Ayarlar & Yenile */}
      <View style={{ flexDirection: 'row', gap: 6 }}>
        <Pressable style={styles.toolBtn} onPress={copyBookingLink}>
          <Ionicons name="link-outline" size={15} color={COLORS.accent} />
          <Text style={styles.toolText}>Randevu Linki</Text>
        </Pressable>
        <Pressable style={styles.toolBtn} onPress={openAyarlar}>
          <Ionicons name="settings-outline" size={15} color={COLORS.info} />
          <Text style={[styles.toolText, { color: COLORS.info }]}>Çalışma Ayarları</Text>
        </Pressable>
        <Pressable style={styles.iconBtn} onPress={onRefresh}>
          <Ionicons name="refresh" size={17} color={COLORS.text} />
        </Pressable>
      </View>

      {/* Segmentli Filtreler */}
      <View style={{ flexDirection: 'row', gap: 6 }}>
        {(
          [
            ['bugun', '⚡ Bugün'],
            ['bekleyen', '⏳ Bekleyenler'],
            ['tumu', '📋 Tümü'],
          ] as const
        ).map(([k, lbl]) => (
          <Pressable
            key={k}
            style={[styles.segBtn, segment === k && styles.segBtnActive]}
            onPress={() => setSegment(k)}
          >
            <Text style={[styles.segText, segment === k && { color: COLORS.bg }]}>{lbl}</Text>
          </Pressable>
        ))}
      </View>

      <View style={{ flexDirection: 'row', gap: 6 }}>
        <TextInput
          style={[styles.input, { flex: 1.4, minHeight: 42 }]}
          value={search}
          onChangeText={setSearch}
          placeholder="Müşteri, tel, cihaz..."
          placeholderTextColor={COLORS.dim}
        />
        <TextInput
          style={[styles.input, { flex: 1, minHeight: 42 }]}
          value={dateFilter}
          onChangeText={setDateFilter}
          placeholder="YYYY-AA-GG"
          placeholderTextColor={COLORS.dim}
          maxLength={10}
        />
        {(!!dateFilter || !!search || segment !== 'tumu') && (
          <Pressable
            style={styles.resetBtn}
            onPress={() => {
              setDateFilter('');
              setSearch('');
              setSegment('tumu');
            }}
          >
            <Text style={{ color: COLORS.danger, fontWeight: '800', fontSize: 11.5 }}>Sıfırla</Text>
          </Pressable>
        )}
      </View>

      <FlatList
        data={filtered}
        keyExtractor={(x) => String(x.id)}
        contentContainerStyle={{ gap: 8, paddingBottom: 24 }}
        ListEmptyComponent={<Text style={styles.empty}>Randevu bulunamadı.</Text>}
        renderItem={({ item }) => (
          <View style={styles.card}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
              <Text style={styles.cTitle}>{item.musteriAdi}</Text>
              <View style={styles.badge}>
                <Text style={styles.badgeText}>{item.durum}</Text>
              </View>
            </View>
            <Text style={styles.cSub}>
              📅 {item.randevuTarihi || '-'} {item.randevuSaati ? `· ⏰ ${item.randevuSaati}` : ''} · 📞{' '}
              {item.telefon}
            </Text>
            <Text style={styles.cSub}>
              📱 {item.marka ? `${item.marka} ${item.model}` : item.cihazOzet}
              {item.islemTuru ? ` · İşlem: ${item.islemTuru}` : ''}
            </Text>
            {!!item.notlar && <Text style={styles.cNot}>Not: {item.notlar}</Text>}

            <ScrollView
              horizontal
              showsHorizontalScrollIndicator={false}
              contentContainerStyle={{ gap: 6, marginTop: 6 }}
            >
              <Pressable style={styles.actBtn} onPress={() => sendWhatsAppTeyit(item)}>
                <Ionicons name="logo-whatsapp" size={14} color={COLORS.success} />
                <Text style={[styles.actText, { color: COLORS.success }]}>WhatsApp</Text>
              </Pressable>
              <Pressable style={styles.actBtn} onPress={() => changeDurum(item.id, 'Onaylandı')}>
                <Text style={[styles.actText, { color: COLORS.info }]}>Onayla</Text>
              </Pressable>
              <Pressable style={styles.actBtn} onPress={() => changeDurum(item.id, 'Tamamlandı')}>
                <Text style={[styles.actText, { color: COLORS.accent }]}>Tamamlandı</Text>
              </Pressable>
              <Pressable
                style={styles.actBtn}
                onPress={() => changeDurum(item.id, 'Servise Dönüştürüldü')}
              >
                <Text style={[styles.actText, { color: COLORS.text }]}>Servise Al</Text>
              </Pressable>
              <Pressable style={styles.actBtn} onPress={() => changeDurum(item.id, 'İptal Edildi')}>
                <Text style={[styles.actText, { color: COLORS.danger }]}>İptal Et</Text>
              </Pressable>
            </ScrollView>
          </View>
        )}
      />

      {/* Randevu & Çalışma Saatleri Ayarları Modal */}
      <Modal visible={ayarOpen} animationType="slide" onRequestClose={() => setAyarOpen(false)}>
        <KeyboardAvoidingView
          style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }}
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        >
          <View style={styles.ayarHeader}>
            <Text style={styles.ayarTitle}>Randevu & Çalışma Saatleri</Text>
            <Pressable onPress={() => setAyarOpen(false)}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>

          {ayarLoading ? (
            <ActivityIndicator color={COLORS.accent} style={{ marginTop: 40 }} />
          ) : (
            <ScrollView contentContainerStyle={{ padding: 16, gap: 12, paddingBottom: 40 }}>
              <View style={styles.switchRow}>
                <Text style={styles.switchLabel}>Online Randevu Sistemi Aktif</Text>
                <Switch value={aktif} onValueChange={setAktif} trackColor={{ true: COLORS.accent }} />
              </View>

              <Text style={styles.lbl}>Dükkan / Servis Adresi</Text>
              <TextInput
                style={[styles.input, { height: 64, paddingTop: 10 }]}
                value={adres}
                onChangeText={setAdres}
                multiline
                placeholder="Dükkan açık adresi..."
                placeholderTextColor={COLORS.dim}
              />
              {!!adres.trim() && (
                <Pressable
                  style={styles.mapBtn}
                  onPress={() =>
                    Linking.openURL(
                      `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(adres)}`
                    ).catch(() => {})
                  }
                >
                  <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 12.5 }}>
                    📍 Haritada Gör
                  </Text>
                </Pressable>
              )}

              <Text style={styles.lbl}>Randevu Kabul Edilen Günler</Text>
              <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
                {GUNLER.map((g) => {
                  const sel = gunler.includes(g.id);
                  return (
                    <Pressable
                      key={g.id}
                      style={[styles.chip, sel && styles.chipActive]}
                      onPress={() =>
                        setGunler((prev) =>
                          sel ? prev.filter((x) => x !== g.id) : [...prev, g.id]
                        )
                      }
                    >
                      <Text style={[styles.chipText, sel && { color: COLORS.bg }]}>
                        {g.label}
                      </Text>
                    </Pressable>
                  );
                })}
              </View>

              <Text style={styles.lbl}>Açılış Saati ({baslangic})</Text>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
                {SAATLER.map((s) => (
                  <Pressable
                    key={s}
                    style={[styles.chip, baslangic === s && styles.chipActive]}
                    onPress={() => setBaslangic(s)}
                  >
                    <Text style={[styles.chipText, baslangic === s && { color: COLORS.bg }]}>{s}</Text>
                  </Pressable>
                ))}
              </ScrollView>

              <Text style={styles.lbl}>Kapanış Saati ({bitis})</Text>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
                {SAATLER.map((s) => (
                  <Pressable
                    key={s}
                    style={[styles.chip, bitis === s && styles.chipActive]}
                    onPress={() => setBitis(s)}
                  >
                    <Text style={[styles.chipText, bitis === s && { color: COLORS.bg }]}>{s}</Text>
                  </Pressable>
                ))}
              </ScrollView>

              <Text style={styles.lbl}>Randevu Süresi</Text>
              <View style={{ flexDirection: 'row', gap: 6 }}>
                {ARALIKLAR.map((a) => (
                  <Pressable
                    key={a}
                    style={[styles.segBtn, aralik === a && styles.segBtnActive]}
                    onPress={() => setAralik(a)}
                  >
                    <Text style={[styles.segText, aralik === a && { color: COLORS.bg }]}>
                      {a} dk
                    </Text>
                  </Pressable>
                ))}
              </View>

              <Text style={styles.lbl}>Aynı Saatte Maksimum Kapasite</Text>
              <View style={{ flexDirection: 'row', gap: 6 }}>
                {KAPASITELER.map((k) => (
                  <Pressable
                    key={k}
                    style={[styles.segBtn, kapasite === k && styles.segBtnActive]}
                    onPress={() => setKapasite(k)}
                  >
                    <Text style={[styles.segText, kapasite === k && { color: COLORS.bg }]}>
                      {k} Kişi
                    </Text>
                  </Pressable>
                ))}
              </View>

              <Pressable style={styles.saveBtn} onPress={saveAyarlar}>
                <Text style={{ color: COLORS.bg, fontWeight: '900', fontSize: 15 }}>
                  💾 Ayarları Kaydet
                </Text>
              </Pressable>
            </ScrollView>
          )}
        </KeyboardAvoidingView>
      </Modal>
    </View>
  );
}

function StatBox({ label, value, color }: { label: string; value: number; color: string }) {
  return (
    <View style={styles.statBox}>
      <Text style={[styles.statVal, { color }]}>{value}</Text>
      <Text style={styles.statLbl}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  kpiRow: { flexDirection: 'row', gap: 6 },
  statBox: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingVertical: 8,
    alignItems: 'center',
  },
  statVal: { fontSize: 16, fontWeight: '900' },
  statLbl: { color: COLORS.muted, fontSize: 9.5, fontWeight: '800', marginTop: 2 },
  toolBtn: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 5,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    minHeight: 42,
    paddingVertical: 8,
  },
  toolText: { color: COLORS.accent, fontWeight: '800', fontSize: 11.5 },
  iconBtn: {
    width: 38,
    minHeight: 42,
    paddingVertical: 8,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  segBtn: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingVertical: 8,
    alignItems: 'center',
  },
  segBtnActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  segText: { color: COLORS.text, fontWeight: '800', fontSize: 11.5 },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
    color: COLORS.text,
    fontSize: 13,
  },
  resetBtn: {
    backgroundColor: COLORS.dangerSoft,
    borderRadius: RADIUS.md,
    paddingHorizontal: 10,
    justifyContent: 'center',
  },
  card: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
    gap: 3,
  },
  cTitle: { color: COLORS.text, fontWeight: '800', fontSize: 14 },
  badge: {
    backgroundColor: COLORS.infoSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 8,
    paddingVertical: 2,
  },
  badgeText: { color: COLORS.info, fontSize: 10.5, fontWeight: '800' },
  cSub: { color: COLORS.muted, fontSize: 11.5 },
  cNot: { color: COLORS.textSecondary, fontSize: 11.5, fontStyle: 'italic' },
  actBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.sm,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  actText: { fontWeight: '800', fontSize: 11.5 },
  empty: { color: COLORS.muted, textAlign: 'center', marginTop: 32 },
  ayarHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingHorizontal: 18,
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderColor: COLORS.border,
  },
  ayarTitle: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  switchRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
  },
  switchLabel: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  lbl: { color: COLORS.accent, fontSize: 11.5, fontWeight: '800', marginTop: 4 },
  mapBtn: {
    alignSelf: 'flex-start',
    backgroundColor: COLORS.infoSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 6,
  },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.text, fontWeight: '700', fontSize: 12 },
  saveBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 50,
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 10,
  },
});

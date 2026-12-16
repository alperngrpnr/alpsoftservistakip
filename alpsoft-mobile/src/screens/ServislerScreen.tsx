import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Alert,
  FlatList,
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
import { FisEtiketModal } from '../components/FisEtiketModal';
import { MusteriBildirimModal } from '../components/MusteriBildirimModal';
import { ServisDetayModal } from '../components/ServisDetayModal';
import { YeniServisModal } from '../components/YeniServisModal';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { KayitliCihazDto } from '../types/api';

const FILTERS = [
  'Tümü',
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
  'İade / İptal',
];

export function ServislerScreen({ initialFilter }: { initialFilter?: string }) {
  const { session, branchVersion } = useAuth();
  const [list, setList] = useState<KayitliCihazDto[]>([]);
  const [refreshing, setRefreshing] = useState(false);
  const [netError, setNetError] = useState('');
  const [query, setQuery] = useState('');
  const [dateFilter, setDateFilter] = useState('');
  const [filter, setFilter] = useState(initialFilter || 'Tümü');
  const [selected, setSelected] = useState<KayitliCihazDto | null>(null);
  const [yeniOpen, setYeniOpen] = useState(false);
  const [editingServis, setEditingServis] = useState<KayitliCihazDto | null>(null);
  const [bildirimTarget, setBildirimTarget] = useState<KayitliCihazDto | null>(null);
  const [fisTarget, setFisTarget] = useState<{
    servis: KayitliCihazDto;
    mode: 'fis' | 'etiket';
  } | null>(null);

  useEffect(() => {
    if (initialFilter) setFilter(initialFilter);
  }, [initialFilter]);

  const load = useCallback(async () => {
    setRefreshing(true);
    setNetError('');
    const res = await api.getServisler();
    if (res.ok) {
      setList(res.data);
    } else if (res.error) {
      setNetError(res.error);
    }
    setRefreshing(false);
  }, []);

  useEffect(() => {
    load();
  }, [load, session?.activeBranchId, branchVersion]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    const df = dateFilter.trim();
    return list.filter((item) => {
      if (filter !== 'Tümü' && item.servisDurumu !== filter) return false;
      if (df) {
        const itemDate = (item.kayitTarihi || '').slice(0, 10);
        if (itemDate !== df) return false;
      }
      if (!q) return true;
      return (
        item.isimSoyisim.toLowerCase().includes(q) ||
        item.cepTelefonu.toLowerCase().includes(q) ||
        (item.bayiAdi || '').toLowerCase().includes(q) ||
        `${item.marka} ${item.model}`.toLowerCase().includes(q) ||
        String(item.id).includes(q)
      );
    });
  }, [list, query, filter, dateFilter]);

  const openContextActions = (item: KayitliCihazDto) => {
    const srvNo = `SRV-${String(item.id).padStart(6, '0')}`;
    Alert.alert(`${srvNo} · ${item.isimSoyisim}`, 'Hızlı Servis Aksiyonu Seçin', [
      { text: 'Müşteriye Bildir (WA / SMS)', onPress: () => setBildirimTarget(item) },
      { text: 'Fiş Yazdır', onPress: () => setFisTarget({ servis: item, mode: 'fis' }) },
      { text: 'Cihaz Etiketi Yazdır', onPress: () => setFisTarget({ servis: item, mode: 'etiket' }) },
      {
        text: 'Kayıt Detayı / Düzenle',
        onPress: () => {
          setEditingServis(item);
          setYeniOpen(true);
        },
      },
      { text: 'Vazgeç', style: 'cancel' },
    ]);
  };

  const todayIso = new Date().toISOString().slice(0, 10);

  return (
    <View style={styles.root}>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
        <Text style={styles.title}>Servis Kayıtları ({filtered.length})</Text>
        <Pressable
          style={{ backgroundColor: COLORS.accent, borderRadius: RADIUS.pill, paddingHorizontal: 14, paddingVertical: 8 }}
          onPress={() => {
            setEditingServis(null);
            setYeniOpen(true);
          }}
        >
          <Text style={{ color: COLORS.bg, fontWeight: '800', fontSize: 12.5 }}>+ Yeni Servis</Text>
        </Pressable>
      </View>

      <View style={styles.searchWrap}>
        <Ionicons name="search" size={18} color={COLORS.dim} />
        <TextInput
          style={styles.searchInput}
          value={query}
          onChangeText={setQuery}
          placeholder="Müşteri, bayi, telefon, marka/model veya SRV no..."
          placeholderTextColor={COLORS.dim}
        />
        {!!query && (
          <Pressable onPress={() => setQuery('')}>
            <Ionicons name="close-circle" size={18} color={COLORS.dim} />
          </Pressable>
        )}
      </View>

      {/* Tarih Filtresi & Hızlı Temizle */}
      <View style={styles.dateRow}>
        <View style={styles.dateInputWrap}>
          <Ionicons name="calendar-outline" size={15} color={COLORS.muted} />
          <TextInput
            style={styles.dateInput}
            value={dateFilter}
            onChangeText={setDateFilter}
            placeholder="Tarih (YYYY-AA-GG)"
            placeholderTextColor={COLORS.dim}
            maxLength={10}
          />
        </View>
        <Pressable
          style={[styles.dateChip, dateFilter === todayIso && styles.chipActive]}
          onPress={() => setDateFilter(dateFilter === todayIso ? '' : todayIso)}
        >
          <Text style={[styles.dateChipText, dateFilter === todayIso && { color: COLORS.bg }]}>
            Bugün
          </Text>
        </Pressable>
        {(!!dateFilter || filter !== 'Tümü' || !!query) && (
          <Pressable
            style={styles.clearBtn}
            onPress={() => {
              setDateFilter('');
              setFilter('Tümü');
              setQuery('');
            }}
          >
            <Text style={styles.clearBtnText}>Temizle</Text>
          </Pressable>
        )}
      </View>

      <ScrollView
        horizontal
        showsHorizontalScrollIndicator={false}
        style={{ flexGrow: 0 }}
        contentContainerStyle={{ gap: 6, alignItems: 'center', paddingVertical: 3 }}
      >
        {FILTERS.map((f) => {
          const active = f === filter;
          return (
            <Pressable
              key={f}
              style={[styles.chip, active && styles.chipActive]}
              onPress={() => setFilter(f)}
            >
              <Text style={[styles.chipText, active && styles.chipTextActive]}>
                {f}
              </Text>
            </Pressable>
          );
        })}
      </ScrollView>

      {!!netError && (
        <View style={styles.errBanner}>
          <Text style={styles.errText} numberOfLines={2}>
            ⚠️ {netError}
          </Text>
          <Pressable style={styles.retryBtn} onPress={load}>
            <Text style={styles.retryText}>Tekrar Dene</Text>
          </Pressable>
        </View>
      )}

      <FlatList
        data={filtered}
        keyExtractor={(item) => String(item.id)}
        initialNumToRender={15}
        maxToRenderPerBatch={15}
        windowSize={7}
        removeClippedSubviews={Platform.OS === 'android'}
        contentContainerStyle={{ paddingBottom: 110, gap: 10 }}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={load}
            tintColor={COLORS.accent}
          />
        }
        ListEmptyComponent={
          <Text style={styles.empty}>Kayıtlı servis bulunamadı.</Text>
        }
        renderItem={({ item }) => {
          const tarihStr = item.kayitTarihi
            ? new Date(item.kayitTarihi).toLocaleString('tr-TR', {
                day: '2-digit',
                month: '2-digit',
                year: 'numeric',
                hour: '2-digit',
                minute: '2-digit',
              })
            : '-';
          return (
            <Pressable
              style={styles.card}
              onPress={() => setSelected(item)}
              onLongPress={() => openContextActions(item)}
            >
              <View style={styles.cardTop}>
                <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
                  <Text style={styles.srvNo}>
                    SRV-{String(item.id).padStart(6, '0')}
                  </Text>
                  <Text style={styles.dateText}>{tarihStr}</Text>
                </View>
                <View style={styles.statusBadge}>
                  <Text style={styles.statusText}>{item.servisDurumu}</Text>
                </View>
              </View>

              <Text style={styles.customer}>{item.isimSoyisim}</Text>
              <Text style={styles.device}>
                {item.cihazTuru ? `${item.cihazTuru} · ` : ''}
                {item.marka} {item.model} · {item.cepTelefonu}
              </Text>

              {(!!item.bayiAdi || !!item.branchName) && (
                <Text style={styles.metaText}>
                  {item.bayiAdi ? `Bayi: ${item.bayiAdi}` : ''}
                  {item.bayiAdi && item.branchName ? ' · ' : ''}
                  {item.branchName ? `Şube: ${item.branchName}` : ''}
                </Text>
              )}

              {!!item.arizaAciklamasi && (
                <Text numberOfLines={2} style={styles.issue}>
                  Arıza: {item.arizaAciklamasi}
                </Text>
              )}
              {!!item.yapilanIslem && (
                <Text numberOfLines={1} style={styles.doneText}>
                  İşlem: {item.yapilanIslem}
                </Text>
              )}

              <View style={styles.cardActions}>
                <Pressable
                  style={styles.miniAct}
                  onPress={() => setBildirimTarget(item)}
                >
                  <Ionicons name="chatbubble-ellipses-outline" size={14} color={COLORS.success} />
                  <Text style={[styles.miniActText, { color: COLORS.success }]}>Bildir</Text>
                </Pressable>
                <Pressable
                  style={styles.miniAct}
                  onPress={() => setFisTarget({ servis: item, mode: 'fis' })}
                >
                  <Ionicons name="receipt-outline" size={14} color={COLORS.accent} />
                  <Text style={[styles.miniActText, { color: COLORS.accent }]}>Fiş</Text>
                </Pressable>
                <Pressable
                  style={styles.miniAct}
                  onPress={() => setFisTarget({ servis: item, mode: 'etiket' })}
                >
                  <Ionicons name="pricetag-outline" size={14} color={COLORS.info} />
                  <Text style={[styles.miniActText, { color: COLORS.info }]}>Etiket</Text>
                </Pressable>
                <Pressable
                  style={styles.miniAct}
                  onPress={() => {
                    setEditingServis(item);
                    setYeniOpen(true);
                  }}
                >
                  <Ionicons name="create-outline" size={14} color={COLORS.text} />
                  <Text style={[styles.miniActText, { color: COLORS.text }]}>Düzenle</Text>
                </Pressable>
              </View>
            </Pressable>
          );
        }}
      />

      <ServisDetayModal
        servis={selected}
        onClose={() => setSelected(null)}
        onEdit={(s) => {
          setEditingServis(s);
          setYeniOpen(true);
        }}
        onUpdated={load}
      />

      <YeniServisModal
        visible={yeniOpen}
        editingServis={editingServis}
        onClose={() => {
          setYeniOpen(false);
          setEditingServis(null);
        }}
        onCreated={load}
      />

      <MusteriBildirimModal
        visible={Boolean(bildirimTarget)}
        servis={bildirimTarget}
        onClose={() => setBildirimTarget(null)}
        onFiyatOnaySent={load}
      />

      <FisEtiketModal
        visible={Boolean(fisTarget)}
        mode={fisTarget?.mode || 'fis'}
        servis={fisTarget?.servis || null}
        onClose={() => setFisTarget(null)}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, paddingHorizontal: 16, paddingTop: 12, gap: 10 },
  title: { color: COLORS.text, fontSize: 20, fontWeight: '900' },
  searchWrap: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
  },
  searchInput: { flex: 1, color: COLORS.text, fontSize: 13.5 },
  dateRow: { flexDirection: 'row', alignItems: 'center', gap: 8 },
  dateInputWrap: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 10,
    height: 36,
  },
  dateInput: { flex: 1, color: COLORS.text, fontSize: 12 },
  dateChip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  dateChipText: { color: COLORS.text, fontSize: 11.5, fontWeight: '700' },
  clearBtn: {
    backgroundColor: COLORS.dangerSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 7,
  },
  clearBtnText: { color: COLORS.danger, fontSize: 11.5, fontWeight: '800' },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 6,
  },
  chipActive: {
    backgroundColor: COLORS.accent,
    borderColor: COLORS.accent,
  },
  chipText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  chipTextActive: { color: COLORS.bg },
  card: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 14,
    gap: 4,
  },
  cardTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  srvNo: { color: COLORS.accent, fontWeight: '800', fontSize: 12 },
  dateText: { color: COLORS.dim, fontSize: 11, fontWeight: '600' },
  statusBadge: {
    backgroundColor: COLORS.infoSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 3,
  },
  statusText: { color: COLORS.info, fontSize: 10.5, fontWeight: '800' },
  customer: { color: COLORS.text, fontSize: 15, fontWeight: '800' },
  device: { color: COLORS.muted, fontSize: 12.5 },
  metaText: { color: COLORS.dim, fontSize: 11.5, fontWeight: '600' },
  issue: { color: COLORS.textSecondary, fontSize: 12, marginTop: 2 },
  doneText: { color: COLORS.success, fontSize: 11.5, fontWeight: '600' },
  cardActions: {
    flexDirection: 'row',
    gap: 6,
    marginTop: 8,
    paddingTop: 8,
    borderTopWidth: 1,
    borderColor: COLORS.border,
  },
  miniAct: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 4,
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.sm,
    paddingVertical: 6,
  },
  miniActText: { fontSize: 11, fontWeight: '800' },
  empty: { color: COLORS.muted, textAlign: 'center', marginTop: 40 },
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

import React, { useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  KeyboardAvoidingView,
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
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { DisServisDto } from '../types/api';

interface DisServisSectionProps {
  list: DisServisDto[];
  onRefresh: () => Promise<void>;
}

export function DisServisSection({ list, onRefresh }: DisServisSectionProps) {
  const [search, setSearch] = useState('');
  const [dateFilter, setDateFilter] = useState('');
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<DisServisDto | null>(null);
  const [saving, setSaving] = useState(false);

  const [isimSoyisim, setIsimSoyisim] = useState('');
  const [cepTelefonu, setCepTelefonu] = useState('');
  const [marka, setMarka] = useState('');
  const [model, setModel] = useState('');
  const [ariza, setAriza] = useState('');
  const [yetkiliBayi, setYetkiliBayi] = useState('');
  const [ilgiliTeknisyen, setIlgiliTeknisyen] = useState('');
  const [durum, setDurum] = useState("Dış Servis'te");
  const [fiyat, setFiyat] = useState('');

  const openNew = () => {
    setEditing(null);
    setIsimSoyisim('');
    setCepTelefonu('');
    setMarka('');
    setModel('');
    setAriza('');
    setYetkiliBayi('');
    setIlgiliTeknisyen('');
    setDurum("Dış Servis'te");
    setFiyat('');
    setFormOpen(true);
  };

  const openEdit = (item: DisServisDto) => {
    setEditing(item);
    setIsimSoyisim(item.isimSoyisim || '');
    setCepTelefonu(item.cepTelefonu || '');
    setMarka(item.marka || '');
    setModel(item.model || '');
    setAriza(item.ariza || '');
    setYetkiliBayi(item.yetkiliBayi || item.bayiAdi || '');
    setIlgiliTeknisyen(item.ilgiliTeknisyen || '');
    setDurum(item.durum || "Dış Servis'te");
    setFiyat(item.fiyat > 0 ? String(item.fiyat) : '');
    setFormOpen(true);
  };

  const handleSave = async () => {
    if (!isimSoyisim.trim() || !yetkiliBayi.trim()) {
      Alert.alert('Uyarı', 'Müşteri adı ve Dış Servis / Bayi adı zorunludur.');
      return;
    }
    setSaving(true);
    const res = editing
      ? await api.updateDisServis(editing.id, {
          isimSoyisim,
          cepTelefonu,
          marka,
          model,
          ariza,
          yetkiliBayi,
          ilgiliTeknisyen,
          durum,
          fiyat: parseFloat((fiyat || '0').replace(',', '.')) || 0,
        })
      : await api.createDisServis({
          isimSoyisim,
          cepTelefonu,
          marka,
          model,
          ariza,
          yetkiliBayi,
          ilgiliTeknisyen,
        });
    setSaving(false);
    if (res.ok) {
      setFormOpen(false);
      await onRefresh();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const printFis = async (item: DisServisDto) => {
    const tarih = item.kayitTarihi
      ? new Date(item.kayitTarihi).toLocaleString('tr-TR')
      : '-';
    const text = [
      `ALPSOFT DIŞ SERVİS FİŞİ`,
      `Kayıt No : DS-${String(item.id).padStart(5, '0')}`,
      `Tarih    : ${tarih}`,
      `Müşteri  : ${item.isimSoyisim} (${item.cepTelefonu || '-'})`,
      `Cihaz    : ${item.marka} ${item.model}`,
      `Arıza    : ${item.ariza || '-'}`,
      `Dış Serv.: ${item.yetkiliBayi || item.bayiAdi || '-'}`,
      `Teknisyen: ${item.ilgiliTeknisyen || '-'}`,
      `Durum    : ${item.durum}`,
      `Ücret    : ${item.fiyat.toFixed(2)} ₺`,
    ].join('\n');
    await Share.share({ message: text });
  };

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    const df = dateFilter.trim();
    return list.filter((x) => {
      if (df && (x.kayitTarihi || '').slice(0, 10) !== df) return false;
      if (!q) return true;
      return `${x.isimSoyisim} ${x.cepTelefonu} ${x.marka} ${x.model} ${x.bayiAdi} ${x.yetkiliBayi} ${x.ariza}`
        .toLowerCase()
        .includes(q);
    });
  }, [list, search, dateFilter]);

  return (
    <View style={{ flex: 1, gap: 10 }}>
      <View style={styles.topRow}>
        <Pressable style={styles.newBtn} onPress={openNew}>
          <Ionicons name="add-circle-outline" size={18} color={COLORS.bg} />
          <Text style={styles.newBtnText}>Yeni Dış Servis Kaydı</Text>
        </Pressable>
      </View>

      <TextInput
        style={styles.input}
        value={search}
        onChangeText={setSearch}
        placeholder="Müşteri, telefon, bayi veya cihaz ara..."
        placeholderTextColor={COLORS.dim}
      />

      <View style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
        <TextInput
          style={[styles.input, { flex: 1, minHeight: 42 }]}
          value={dateFilter}
          onChangeText={setDateFilter}
          placeholder="Tarih Filtresi (YYYY-AA-GG)"
          placeholderTextColor={COLORS.dim}
          maxLength={10}
        />
        {(!!dateFilter || !!search) && (
          <Pressable
            style={styles.clearBtn}
            onPress={() => {
              setDateFilter('');
              setSearch('');
            }}
          >
            <Text style={styles.clearBtnText}>Temizle</Text>
          </Pressable>
        )}
      </View>

      <FlatList
        data={filtered}
        keyExtractor={(x) => String(x.id)}
        contentContainerStyle={{ gap: 8, paddingBottom: 24 }}
        ListEmptyComponent={<Text style={styles.empty}>Dış servis kaydı bulunamadı.</Text>}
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
            <Pressable style={styles.card} onPress={() => openEdit(item)}>
              <View style={{ flex: 1, gap: 3 }}>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                  <Text style={styles.cTitle}>
                    {item.marka} {item.model} · {item.isimSoyisim}
                  </Text>
                  <Text style={styles.cVal}>{item.fiyat.toFixed(0)} ₺</Text>
                </View>
                <Text style={styles.cSub}>
                  📅 {tarihStr} · 📞 {item.cepTelefonu || '-'}
                </Text>
                <Text style={styles.cSub}>
                  🏢 {item.yetkiliBayi || item.bayiAdi || '-'} · 📌 {item.durum}
                </Text>
                {!!item.ariza && (
                  <Text numberOfLines={2} style={styles.cAriza}>
                    Arıza: {item.ariza}
                  </Text>
                )}
                <View style={{ flexDirection: 'row', gap: 8, marginTop: 6 }}>
                  <Pressable style={styles.miniBtn} onPress={() => printFis(item)}>
                    <Ionicons name="receipt-outline" size={14} color={COLORS.accent} />
                    <Text style={styles.miniBtnText}>Fiş Yazdır</Text>
                  </Pressable>
                  <Pressable style={styles.miniBtn} onPress={() => openEdit(item)}>
                    <Ionicons name="create-outline" size={14} color={COLORS.info} />
                    <Text style={[styles.miniBtnText, { color: COLORS.info }]}>Detay / Düzenle</Text>
                  </Pressable>
                </View>
              </View>
            </Pressable>
          );
        }}
      />

      <Modal visible={formOpen} transparent animationType="fade" onRequestClose={() => setFormOpen(false)}>
        <KeyboardAvoidingView
          style={styles.modalBackdrop}
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        >
          <View style={styles.modalCard}>
            <ScrollView contentContainerStyle={{ gap: 8 }} keyboardShouldPersistTaps="handled">
              <Text style={styles.modalTitle}>
                {editing ? `Dış Servis Düzenle (#${editing.id})` : 'Yeni Dış Servis Kaydı'}
              </Text>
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
                placeholder="Telefon Numarası"
                placeholderTextColor={COLORS.dim}
                keyboardType="phone-pad"
              />
              <View style={{ flexDirection: 'row', gap: 8 }}>
                <TextInput
                  style={[styles.input, { flex: 1 }]}
                  value={marka}
                  onChangeText={setMarka}
                  placeholder="Marka"
                  placeholderTextColor={COLORS.dim}
                />
                <TextInput
                  style={[styles.input, { flex: 1 }]}
                  value={model}
                  onChangeText={setModel}
                  placeholder="Model"
                  placeholderTextColor={COLORS.dim}
                />
              </View>
              <TextInput
                style={styles.input}
                value={yetkiliBayi}
                onChangeText={setYetkiliBayi}
                placeholder="Dış Servis Adı / Bayi *"
                placeholderTextColor={COLORS.dim}
              />
              <TextInput
                style={styles.input}
                value={ilgiliTeknisyen}
                onChangeText={setIlgiliTeknisyen}
                placeholder="İlgili Teknisyen / Kişi"
                placeholderTextColor={COLORS.dim}
              />
              <TextInput
                style={[styles.input, { height: 64, paddingTop: 10 }]}
                value={ariza}
                onChangeText={setAriza}
                placeholder="Arıza Detayı"
                placeholderTextColor={COLORS.dim}
                multiline
              />
              {editing && (
                <View style={{ flexDirection: 'row', gap: 8 }}>
                  <TextInput
                    style={[styles.input, { flex: 1 }]}
                    value={durum}
                    onChangeText={setDurum}
                    placeholder="Durum"
                    placeholderTextColor={COLORS.dim}
                  />
                  <TextInput
                    style={[styles.input, { width: 110 }]}
                    value={fiyat}
                    onChangeText={setFiyat}
                    placeholder="Fiyat (₺)"
                    placeholderTextColor={COLORS.dim}
                    keyboardType="decimal-pad"
                  />
                </View>
              )}
              <View style={{ flexDirection: 'row', gap: 8, marginTop: 6 }}>
                <Pressable style={styles.cancelBtn} onPress={() => setFormOpen(false)}>
                  <Text style={{ color: COLORS.text, fontWeight: '700' }}>İptal</Text>
                </Pressable>
                <Pressable style={styles.saveBtn} onPress={handleSave} disabled={saving}>
                  {saving ? (
                    <ActivityIndicator color={COLORS.bg} />
                  ) : (
                    <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Kaydet</Text>
                  )}
                </Pressable>
              </View>
            </ScrollView>
          </View>
        </KeyboardAvoidingView>
      </Modal>
    </View>
  );
}

const styles = StyleSheet.create({
  topRow: { flexDirection: 'row', gap: 8 },
  newBtn: {
    flex: 1,
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 44,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  newBtnText: { color: COLORS.bg, fontWeight: '900', fontSize: 13.5 },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
    color: COLORS.text,
    fontSize: 13.5,
  },
  clearBtn: {
    backgroundColor: COLORS.dangerSoft,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    minHeight: 42,
    paddingVertical: 8,
    justifyContent: 'center',
  },
  clearBtnText: { color: COLORS.danger, fontWeight: '800', fontSize: 12 },
  card: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
  },
  cTitle: { color: COLORS.text, fontWeight: '800', fontSize: 13.5, flex: 1 },
  cSub: { color: COLORS.muted, fontSize: 11.5 },
  cAriza: { color: COLORS.textSecondary, fontSize: 11.5, marginTop: 2 },
  cVal: { color: COLORS.accent, fontWeight: '900', fontSize: 13.5 },
  miniBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.sm,
    paddingHorizontal: 10,
    paddingVertical: 8,
  },
  miniBtnText: { color: COLORS.accent, fontWeight: '800', fontSize: 11.5 },
  empty: { color: COLORS.muted, textAlign: 'center', marginTop: 32 },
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
    maxHeight: '88%',
  },
  modalTitle: { color: COLORS.accent, fontSize: 16, fontWeight: '900', marginBottom: 4 },
  cancelBtn: {
    flex: 1,
    height: 46,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.surface2,
    alignItems: 'center',
    justifyContent: 'center',
  },
  saveBtn: {
    flex: 2,
    height: 46,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    alignItems: 'center',
    justifyContent: 'center',
  },
});

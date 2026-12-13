import React, { useEffect, useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  KeyboardAvoidingView,
  Modal,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { StokUrunDto, ToptanciListeDto } from '../types/api';

interface MalAlimModalProps {
  visible: boolean;
  initialUrun?: StokUrunDto | null;
  onClose: () => void;
  onSaved: () => void;
}

const ODEME_DURUMLARI = ['Peşin', 'Açık Hesap', 'Kısmi Ödeme'];

export function MalAlimModal({
  visible,
  initialUrun,
  onClose,
  onSaved,
}: MalAlimModalProps) {
  const [urunler, setUrunler] = useState<StokUrunDto[]>([]);
  const [toptancilar, setToptancilar] = useState<ToptanciListeDto[]>([]);
  const [seciliUrun, setSeciliUrun] = useState<StokUrunDto | null>(null);
  const [seciliTop, setSeciliTop] = useState<ToptanciListeDto | null>(null);
  const [adet, setAdet] = useState('1');
  const [birimUsd, setBirimUsd] = useState('');
  const [yeniSatisUsd, setYeniSatisUsd] = useState('');
  const [odemeDurumu, setOdemeDurumu] = useState('Peşin');
  const [odenenUsd, setOdenenUsd] = useState('');
  const [aciklama, setAciklama] = useState('');
  const [saving, setSaving] = useState(false);

  const [urunPicker, setUrunPicker] = useState(false);
  const [urunQuery, setUrunQuery] = useState('');
  const [topPicker, setTopPicker] = useState(false);
  const [topQuery, setTopQuery] = useState('');

  useEffect(() => {
    if (!visible) return;
    setSeciliTop(null);
    setOdemeDurumu('Peşin');
    setOdenenUsd('');
    setAciklama('');
    setAdet('1');
    (async () => {
      const [uRes, tRes] = await Promise.all([
        api.getStokListele(),
        api.getToptancilar(),
      ]);
      if (uRes.ok) {
        setUrunler(uRes.data);
        const target = initialUrun || uRes.data[0] || null;
        setSeciliUrun(target);
        if (target) setBirimUsd(String(target.alisFiyati || ''));
      }
      if (tRes.ok) setToptancilar(tRes.data);
    })();
  }, [visible, initialUrun]);

  const filteredUrunler = useMemo(() => {
    const q = urunQuery.trim().toLowerCase();
    if (!q) return urunler;
    return urunler.filter((u) =>
      `${u.urunAdi} ${u.barkod} ${u.marka}`.toLowerCase().includes(q)
    );
  }, [urunler, urunQuery]);

  const filteredTop = useMemo(() => {
    const q = topQuery.trim().toLowerCase();
    if (!q) return toptancilar;
    return toptancilar.filter((t) => t.firmaAdi.toLowerCase().includes(q));
  }, [toptancilar, topQuery]);

  const handleSave = async () => {
    if (!seciliUrun) {
      Alert.alert('Uyarı', 'Lütfen ürün seçin.');
      return;
    }
    const adetNum = Math.max(1, parseInt(adet || '1', 10) || 1);
    const alisNum = parseFloat((birimUsd || '0').replace(',', '.')) || 0;
    if (alisNum <= 0) {
      Alert.alert('Uyarı', 'Geçerli birim alış fiyatı ($) girin.');
      return;
    }
    const satisNum = yeniSatisUsd.trim()
      ? parseFloat(yeniSatisUsd.replace(',', '.'))
      : null;
    const odenenNum =
      odemeDurumu === 'Kısmi Ödeme'
        ? parseFloat((odenenUsd || '0').replace(',', '.')) || 0
        : undefined;

    setSaving(true);
    const res = await api.postMalAlim({
      urun: seciliUrun,
      adet: adetNum,
      birimAlisUsd: alisNum,
      yeniSatisFiyati: satisNum,
      toptanci: seciliTop,
      odemeDurumu,
      odenenUsd: odenenNum,
      aciklama,
    });
    setSaving(false);

    if (res.ok) {
      setAciklama('');
      setAdet('1');
      setYeniSatisUsd('');
      setSeciliTop(null);
      setOdemeDurumu('Peşin');
      setOdenenUsd('');
      onSaved();
      onClose();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <KeyboardAvoidingView
        style={styles.root}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <View style={styles.header}>
          <Text style={styles.title}>Mal Alım Girişi ($)</Text>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>

        <ScrollView contentContainerStyle={styles.body} keyboardShouldPersistTaps="handled">
          <Pressable
            style={styles.picker}
            onPress={() => {
              setUrunQuery('');
              setUrunPicker(true);
            }}
          >
            <Text style={styles.pickerLabel}>Ürün</Text>
            <Text style={styles.pickerVal} numberOfLines={1}>
              {seciliUrun ? seciliUrun.urunAdi : 'Ürün Seçin'}
            </Text>
          </Pressable>

          <Pressable
            style={styles.picker}
            onPress={() => {
              setTopQuery('');
              setTopPicker(true);
            }}
          >
            <Text style={styles.pickerLabel}>Toptancı</Text>
            <Text style={styles.pickerVal} numberOfLines={1}>
              {seciliTop ? seciliTop.firmaAdi : 'Toptancı Seçin (Opsiyonel)'}
            </Text>
          </Pressable>

          <View style={styles.row}>
            <View style={{ flex: 1 }}>
              <Text style={styles.lbl}>Adet</Text>
              <TextInput
                style={styles.input}
                value={adet}
                onChangeText={setAdet}
                keyboardType="numeric"
              />
            </View>
            <View style={{ flex: 1 }}>
              <Text style={styles.lbl}>Birim Alış ($)</Text>
              <TextInput
                style={styles.input}
                value={birimUsd}
                onChangeText={setBirimUsd}
                keyboardType="decimal-pad"
              />
            </View>
          </View>

          <Text style={styles.lbl}>Yeni Satış Fiyatı ($) (Opsiyonel)</Text>
          <TextInput
            style={styles.input}
            value={yeniSatisUsd}
            onChangeText={setYeniSatisUsd}
            keyboardType="decimal-pad"
            placeholder="Değişmeyecekse boş bırakın"
            placeholderTextColor={COLORS.dim}
          />

          <Text style={styles.lbl}>Ödeme Durumu</Text>
          <View style={styles.chipRow}>
            {ODEME_DURUMLARI.map((o) => (
              <Pressable
                key={o}
                style={[styles.chip, odemeDurumu === o && styles.chipActive]}
                onPress={() => setOdemeDurumu(o)}
              >
                <Text style={[styles.chipText, odemeDurumu === o && { color: COLORS.bg }]}>
                  {o}
                </Text>
              </Pressable>
            ))}
          </View>

          {odemeDurumu === 'Kısmi Ödeme' && (
            <TextInput
              style={styles.input}
              value={odenenUsd}
              onChangeText={setOdenenUsd}
              placeholder="Şimdi Ödenen Tutar ($)"
              placeholderTextColor={COLORS.dim}
              keyboardType="decimal-pad"
            />
          )}

          <TextInput
            style={styles.input}
            value={aciklama}
            onChangeText={setAciklama}
            placeholder="Fatura No / Açıklama"
            placeholderTextColor={COLORS.dim}
          />

          <Pressable
            style={[styles.saveBtn, saving && { opacity: 0.7 }]}
            disabled={saving}
            onPress={handleSave}
          >
            {saving ? (
              <ActivityIndicator color={COLORS.bg} />
            ) : (
              <Text style={styles.saveText}>Mal Alımını Kaydet</Text>
            )}
          </Pressable>
        </ScrollView>

        <Modal
          visible={urunPicker}
          transparent
          animationType="fade"
          onRequestClose={() => setUrunPicker(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setUrunPicker(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Ürün Seç</Text>
              <TextInput
                style={styles.input}
                value={urunQuery}
                onChangeText={setUrunQuery}
                placeholder="Ürün adı veya barkod ara..."
                placeholderTextColor={COLORS.dim}
              />
              <ScrollView style={{ maxHeight: 320 }}>
                {filteredUrunler.map((u) => (
                  <Pressable
                    key={u.urunID}
                    style={styles.modalRow}
                    onPress={() => {
                      setSeciliUrun(u);
                      setBirimUsd(String(u.alisFiyati || ''));
                      setUrunPicker(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>
                      {u.urunAdi} (Stok: {u.mevcutStok})
                    </Text>
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        <Modal
          visible={topPicker}
          transparent
          animationType="fade"
          onRequestClose={() => setTopPicker(false)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setTopPicker(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.modalTitle}>Toptancı Seç</Text>
              <TextInput
                style={styles.input}
                value={topQuery}
                onChangeText={setTopQuery}
                placeholder="Toptancı ara..."
                placeholderTextColor={COLORS.dim}
              />
              <ScrollView style={{ maxHeight: 320 }}>
                {filteredTop.map((t) => (
                  <Pressable
                    key={t.id}
                    style={styles.modalRow}
                    onPress={() => {
                      setSeciliTop(t);
                      setTopPicker(false);
                    }}
                  >
                    <Text style={styles.modalRowText}>{t.firmaAdi}</Text>
                  </Pressable>
                ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>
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
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderColor: COLORS.border,
  },
  title: { color: COLORS.accent, fontSize: 19, fontWeight: '900' },
  body: { padding: 16, gap: 10, paddingBottom: 40 },
  picker: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 46,
    gap: 12,
  },
  pickerLabel: { color: COLORS.muted, fontSize: 12.5, fontWeight: '700' },
  pickerVal: { color: COLORS.text, fontSize: 13.5, fontWeight: '800', flex: 1, textAlign: 'right' },
  row: { flexDirection: 'row', gap: 10 },
  lbl: { color: COLORS.muted, fontSize: 11, fontWeight: '700' },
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
  chipRow: { flexDirection: 'row', gap: 8 },
  chip: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingVertical: 8,
    alignItems: 'center',
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontSize: 12, fontWeight: '700' },
  saveBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 50,
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 8,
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
  modalRow: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 12,
    marginTop: 6,
  },
  modalRowText: { color: COLORS.text, fontWeight: '700', fontSize: 14 },
});

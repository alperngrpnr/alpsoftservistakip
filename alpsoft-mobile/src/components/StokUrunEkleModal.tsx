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
  Switch,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import {
  KategoriDto,
  MarkaDto,
  StokUrunDto,
  ToptanciListeDto,
} from '../types/api';
import { BarcodeModal } from './BarcodeModal';

interface StokUrunEkleModalProps {
  visible: boolean;
  editingUrun?: StokUrunDto | null;
  onClose: () => void;
  onSaved: () => void;
  onOpenBarkodYazdir?: (urun: StokUrunDto) => void;
}

export function StokUrunEkleModal({
  visible,
  editingUrun,
  onClose,
  onSaved,
  onOpenBarkodYazdir,
}: StokUrunEkleModalProps) {
  const [urunAdi, setUrunAdi] = useState('');
  const [urunKodu, setUrunKodu] = useState('');
  const [urunTuru, setUrunTuru] = useState('');
  const [barkod, setBarkod] = useState('');
  const [stok, setStok] = useState('0');
  const [kritik, setKritik] = useState('5');
  const [alisUsd, setAlisUsd] = useState('');
  const [satisUsd, setSatisUsd] = useState('');
  const [aciklama, setAciklama] = useState('');
  const [toptanciHesabinaIsle, setToptanciHesabinaIsle] = useState(false);
  const [ilkOdemeDurumu, setIlkOdemeDurumu] = useState<'Peşin' | 'Açık Hesap'>('Peşin');

  const [kategoriler, setKategoriler] = useState<KategoriDto[]>([]);
  const [markalar, setMarkalar] = useState<MarkaDto[]>([]);
  const [modeller, setModeller] = useState<{ id: number; modelAd: string; markaId: number }[]>([]);
  const [toptancilar, setToptancilar] = useState<ToptanciListeDto[]>([]);

  const [seciliKat, setSeciliKat] = useState<string>('Genel');
  const [seciliMarka, setSeciliMarka] = useState<string>('');
  const [seciliModel, setSeciliModel] = useState<string>('');
  const [seciliTop, setSeciliTop] = useState<ToptanciListeDto | null>(null);

  const [pickerType, setPickerType] = useState<'kat' | 'marka' | 'model' | 'top' | null>(null);
  const [pickerQuery, setPickerQuery] = useState('');
  const [quickAddVal, setQuickAddVal] = useState('');
  const [scannerOpen, setScannerOpen] = useState(false);
  const [saving, setSaving] = useState(false);

  const loadMeta = async () => {
    const [km, mods, top] = await Promise.all([
      api.getKategoriler(),
      api.getModeller(),
      api.getToptancilar(),
    ]);
    setKategoriler(km.kategoriler);
    setMarkalar(km.markalar);
    setModeller(mods);
    if (top.ok) {
      setToptancilar(top.data);
      if (editingUrun?.toptanciID) {
        const found = top.data.find((x) => x.id === editingUrun.toptanciID);
        if (found) setSeciliTop(found);
      }
    }
  };

  useEffect(() => {
    if (!visible) return;
    if (editingUrun) {
      setUrunAdi(editingUrun.urunAdi || '');
      setUrunKodu(editingUrun.urunKodu || '');
      setUrunTuru(editingUrun.urunTuru || '');
      setBarkod(editingUrun.barkod || '');
      setStok(String(editingUrun.mevcutStok ?? 0));
      setKritik(String(editingUrun.kritikStok ?? 5));
      setAlisUsd(String(editingUrun.alisFiyati ?? ''));
      setSatisUsd(String(editingUrun.satisFiyati ?? ''));
      setAciklama(editingUrun.aciklama || '');
      setSeciliKat(editingUrun.kategori || 'Genel');
      setSeciliMarka(editingUrun.marka || '');
      setSeciliModel(editingUrun.model || '');
      setSeciliTop(
        editingUrun.toptanciID
          ? { id: editingUrun.toptanciID, firmaAdi: editingUrun.toptanciAdi || '', telefon: '', guncelBorc: 0 }
          : null
      );
      setToptanciHesabinaIsle(false);
    } else {
      setUrunAdi('');
      setUrunKodu(`BG${String(Math.floor(1000 + Math.random() * 8999))}`);
      setUrunTuru('');
      setBarkod('');
      setStok('0');
      setKritik('5');
      setAlisUsd('');
      setSatisUsd('');
      setAciklama('');
      setSeciliKat('Genel');
      setSeciliMarka('');
      setSeciliModel('');
      setSeciliTop(null);
      setToptanciHesabinaIsle(false);
      setIlkOdemeDurumu('Peşin');
    }
    loadMeta();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visible, editingUrun]);

  const selectedMarkaId = useMemo(() => {
    return markalar.find((m) => m.markaAd === seciliMarka)?.id || 0;
  }, [markalar, seciliMarka]);

  const filteredModeller = useMemo(() => {
    if (!selectedMarkaId) return modeller;
    return modeller.filter((m) => m.markaId === selectedMarkaId);
  }, [modeller, selectedMarkaId]);

  const handleSave = async () => {
    if (!urunAdi.trim()) {
      Alert.alert('Uyarı', 'Ürün adı zorunludur.');
      return;
    }
    const alis = parseFloat((alisUsd || '0').replace(',', '.')) || 0;
    const satis = parseFloat((satisUsd || '0').replace(',', '.')) || 0;
    const mevcutStok = parseInt(stok || '0', 10) || 0;
    const kritikStok = parseInt(kritik || '5', 10) || 5;

    setSaving(true);
    const res = await api.saveStokUrun({
      urunId: editingUrun?.urunID,
      urunAdi,
      urunKodu,
      urunTuru,
      barkod,
      kategori: seciliKat,
      marka: seciliMarka,
      model: seciliModel,
      toptanciId: seciliTop?.id ?? null,
      mevcutStok,
      kritikStok,
      alisFiyati: alis,
      satisFiyati: satis,
      aciklama,
      toptanciHesabinaIsle,
      ilkOdemeDurumu,
    });
    setSaving(false);

    if (res.ok) {
      setUrunAdi('');
      setBarkod('');
      setAlisUsd('');
      setSatisUsd('');
      setSeciliTop(null);
      onSaved();
      onClose();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const handleQuickAdd = async () => {
    if (!quickAddVal.trim() || !pickerType) return;
    if (pickerType === 'kat') {
      await api.addKategori(quickAddVal);
      setSeciliKat(quickAddVal.trim());
    } else if (pickerType === 'marka') {
      await api.addMarka(quickAddVal);
      setSeciliMarka(quickAddVal.trim());
    } else if (pickerType === 'model') {
      if (!selectedMarkaId) {
        Alert.alert('Uyarı', 'Model eklemek için önce bir marka seçin.');
        return;
      }
      await api.addModel(quickAddVal, selectedMarkaId);
      setSeciliModel(quickAddVal.trim());
    }
    setQuickAddVal('');
    await loadMeta();
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <KeyboardAvoidingView
        style={styles.root}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <View style={styles.header}>
          <Text style={styles.title}>
            {editingUrun ? `Ürün Düzenle (#${editingUrun.urunID})` : 'Yeni Stok Ürünü'}
          </Text>
          <View style={{ flexDirection: 'row', gap: 10, alignItems: 'center' }}>
            {editingUrun && onOpenBarkodYazdir && (
              <Pressable
                onPress={() => {
                  onClose();
                  onOpenBarkodYazdir(editingUrun);
                }}
              >
                <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 12.5 }}>
                  🏷️ Barkod Bas
                </Text>
              </Pressable>
            )}
            <Pressable onPress={onClose}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
        </View>

        <ScrollView contentContainerStyle={styles.body} keyboardShouldPersistTaps="handled">
          <TextInput
            style={styles.input}
            value={urunAdi}
            onChangeText={setUrunAdi}
            placeholder="Ürün Adı *"
            placeholderTextColor={COLORS.dim}
          />

          <View style={styles.row}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={urunKodu}
              onChangeText={setUrunKodu}
              placeholder="Stok Kodu (BG0001)"
              placeholderTextColor={COLORS.dim}
            />
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={urunTuru}
              onChangeText={setUrunTuru}
              placeholder="Ürün Türü (Ekran, Batarya...)"
              placeholderTextColor={COLORS.dim}
            />
          </View>

          <View style={{ flexDirection: 'row', gap: 8 }}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={barkod}
              onChangeText={setBarkod}
              placeholder="Barkod"
              placeholderTextColor={COLORS.dim}
            />
            <Pressable style={styles.scanBtn} onPress={() => setScannerOpen(true)}>
              <Ionicons name="barcode-outline" size={22} color={COLORS.bg} />
            </Pressable>
          </View>

          <Pressable
            style={styles.picker}
            onPress={() => {
              setPickerQuery('');
              setPickerType('kat');
            }}
          >
            <Text style={styles.pickerLabel}>Kategori</Text>
            <Text style={styles.pickerVal}>{seciliKat}</Text>
          </Pressable>

          <Pressable
            style={styles.picker}
            onPress={() => {
              setPickerQuery('');
              setPickerType('marka');
            }}
          >
            <Text style={styles.pickerLabel}>Marka</Text>
            <Text style={styles.pickerVal}>{seciliMarka || 'Seçiniz'}</Text>
          </Pressable>

          <Pressable
            style={styles.picker}
            onPress={() => {
              setPickerQuery('');
              setPickerType('model');
            }}
          >
            <Text style={styles.pickerLabel}>Model</Text>
            <Text style={styles.pickerVal}>{seciliModel || 'Seçiniz'}</Text>
          </Pressable>

          <Pressable
            style={styles.picker}
            onPress={() => {
              setPickerQuery('');
              setPickerType('top');
            }}
          >
            <Text style={styles.pickerLabel}>Tedarikçi / Toptancı</Text>
            <Text style={styles.pickerVal}>{seciliTop ? seciliTop.firmaAdi : 'Seçiniz'}</Text>
          </Pressable>

          <View style={styles.row}>
            <View style={{ flex: 1 }}>
              <Text style={styles.lbl}>Mevcut Stok</Text>
              <TextInput
                style={styles.input}
                value={stok}
                onChangeText={setStok}
                keyboardType="numeric"
              />
            </View>
            <View style={{ flex: 1 }}>
              <Text style={styles.lbl}>Kritik Eşik</Text>
              <TextInput
                style={styles.input}
                value={kritik}
                onChangeText={setKritik}
                keyboardType="numeric"
              />
            </View>
          </View>

          <View style={styles.row}>
            <View style={{ flex: 1 }}>
              <Text style={styles.lbl}>Alış Fiyatı ($)</Text>
              <TextInput
                style={styles.input}
                value={alisUsd}
                onChangeText={setAlisUsd}
                keyboardType="decimal-pad"
                placeholder="0.00"
                placeholderTextColor={COLORS.dim}
              />
            </View>
            <View style={{ flex: 1 }}>
              <Text style={styles.lbl}>Satış Fiyatı ($)</Text>
              <TextInput
                style={styles.input}
                value={satisUsd}
                onChangeText={setSatisUsd}
                keyboardType="decimal-pad"
                placeholder="0.00"
                placeholderTextColor={COLORS.dim}
              />
            </View>
          </View>

          {!editingUrun && (
            <View style={styles.cardBox}>
              <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                <Text style={{ color: COLORS.text, fontSize: 12, fontWeight: '700', flex: 1 }}>
                  İlk stok alımını Stok Mal Alımları tablosuna kaydet
                </Text>
                <Switch
                  value={toptanciHesabinaIsle}
                  onValueChange={setToptanciHesabinaIsle}
                  trackColor={{ true: COLORS.accent }}
                />
              </View>
              {toptanciHesabinaIsle && (
                <View style={{ flexDirection: 'row', gap: 6, marginTop: 6 }}>
                  {(['Peşin', 'Açık Hesap'] as const).map((o) => (
                    <Pressable
                      key={o}
                      style={[styles.chip, ilkOdemeDurumu === o && styles.chipActive]}
                      onPress={() => setIlkOdemeDurumu(o)}
                    >
                      <Text style={[styles.chipText, ilkOdemeDurumu === o && { color: COLORS.bg }]}>
                        {o}
                      </Text>
                    </Pressable>
                  ))}
                </View>
              )}
            </View>
          )}

          <TextInput
            style={[styles.input, { height: 64, paddingTop: 10 }]}
            value={aciklama}
            onChangeText={setAciklama}
            placeholder="Ürün Notu / Açıklama"
            placeholderTextColor={COLORS.dim}
            multiline
            textAlignVertical="top"
          />

          <Pressable
            style={[styles.saveBtn, saving && { opacity: 0.7 }]}
            disabled={saving}
            onPress={handleSave}
          >
            {saving ? (
              <ActivityIndicator color={COLORS.bg} />
            ) : (
              <Text style={styles.saveText}>
                {editingUrun ? 'Değişiklikleri Kaydet' : 'Ürünü Kaydet'}
              </Text>
            )}
          </Pressable>
        </ScrollView>

        <Modal
          visible={pickerType !== null}
          transparent
          animationType="fade"
          onRequestClose={() => setPickerType(null)}
        >
          <Pressable style={styles.modalBackdrop} onPress={() => setPickerType(null)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                <Text style={styles.modalTitle}>
                  {pickerType === 'kat'
                    ? 'Kategori Seç'
                    : pickerType === 'marka'
                      ? 'Marka Seç'
                      : pickerType === 'model'
                        ? 'Model Seç'
                        : 'Toptancı Seç'}
                </Text>
                <Pressable
                  onPress={() => {
                    if (pickerType === 'kat') setSeciliKat('Genel');
                    else if (pickerType === 'marka') {
                      setSeciliMarka('');
                      setSeciliModel('');
                    } else if (pickerType === 'model') setSeciliModel('');
                    else if (pickerType === 'top') setSeciliTop(null);
                    setPickerType(null);
                  }}
                >
                  <Text style={{ color: COLORS.danger, fontSize: 12, fontWeight: '800' }}>Temizle</Text>
                </Pressable>
              </View>

              <TextInput
                style={styles.input}
                value={pickerQuery}
                onChangeText={setPickerQuery}
                placeholder="Ara..."
                placeholderTextColor={COLORS.dim}
              />

              {pickerType !== 'top' && (
                <View style={{ flexDirection: 'row', gap: 6 }}>
                  <TextInput
                    style={[styles.input, { flex: 1, height: 40 }]}
                    value={quickAddVal}
                    onChangeText={setQuickAddVal}
                    placeholder="Yeni ekle..."
                    placeholderTextColor={COLORS.dim}
                  />
                  <Pressable style={styles.quickAddBtn} onPress={handleQuickAdd}>
                    <Text style={{ color: COLORS.bg, fontWeight: '900', fontSize: 12 }}>+ Ekle</Text>
                  </Pressable>
                </View>
              )}

              <ScrollView style={{ maxHeight: 280 }}>
                {pickerType === 'kat' &&
                  kategoriler
                    .filter((k) => k.ad.toLowerCase().includes(pickerQuery.trim().toLowerCase()))
                    .map((k) => (
                      <Pressable
                        key={k.id}
                        style={styles.modalRow}
                        onPress={() => {
                          setSeciliKat(k.ad);
                          setPickerType(null);
                        }}
                      >
                        <Text style={styles.modalRowText}>{k.ad}</Text>
                      </Pressable>
                    ))}
                {pickerType === 'marka' &&
                  markalar
                    .filter((m) => m.markaAd.toLowerCase().includes(pickerQuery.trim().toLowerCase()))
                    .map((m) => (
                      <Pressable
                        key={m.id}
                        style={styles.modalRow}
                        onPress={() => {
                          setSeciliMarka(m.markaAd);
                          setSeciliModel('');
                          setPickerType(null);
                        }}
                      >
                        <Text style={styles.modalRowText}>{m.markaAd}</Text>
                      </Pressable>
                    ))}
                {pickerType === 'model' &&
                  filteredModeller
                    .filter((m) => m.modelAd.toLowerCase().includes(pickerQuery.trim().toLowerCase()))
                    .map((m) => (
                      <Pressable
                        key={m.id}
                        style={styles.modalRow}
                        onPress={() => {
                          setSeciliModel(m.modelAd);
                          setPickerType(null);
                        }}
                      >
                        <Text style={styles.modalRowText}>{m.modelAd}</Text>
                      </Pressable>
                    ))}
                {pickerType === 'top' &&
                  toptancilar
                    .filter((t) =>
                      t.firmaAdi.toLowerCase().includes(pickerQuery.trim().toLowerCase())
                    )
                    .map((t) => (
                      <Pressable
                        key={t.id}
                        style={styles.modalRow}
                        onPress={() => {
                          setSeciliTop(t);
                          setPickerType(null);
                        }}
                      >
                        <Text style={styles.modalRowText}>{t.firmaAdi}</Text>
                      </Pressable>
                    ))}
              </ScrollView>
            </Pressable>
          </Pressable>
        </Modal>

        <BarcodeModal
          visible={scannerOpen}
          onClose={() => setScannerOpen(false)}
          onScanned={(code) => setBarkod(code)}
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
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderColor: COLORS.border,
  },
  title: { color: COLORS.accent, fontSize: 19, fontWeight: '900' },
  body: { padding: 16, gap: 10, paddingBottom: 40 },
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
  row: { flexDirection: 'row', gap: 10 },
  lbl: { color: COLORS.muted, fontSize: 11, fontWeight: '700', marginBottom: 4 },
  scanBtn: {
    width: 46,
    height: 46,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    alignItems: 'center',
    justifyContent: 'center',
  },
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
  },
  pickerLabel: { color: COLORS.muted, fontSize: 12.5, fontWeight: '700' },
  pickerVal: { color: COLORS.text, fontSize: 13.5, fontWeight: '800' },
  cardBox: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
  },
  chip: {
    flex: 1,
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingVertical: 7,
    alignItems: 'center',
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.text, fontWeight: '700', fontSize: 12 },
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
  quickAddBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    justifyContent: 'center',
  },
  modalRow: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 12,
    marginTop: 6,
  },
  modalRowText: { color: COLORS.text, fontWeight: '700', fontSize: 14 },
});

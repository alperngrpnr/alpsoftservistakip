import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Alert,
  FlatList,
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
import {
  StokMalAlimKayitDto,
  ToptanciDetayDto,
  ToptanciListeDto,
} from '../types/api';

interface ToptanciYonetimModalProps {
  visible: boolean;
  onClose: () => void;
}

export function ToptanciYonetimModal({ visible, onClose }: ToptanciYonetimModalProps) {
  const [viewMode, setViewMode] = useState<'bakiyeler' | 'alimGecmisi'>('bakiyeler');
  const [toptancilar, setToptancilar] = useState<ToptanciListeDto[]>([]);
  const [malAlimlari, setMalAlimlari] = useState<StokMalAlimKayitDto[]>([]);
  const [search, setSearch] = useState('');
  const [startStr, setStartStr] = useState('');
  const [endStr, setEndStr] = useState('');

  // Ekle / Düzenle
  const [formOpen, setFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [fFirma, setFFirma] = useState('');
  const [fTel, setFTel] = useState('');
  const [fIban, setFIban] = useState('');
  const [fAciklama, setFAciklama] = useState('');

  // Detay
  const [detay, setDetay] = useState<ToptanciDetayDto | null>(null);
  const [detaySearch, setDetaySearch] = useState('');
  const [odemeOpen, setOdemeOpen] = useState(false);
  const [odemeUsd, setOdemeUsd] = useState('');
  const [odemeAciklama, setOdemeAciklama] = useState('');
  const [odemeTuru, setOdemeTuru] = useState('Nakit');

  // Parça Alımı Ekle (Detay içinden)
  const [alimOpen, setAlimOpen] = useState(false);
  const [pAdi, setPAdi] = useState('');
  const [pAdet, setPAdet] = useState('1');
  const [pBirim, setPBirim] = useState('');
  const [pOdenen, setPOdenen] = useState('0');
  const [pAciklama, setPAciklama] = useState('');

  const loadAll = useCallback(async () => {
    const [tRes, mRes] = await Promise.all([api.getToptancilar(), api.getMalAlimlari()]);
    if (tRes.ok) setToptancilar(tRes.data);
    setMalAlimlari(mRes.ok ? mRes.data : []);
  }, []);

  useEffect(() => {
    if (visible) loadAll();
  }, [visible, loadAll]);

  const openDetay = async (id: number) => {
    const r = await api.getToptanciDetay(id);
    if (r.ok && r.data) setDetay(r.data);
  };

  const applyQuickRange = (r: 'tumu' | 'bugun' | 'hafta' | 'ay') => {
    const now = new Date();
    const fmt = (d: Date) => d.toISOString().slice(0, 10);
    if (r === 'tumu') {
      setStartStr('');
      setEndStr('');
    } else if (r === 'bugun') {
      setStartStr(fmt(now));
      setEndStr(fmt(now));
    } else if (r === 'hafta') {
      const d = new Date(now);
      d.setDate(d.getDate() - 7);
      setStartStr(fmt(d));
      setEndStr(fmt(now));
    } else if (r === 'ay') {
      setStartStr(fmt(new Date(now.getFullYear(), now.getMonth(), 1)));
      setEndStr(fmt(now));
    }
  };

  const filteredTop = useMemo(() => {
    const q = search.trim().toLowerCase();
    return toptancilar.filter((t) => !q || `${t.firmaAdi} ${t.telefon}`.toLowerCase().includes(q));
  }, [toptancilar, search]);

  const filteredAlim = useMemo(() => {
    const q = search.trim().toLowerCase();
    return malAlimlari.filter((m) => {
      const d = (m.alimTarihi || '').slice(0, 10);
      if (startStr.trim() && d < startStr.trim()) return false;
      if (endStr.trim() && d > endStr.trim()) return false;
      if (!q) return true;
      return `${m.urunAdi} ${m.toptanciAdi}`.toLowerCase().includes(q);
    });
  }, [malAlimlari, search, startStr, endStr]);

  const filteredParcalar = useMemo(() => {
    if (!detay) return [];
    const q = detaySearch.trim().toLowerCase();
    return detay.parcaAlimlari.filter((p) => !q || p.parcaAdi.toLowerCase().includes(q));
  }, [detay, detaySearch]);

  const toplamAlinanUsd = useMemo(
    () => (detay ? detay.parcaAlimlari.reduce((s, p) => s + p.toplamTutar, 0) : 0),
    [detay]
  );
  const toplamParcaAdet = useMemo(
    () => (detay ? detay.parcaAlimlari.reduce((s, p) => s + p.adet, 0) : 0),
    [detay]
  );

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>Toptancılar ({toptancilar.length})</Text>
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
            <Pressable
              style={styles.newBtn}
              onPress={() => {
                setEditingId(null);
                setFFirma('');
                setFTel('');
                setFIban('');
                setFAciklama('');
                setFormOpen(true);
              }}
            >
              <Text style={styles.newBtnText}>+ Toptancı</Text>
            </Pressable>
            <Pressable onPress={onClose}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
        </View>

        <View style={styles.body}>
          <View style={{ flexDirection: 'row', gap: 6 }}>
            <Pressable
              style={[styles.segBtn, viewMode === 'bakiyeler' && styles.chipActive]}
              onPress={() => setViewMode('bakiyeler')}
            >
              <Text style={[styles.segText, viewMode === 'bakiyeler' && { color: COLORS.bg }]}>
                🏢 Toptancı Bakiyeleri
              </Text>
            </Pressable>
            <Pressable
              style={[styles.segBtn, viewMode === 'alimGecmisi' && styles.chipActive]}
              onPress={() => setViewMode('alimGecmisi')}
            >
              <Text style={[styles.segText, viewMode === 'alimGecmisi' && { color: COLORS.bg }]}>
                📦 Alım Geçmişi ({filteredAlim.length})
              </Text>
            </Pressable>
          </View>

          <TextInput
            style={styles.input}
            value={search}
            onChangeText={setSearch}
            placeholder={
              viewMode === 'bakiyeler'
                ? 'Toptancı adı veya telefon ara...'
                : 'Ürün veya toptancı ara...'
            }
            placeholderTextColor={COLORS.dim}
          />

          {viewMode === 'alimGecmisi' && (
            <>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
                {(
                  [
                    ['tumu', 'Tüm Tarihler'],
                    ['bugun', 'Bugün'],
                    ['hafta', 'Bu Hafta'],
                    ['ay', 'Bu Ay'],
                  ] as const
                ).map(([k, lbl]) => (
                  <Pressable key={k} style={styles.chip} onPress={() => applyQuickRange(k)}>
                    <Text style={styles.chipText}>{lbl}</Text>
                  </Pressable>
                ))}
              </ScrollView>
              <View style={{ flexDirection: 'row', gap: 6 }}>
                <TextInput
                  style={[styles.input, { flex: 1, height: 36 }]}
                  value={startStr}
                  onChangeText={setStartStr}
                  placeholder="Başlangıç (YYYY-AA-GG)"
                  placeholderTextColor={COLORS.dim}
                />
                <TextInput
                  style={[styles.input, { flex: 1, height: 36 }]}
                  value={endStr}
                  onChangeText={setEndStr}
                  placeholder="Bitiş (YYYY-AA-GG)"
                  placeholderTextColor={COLORS.dim}
                />
              </View>
            </>
          )}

          {viewMode === 'bakiyeler' ? (
            <FlatList
              data={filteredTop}
              keyExtractor={(t) => String(t.id)}
              initialNumToRender={15}
              maxToRenderPerBatch={15}
              windowSize={7}
              removeClippedSubviews={Platform.OS === 'android'}
              contentContainerStyle={{ gap: 8, paddingBottom: 30 }}
              renderItem={({ item }) => (
                <Pressable style={styles.card} onPress={() => openDetay(item.id)}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.cTitle}>{item.firmaAdi}</Text>
                    <Text style={styles.cSub}>📞 {item.telefon || '-'}</Text>
                  </View>
                  <View style={{ alignItems: 'flex-end', gap: 4 }}>
                    <Text style={{ color: COLORS.danger, fontWeight: '900', fontSize: 14 }}>
                      ${item.guncelBorc.toFixed(2)}
                    </Text>
                    <Pressable
                      onPress={() => {
                        setEditingId(item.id);
                        setFFirma(item.firmaAdi);
                        setFTel(item.telefon);
                        setFIban('');
                        setFAciklama('');
                        setFormOpen(true);
                      }}
                    >
                      <Text style={{ color: COLORS.info, fontSize: 11, fontWeight: '800' }}>Düzenle</Text>
                    </Pressable>
                  </View>
                </Pressable>
              )}
            />
          ) : (
            <FlatList
              data={filteredAlim}
              keyExtractor={(m, i) => `${m.id}-${i}`}
              initialNumToRender={15}
              maxToRenderPerBatch={15}
              windowSize={7}
              removeClippedSubviews={Platform.OS === 'android'}
              contentContainerStyle={{ gap: 8, paddingBottom: 30 }}
              renderItem={({ item }) => (
                <View style={styles.card}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.cTitle}>{item.urunAdi}</Text>
                    <Text style={styles.cSub}>
                      {item.toptanciAdi} · {item.adet} adet · {(item.alimTarihi || '').slice(0, 10)}
                    </Text>
                    <Text style={styles.cSub}>Durum: {item.odemeDurumu}</Text>
                  </View>
                  <Text style={{ color: COLORS.accent, fontWeight: '900', fontSize: 13.5 }}>
                    ${(item.adet * item.birimAlisFiyati).toFixed(2)}
                  </Text>
                </View>
              )}
            />
          )}
        </View>

        {/* Toptancı Ekle / Düzenle */}
        <Modal visible={formOpen} transparent animationType="fade" onRequestClose={() => setFormOpen(false)}>
          <KeyboardAvoidingView style={styles.modalBackdrop} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <ScrollView contentContainerStyle={{ gap: 8 }} keyboardShouldPersistTaps="handled">
                <Text style={styles.title}>{editingId ? 'Toptancı Düzenle' : 'Yeni Toptancı'}</Text>
                <TextInput style={styles.input} value={fFirma} onChangeText={setFFirma} placeholder="Firma Adı *" placeholderTextColor={COLORS.dim} />
                <TextInput style={styles.input} value={fTel} onChangeText={setFTel} placeholder="Telefon" placeholderTextColor={COLORS.dim} keyboardType="phone-pad" />
                <TextInput style={styles.input} value={fIban} onChangeText={setFIban} placeholder="IBAN" placeholderTextColor={COLORS.dim} />
                <TextInput style={styles.input} value={fAciklama} onChangeText={setFAciklama} placeholder="Açıklama" placeholderTextColor={COLORS.dim} />
                <View style={{ flexDirection: 'row', gap: 8, marginTop: 4 }}>
                  <Pressable style={styles.cancelBtn} onPress={() => setFormOpen(false)}>
                    <Text style={{ color: COLORS.text, fontWeight: '700' }}>İptal</Text>
                  </Pressable>
                  <Pressable
                    style={styles.saveBtn}
                    onPress={async () => {
                      if (!fFirma.trim()) {
                        Alert.alert('Uyarı', 'Firma adı zorunludur.');
                        return;
                      }
                      const r = editingId
                        ? await api.updateToptanci(editingId, {
                            firmaAdi: fFirma,
                            telefon: fTel,
                            iban: fIban,
                            aciklama: fAciklama,
                          })
                        : await api.createToptanci({ firmaAdi: fFirma, telefon: fTel });
                      if (r.ok) {
                        setFormOpen(false);
                        await loadAll();
                        if (detay && editingId === detay.id) await openDetay(detay.id);
                      } else {
                        Alert.alert('Hata', r.error);
                      }
                    }}
                  >
                    <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Kaydet</Text>
                  </Pressable>
                </View>
              </ScrollView>
            </Pressable>
          </KeyboardAvoidingView>
        </Modal>

        {/* Toptancı Detay */}
        <Modal visible={detay !== null} animationType="slide" onRequestClose={() => setDetay(null)}>
          <KeyboardAvoidingView style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
            {detay && (
              <>
                <View style={styles.header}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.title}>{detay.firmaAdi}</Text>
                    <Text style={{ color: COLORS.muted, fontSize: 11 }}>
                      📞 {detay.telefon || '-'} {detay.iban ? `· IBAN: ${detay.iban}` : ''}
                    </Text>
                  </View>
                  <Pressable onPress={() => setDetay(null)}>
                    <Ionicons name="close" size={24} color={COLORS.muted} />
                  </Pressable>
                </View>

                <ScrollView contentContainerStyle={{ padding: 16, gap: 10, paddingBottom: 42 }} keyboardShouldPersistTaps="handled">
                  <View style={styles.kpiRow}>
                    <View style={styles.kpiBox}>
                      <Text style={styles.kpiLbl}>GÜNCEL BORÇ</Text>
                      <Text style={[styles.kpiVal, { color: COLORS.danger }]}>${detay.toplamBorc.toFixed(2)}</Text>
                    </View>
                    <View style={styles.kpiBox}>
                      <Text style={styles.kpiLbl}>TOPLAM ALINAN</Text>
                      <Text style={[styles.kpiVal, { color: COLORS.accent }]}>${toplamAlinanUsd.toFixed(2)}</Text>
                    </View>
                    <View style={styles.kpiBox}>
                      <Text style={styles.kpiLbl}>PARÇA ADEDİ</Text>
                      <Text style={[styles.kpiVal, { color: COLORS.info }]}>{toplamParcaAdet}</Text>
                    </View>
                  </View>

                  <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
                    <Pressable style={styles.actBtn} onPress={() => setAlimOpen((p) => !p)}>
                      <Text style={[styles.actText, { color: COLORS.accent }]}>+ Parça Alımı Ekle</Text>
                    </Pressable>
                    <Pressable style={styles.actBtn} onPress={() => setOdemeOpen(true)}>
                      <Text style={[styles.actText, { color: COLORS.success }]}>💳 Ödeme Yap</Text>
                    </Pressable>
                    <Pressable
                      style={styles.actBtn}
                      onPress={() => {
                        setEditingId(detay.id);
                        setFFirma(detay.firmaAdi);
                        setFTel(detay.telefon);
                        setFIban(detay.iban);
                        setFAciklama('');
                        setFormOpen(true);
                      }}
                    >
                      <Text style={[styles.actText, { color: COLORS.info }]}>✏️ Düzenle</Text>
                    </Pressable>
                    <Pressable
                      style={styles.actBtn}
                      onPress={() =>
                        Alert.alert('Toptancıyı Sil', `${detay.firmaAdi} silinsin mi?`, [
                          { text: 'İptal', style: 'cancel' },
                          {
                            text: 'Sil',
                            style: 'destructive',
                            onPress: async () => {
                              const r = await api.deleteToptanci(detay.id);
                              if (r.ok) {
                                setDetay(null);
                                await loadAll();
                              } else Alert.alert('Hata', r.error);
                            },
                          },
                        ])
                      }
                    >
                      <Text style={[styles.actText, { color: COLORS.danger }]}>🗑 Sil</Text>
                    </Pressable>
                  </ScrollView>

                  {alimOpen && (
                    <View style={styles.box}>
                      <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
                        Yeni Parça Alımı Ekle
                      </Text>
                      <TextInput style={styles.input} value={pAdi} onChangeText={setPAdi} placeholder="Parça Adı *" placeholderTextColor={COLORS.dim} />
                      <View style={{ flexDirection: 'row', gap: 6 }}>
                        <TextInput style={[styles.input, { flex: 1 }]} value={pAdet} onChangeText={setPAdet} placeholder="Adet" placeholderTextColor={COLORS.dim} keyboardType="numeric" />
                        <TextInput style={[styles.input, { flex: 1 }]} value={pBirim} onChangeText={setPBirim} placeholder="Birim ($)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
                        <TextInput style={[styles.input, { flex: 1 }]} value={pOdenen} onChangeText={setPOdenen} placeholder="Ödenen ($)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
                      </View>
                      <TextInput style={styles.input} value={pAciklama} onChangeText={setPAciklama} placeholder="Açıklama" placeholderTextColor={COLORS.dim} />
                      <Pressable
                        style={styles.saveBtn}
                        onPress={async () => {
                          const adet = Math.max(1, parseInt(pAdet || '1', 10) || 1);
                          const birim = parseFloat((pBirim || '0').replace(',', '.')) || 0;
                          const odenen = parseFloat((pOdenen || '0').replace(',', '.')) || 0;
                          if (!pAdi.trim() || birim <= 0) {
                            Alert.alert('Uyarı', 'Parça adı ve birim fiyat ($) zorunludur.');
                            return;
                          }
                          const r = await api.addToptanciParcaAlim({
                            toptanciId: detay.id,
                            parcaAdi: pAdi,
                            adet,
                            birimFiyati: birim,
                            odenenTutar: odenen,
                            aciklama: pAciklama,
                          });
                          if (r.ok) {
                            setPAdi('');
                            setPAdet('1');
                            setPBirim('');
                            setPOdenen('0');
                            setPAciklama('');
                            setAlimOpen(false);
                            await openDetay(detay.id);
                            await loadAll();
                          } else Alert.alert('Hata', r.error);
                        }}
                      >
                        <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Parça Alımını Kaydet</Text>
                      </Pressable>
                    </View>
                  )}

                  <TextInput
                    style={styles.input}
                    value={detaySearch}
                    onChangeText={setDetaySearch}
                    placeholder="Parça adına göre ara..."
                    placeholderTextColor={COLORS.dim}
                  />

                  {filteredParcalar.map((p) => {
                    const borclu = Math.max(0, p.toplamTutar - p.odenenTutar);
                    return (
                      <View key={p.id} style={styles.harCard}>
                        <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                          <Text style={{ color: COLORS.text, fontWeight: '800', fontSize: 13 }}>
                            {p.parcaAdi} ({p.adet} x ${p.birimFiyati.toFixed(2)})
                          </Text>
                          <Pressable
                            onPress={() =>
                              Alert.alert('Kaydı Sil', `${p.parcaAdi} silinsin mi?`, [
                                { text: 'İptal', style: 'cancel' },
                                {
                                  text: 'Sil',
                                  style: 'destructive',
                                  onPress: async () => {
                                    await api.deleteToptanciParcaAlim(p.id);
                                    await openDetay(detay.id);
                                    await loadAll();
                                  },
                                },
                              ])
                            }
                          >
                            <Ionicons name="trash-outline" size={17} color={COLORS.danger} />
                          </Pressable>
                        </View>
                        <Text style={{ color: COLORS.muted, fontSize: 11 }}>
                          {(p.islemTarihi || '').slice(0, 10)} · Toplam: ${p.toplamTutar.toFixed(2)} · Ödenen: $
                          {p.odenenTutar.toFixed(2)} · Borç: ${borclu.toFixed(2)}
                        </Text>
                      </View>
                    );
                  })}
                </ScrollView>
              </>
            )}
          </KeyboardAvoidingView>
        </Modal>

        {/* Ödeme Yap Popup */}
        <Modal visible={odemeOpen} transparent animationType="fade" onRequestClose={() => setOdemeOpen(false)}>
          <Pressable style={styles.modalBackdrop} onPress={() => setOdemeOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.title}>Toptancıya Ödeme Yap ($)</Text>
              <TextInput style={styles.input} value={odemeUsd} onChangeText={setOdemeUsd} placeholder="Ödenen Tutar ($)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
              <TextInput style={styles.input} value={odemeAciklama} onChangeText={setOdemeAciklama} placeholder="Açıklama" placeholderTextColor={COLORS.dim} />
              <View style={{ flexDirection: 'row', gap: 6 }}>
                {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                  <Pressable key={o} style={[styles.chip, odemeTuru === o && styles.chipActive]} onPress={() => setOdemeTuru(o)}>
                    <Text style={[styles.chipText, odemeTuru === o && { color: COLORS.bg }]}>{o}</Text>
                  </Pressable>
                ))}
              </View>
              <Pressable
                style={styles.saveBtn}
                onPress={async () => {
                  if (!detay) return;
                  const t = parseFloat((odemeUsd || '0').replace(',', '.'));
                  if (!t || t <= 0) {
                    Alert.alert('Uyarı', 'Geçerli tutar ($) girin.');
                    return;
                  }
                  const r = await api.postToptanciOdeme({
                    toptanciId: detay.id,
                    tutar: t,
                    odemeTuru,
                  });
                  if (r.ok) {
                    setOdemeUsd('');
                    setOdemeAciklama('');
                    setOdemeOpen(false);
                    await openDetay(detay.id);
                    await loadAll();
                  } else Alert.alert('Hata', r.error);
                }}
              >
                <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Ödemeyi Kaydet</Text>
              </Pressable>
            </Pressable>
          </Pressable>
        </Modal>
      </View>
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
  title: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  newBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.pill, paddingHorizontal: 12, paddingVertical: 6 },
  newBtnText: { color: COLORS.bg, fontWeight: '900', fontSize: 12 },
  body: { flex: 1, padding: 16, gap: 8 },
  segBtn: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingVertical: 8,
    alignItems: 'center',
  },
  segText: { color: COLORS.text, fontWeight: '800', fontSize: 12 },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 42,
    color: COLORS.text,
    fontSize: 13,
  },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 11,
    paddingVertical: 6,
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  card: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
    gap: 8,
  },
  cTitle: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  cSub: { color: COLORS.muted, fontSize: 11 },
  kpiRow: { flexDirection: 'row', gap: 6 },
  kpiBox: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 8,
  },
  kpiLbl: { color: COLORS.muted, fontSize: 9, fontWeight: '800' },
  kpiVal: { fontSize: 13.5, fontWeight: '900', marginTop: 2 },
  actBtn: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.sm, paddingHorizontal: 10, paddingVertical: 7 },
  actText: { fontWeight: '800', fontSize: 11.5 },
  box: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.lg, padding: 12, gap: 8 },
  harCard: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 10 },
  saveBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, height: 46, flex: 1.5, alignItems: 'center', justifyContent: 'center' },
  cancelBtn: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.md, height: 46, flex: 1, alignItems: 'center', justifyContent: 'center' },
  modalBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.75)', justifyContent: 'center', padding: 20 },
  modalCard: { backgroundColor: COLORS.surface, borderRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 16, gap: 8 },
});

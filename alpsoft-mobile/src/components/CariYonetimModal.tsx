import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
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
import { CariHareketDto, CariListeDto, KayitliCihazDto } from '../types/api';
import { ServisDetayModal } from './ServisDetayModal';
import { escapeHtml, openWhatsApp, sharePdfFromHtml } from '../utils/deviceUtils';

interface CariYonetimModalProps {
  visible: boolean;
  onClose: () => void;
}

export function CariYonetimModal({ visible, onClose }: CariYonetimModalProps) {
  const { session } = useAuth();
  const [cariler, setCariler] = useState<CariListeDto[]>([]);
  const [search, setSearch] = useState('');
  const [dateRange, setDateRange] = useState<'tumu' | 'bugun' | 'hafta' | 'ay' | 'yil'>('tumu');
  const [startStr, setStartStr] = useState('');
  const [endStr, setEndStr] = useState('');

  // Ekle / Düzenle Formu
  const [formOpen, setFormOpen] = useState(false);
  const [editingCari, setEditingCari] = useState<CariListeDto | null>(null);
  const [fAd, setFAd] = useState('');
  const [fYetkili, setFYetkili] = useState('');
  const [fBayi, setFBayi] = useState('');
  const [fTel, setFTel] = useState('');
  const [fMail, setFMail] = useState('');
  const [fIban, setFIban] = useState('');
  const [fVergiDaire, setFVergiDaire] = useState('');
  const [fVergiNo, setFVergiNo] = useState('');
  const [fOdemeTarih, setFOdemeTarih] = useState('');
  const [fAdres, setFAdres] = useState('');

  // Detay
  const [detayCari, setDetayCari] = useState<CariListeDto | null>(null);
  const [hareketler, setHareketler] = useState<CariHareketDto[]>([]);
  const [harStart, setHarStart] = useState('');
  const [harEnd, setHarEnd] = useState('');
  const [selectedIds, setSelectedIds] = useState<number[]>([]);
  const [tutarInput, setTutarInput] = useState('');
  const [odemeTuru, setOdemeTuru] = useState('Nakit');
  const [aciklamaInput, setAciklamaInput] = useState('');

  // Kısmi Ödeme Popup
  const [kismiTarget, setKismiTarget] = useState<CariHareketDto | null>(null);
  const [kismiTutar, setKismiTutar] = useState('');
  const [kismiOdeme, setKismiOdeme] = useState('Nakit');
  const [kismiKasayaEkle, setKismiKasayaEkle] = useState(true);
  const [kismiVade, setKismiVade] = useState('');

  const [linkedServis, setLinkedServis] = useState<KayitliCihazDto | null>(null);
  const [saving, setSaving] = useState(false);

  const loadCariler = useCallback(async () => {
    const res = await api.getCariler();
    if (res.ok) {
      setCariler(res.data);
      setDetayCari((prev) =>
        prev ? res.data.find((x) => x.cariID === prev.cariID) || prev : null
      );
    }
  }, []);

  useEffect(() => {
    if (visible) loadCariler();
  }, [visible, loadCariler]);

  const applyQuickRange = (r: 'tumu' | 'bugun' | 'hafta' | 'ay' | 'yil') => {
    setDateRange(r);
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
    } else if (r === 'yil') {
      setStartStr(`${now.getFullYear()}-01-01`);
      setEndStr(fmt(now));
    }
  };

  const openForm = (cari: CariListeDto | null) => {
    setEditingCari(cari);
    setFAd(cari?.adSoyadUnvan || '');
    setFYetkili(cari?.yetkiliAdSoyad || '');
    setFBayi(cari?.bayiAdi || '');
    setFTel(cari?.telefon || '');
    setFMail(cari?.ePosta || '');
    setFIban(cari?.iban || '');
    setFVergiDaire(cari?.vergiDairesi || '');
    setFVergiNo(cari?.vergiNo || '');
    setFOdemeTarih(cari?.odemeTarihiStr || '');
    setFAdres(cari?.adres || '');
    setFormOpen(true);
  };

  const handleSaveCari = async () => {
    if (saving) return;
    if (!fAd.trim() || !fTel.trim()) {
      Alert.alert('Uyarı', 'Ad Soyad / Ünvan ve Telefon zorunludur.');
      return;
    }
    setSaving(true);
    const res = editingCari
      ? await api.updateCari(editingCari.cariID, {
          adSoyadUnvan: fAd,
          yetkiliAdSoyad: fYetkili,
          bayiAdi: fBayi,
          telefon: fTel,
          ePosta: fMail,
          adres: fAdres,
          iban: fIban,
          vergiDairesi: fVergiDaire,
          vergiNo: fVergiNo,
          odemeTarihiStr: fOdemeTarih,
        })
      : await api.createCari({
          adSoyadUnvan: fAd,
          yetkiliAdSoyad: fYetkili,
          bayiAdi: fBayi,
          telefon: fTel,
          ePosta: fMail,
          adres: fAdres,
          iban: fIban,
          vergiDairesi: fVergiDaire,
          vergiNo: fVergiNo,
        });
    setSaving(false);
    if (res.ok) {
      setFormOpen(false);
      await loadCariler();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const openCariDetay = async (c: CariListeDto) => {
    setDetayCari(c);
    setSelectedIds([]);
    setTutarInput('');
    setAciklamaInput('');
    const h = await api.getCariHareketler(c.cariID);
    setHareketler(h.ok ? h.data : []);
  };

  const refreshDetayAll = async (cariId: number) => {
    const [listRes, harRes] = await Promise.all([api.getCariler(), api.getCariHareketler(cariId)]);
    if (listRes.ok) {
      setCariler(listRes.data);
      const updated = listRes.data.find((x) => x.cariID === cariId);
      if (updated) setDetayCari(updated);
    }
    setHareketler(harRes.ok ? harRes.data : []);
  };

  const filteredCariler = useMemo(() => {
    const q = search.trim().toLowerCase();
    return cariler.filter((c) => {
      if (!q) return true;
      return `${c.cariID} ${c.adSoyadUnvan} ${c.yetkiliAdSoyad || ''} ${c.bayiAdi} ${c.telefon}`
        .toLowerCase()
        .includes(q);
    });
  }, [cariler, search]);

  const kpis = useMemo(() => {
    const toplamIs = cariler.reduce((s, c) => s + (c.toplamIsTutari || 0), 0);
    const toplamTahsil = cariler.reduce((s, c) => s + (c.toplamOdemeTutari || 0), 0);
    const acikBakiye = cariler.reduce((s, c) => s + c.bakiye, 0);
    return { toplamIs, toplamTahsil, acikBakiye };
  }, [cariler]);

  const filteredHareketler = useMemo(() => {
    return hareketler.filter((h) => {
      const d = (h.islemTarihi || '').slice(0, 10);
      if (harStart.trim() && d < harStart.trim()) return false;
      if (harEnd.trim() && d > harEnd.trim()) return false;
      return true;
    });
  }, [hareketler, harStart, harEnd]);

  const handleCariHareket = async (tip: 'Tahsilat' | 'Borc') => {
    if (!detayCari) return;
    const t = parseFloat((tutarInput || '0').replace(',', '.'));
    if (!t || t <= 0) {
      Alert.alert('Uyarı', 'Lütfen geçerli bir tutar giriniz.');
      return;
    }
    const r = await api.addCariHareket({
      cariId: detayCari.cariID,
      islemTipi: tip,
      tutar: t,
      odemeTuru,
      aciklama: aciklamaInput.trim() || (tip === 'Tahsilat' ? 'Mobil Tahsilat' : 'Mobil Borçlandırma'),
    });
    if (r.ok) {
      setTutarInput('');
      setAciklamaInput('');
      await refreshDetayAll(detayCari.cariID);
    } else {
      Alert.alert('Hata', r.error);
    }
  };

  const shareCariEkstre = async (c: CariListeDto) => {
    const lines = [
      `${(session?.companyName || 'ALPSOFT').toUpperCase()} — CARİ HESAP EKSTRESİ`,
      `Cari: ${c.adSoyadUnvan} (#${c.cariID})`,
      `Telefon: ${c.telefon}`,
      c.bayiAdi ? `Bayi: ${c.bayiAdi}` : '',
      `Güncel Bakiye: ${c.bakiye.toFixed(2)} ₺`,
      `--------------------------------`,
      ...filteredHareketler.slice(0, 30).map(
        (h) =>
          `${(h.islemTarihi || '').slice(0, 10)} | ${h.islemTipi} | ${h.tutar.toFixed(2)} ₺ | ${h.aciklama}`
      ),
    ]
      .filter(Boolean)
      .join('\n');
    const html = `<html><body style="font-family:sans-serif;padding:24px;color:#0f172a">
      <h2>${escapeHtml(session?.companyName || 'ALPSOFT')} — CARİ HESAP EKSTRESİ</h2>
      <p><b>Cari:</b> ${escapeHtml(c.adSoyadUnvan)} (#${c.cariID}) · <b>Tel:</b> ${escapeHtml(c.telefon)}<br/>
      <b>Güncel Bakiye:</b> ${c.bakiye.toFixed(2)} ₺</p>
      <table border="1" cellspacing="0" cellpadding="6" style="width:100%;border-collapse:collapse;font-size:12px">
        <tr><th>İşlem Tarihi</th><th>Ödeme Tarihi</th><th>Tip</th><th>Tutar</th><th>Açıklama</th></tr>
        ${filteredHareketler.slice(0, 40).map((h) => {
          const odemeStr = h.odemeTarihi && new Date(h.odemeTarihi).getFullYear() > 2000
            ? new Date(h.odemeTarihi).toLocaleDateString('tr-TR')
            : '-';
          return `<tr><td>${escapeHtml((h.islemTarihi || '').slice(0, 10))}</td><td>${escapeHtml(odemeStr)}</td><td>${escapeHtml(h.islemTipi)}</td><td>${h.tutar.toFixed(2)} ₺</td><td>${escapeHtml(h.aciklama)}</td></tr>`;
        }).join('')}
      </table>
    </body></html>`;
    await sharePdfFromHtml(html, lines);
  };

  const sendWhatsAppEkstre = (c: CariListeDto) => {
    const msg = `Sayın ${c.adSoyadUnvan}, ${session?.companyName || 'Alpsoft'} nezdindeki güncel cari bakiyeniz: ${c.bakiye.toFixed(2)} ₺.`;
    openWhatsApp(c.telefon, msg);
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>Cari Hesaplar ({filteredCariler.length})</Text>
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
            <Pressable style={styles.newBtn} onPress={() => openForm(null)}>
              <Text style={styles.newBtnText}>+ Yeni Cari</Text>
            </Pressable>
            <Pressable onPress={onClose}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
        </View>

        <View style={styles.body}>
          {/* 3 KPI Kartı */}
          <View style={styles.kpiRow}>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>TOPLAM İŞ</Text>
              <Text style={[styles.kpiVal, { color: COLORS.info }]}>{kpis.toplamIs.toFixed(0)} ₺</Text>
            </View>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>TAHSİL EDİLEN</Text>
              <Text style={[styles.kpiVal, { color: COLORS.success }]}>
                {kpis.toplamTahsil.toFixed(0)} ₺
              </Text>
            </View>
            <View style={styles.kpiBox}>
              <Text style={styles.kpiLbl}>AÇIK BAKİYE</Text>
              <Text style={[styles.kpiVal, { color: COLORS.accent }]}>
                {kpis.acikBakiye.toFixed(0)} ₺
              </Text>
            </View>
          </View>

          <TextInput
            style={styles.input}
            value={search}
            onChangeText={setSearch}
            placeholder="Cari ID, ünvan, yetkili, bayi veya telefon ara..."
            placeholderTextColor={COLORS.dim}
          />

          <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
            {(
              [
                ['tumu', 'Tümü'],
                ['bugun', 'Bugün'],
                ['hafta', 'Bu Hafta'],
                ['ay', 'Bu Ay'],
                ['yil', 'Bu Yıl'],
              ] as const
            ).map(([k, lbl]) => (
              <Pressable
                key={k}
                style={[styles.chip, dateRange === k && styles.chipActive]}
                onPress={() => applyQuickRange(k)}
              >
                <Text style={[styles.chipText, dateRange === k && { color: COLORS.bg }]}>{lbl}</Text>
              </Pressable>
            ))}
          </ScrollView>

          {dateRange !== 'tumu' && (
            <View style={{ flexDirection: 'row', gap: 6 }}>
              <TextInput
                style={[styles.input, { flex: 1, minHeight: 42 }]}
                value={startStr}
                onChangeText={setStartStr}
                placeholder="Başlangıç"
                placeholderTextColor={COLORS.dim}
              />
              <TextInput
                style={[styles.input, { flex: 1, minHeight: 42 }]}
                value={endStr}
                onChangeText={setEndStr}
                placeholder="Bitiş"
                placeholderTextColor={COLORS.dim}
              />
              <Pressable style={styles.clearBtn} onPress={() => applyQuickRange('tumu')}>
                <Text style={{ color: COLORS.danger, fontWeight: '800', fontSize: 11 }}>Temizle</Text>
              </Pressable>
            </View>
          )}

          <FlatList
            data={filteredCariler}
            keyExtractor={(c) => String(c.cariID)}
            initialNumToRender={15}
            maxToRenderPerBatch={15}
            windowSize={7}
            removeClippedSubviews={Platform.OS === 'android'}
            contentContainerStyle={{ gap: 8, paddingBottom: 30 }}
            renderItem={({ item }) => (
              <Pressable style={styles.card} onPress={() => openCariDetay(item)}>
                <View style={{ flex: 1, gap: 2 }}>
                  <Text style={styles.cTitle}>
                    #{item.cariID} · {item.adSoyadUnvan}
                  </Text>
                  <Text style={styles.cSub}>
                    {item.yetkiliAdSoyad ? `Yetkili: ${item.yetkiliAdSoyad} · ` : ''}
                    {item.telefon}
                    {item.bayiAdi ? ` · ${item.bayiAdi}` : ''}
                  </Text>
                  <Text style={styles.cSub}>
                    İş: {item.toplamIsSayisi ?? 0} adet ({(item.toplamIsTutari ?? 0).toFixed(0)} ₺) · Ödenen:{' '}
                    {(item.toplamOdemeTutari ?? 0).toFixed(0)} ₺
                    {item.odemeTarihiStr ? ` · Vade: ${item.odemeTarihiStr}` : ''}
                  </Text>
                </View>
                <View style={{ alignItems: 'flex-end', gap: 4 }}>
                  <Text
                    style={{
                      color: item.bakiye > 0 ? COLORS.danger : COLORS.success,
                      fontWeight: '900',
                      fontSize: 14,
                    }}
                  >
                    {item.bakiye.toFixed(2)} ₺
                  </Text>
                  <Pressable onPress={() => openForm(item)}>
                    <Text style={{ color: COLORS.info, fontSize: 11, fontWeight: '800' }}>Düzenle</Text>
                  </Pressable>
                </View>
              </Pressable>
            )}
          />
        </View>

        {/* Cari Ekle / Düzenle Modalı */}
        <Modal visible={formOpen} animationType="slide" onRequestClose={() => setFormOpen(false)}>
          <KeyboardAvoidingView
            style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }}
            behavior={Platform.OS === 'ios' ? 'padding' : undefined}
          >
            <View style={styles.header}>
              <Text style={styles.title}>
                {editingCari ? `Cari Düzenle (#${editingCari.cariID})` : 'Yeni Cari Ekle'}
              </Text>
              <Pressable onPress={() => setFormOpen(false)}>
                <Ionicons name="close" size={24} color={COLORS.muted} />
              </Pressable>
            </View>
            <ScrollView contentContainerStyle={{ padding: 16, gap: 10, paddingBottom: 40 }} keyboardShouldPersistTaps="handled">
              <TextInput style={styles.input} value={fAd} onChangeText={setFAd} placeholder="Ad Soyad / Firma Ünvanı *" placeholderTextColor={COLORS.dim} />
              <TextInput style={styles.input} value={fYetkili} onChangeText={setFYetkili} placeholder="Yetkili Ad Soyad" placeholderTextColor={COLORS.dim} />
              <TextInput style={styles.input} value={fBayi} onChangeText={setFBayi} placeholder="Bayi Adı" placeholderTextColor={COLORS.dim} />
              <TextInput style={styles.input} value={fTel} onChangeText={setFTel} placeholder="Telefon *" placeholderTextColor={COLORS.dim} keyboardType="phone-pad" />
              <TextInput style={styles.input} value={fMail} onChangeText={setFMail} placeholder="E-Posta" placeholderTextColor={COLORS.dim} keyboardType="email-address" autoCapitalize="none" />
              <TextInput style={styles.input} value={fIban} onChangeText={setFIban} placeholder="IBAN" placeholderTextColor={COLORS.dim} />
              <View style={{ flexDirection: 'row', gap: 8 }}>
                <TextInput style={[styles.input, { flex: 1 }]} value={fVergiDaire} onChangeText={setFVergiDaire} placeholder="Vergi Dairesi" placeholderTextColor={COLORS.dim} />
                <TextInput style={[styles.input, { flex: 1 }]} value={fVergiNo} onChangeText={setFVergiNo} placeholder="Vergi No" placeholderTextColor={COLORS.dim} />
              </View>
              <TextInput style={styles.input} value={fOdemeTarih} onChangeText={setFOdemeTarih} placeholder="Ödeme Tarihi / Günü" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { height: 64, paddingTop: 10 }]} value={fAdres} onChangeText={setFAdres} placeholder="Açık Adres" placeholderTextColor={COLORS.dim} multiline />
              <Pressable style={styles.saveBtn} onPress={handleSaveCari}>
                <Text style={{ color: COLORS.bg, fontWeight: '900', fontSize: 15 }}>Kaydet</Text>
              </Pressable>
            </ScrollView>
          </KeyboardAvoidingView>
        </Modal>

        {/* Cari Detay Modalı */}
        <Modal visible={detayCari !== null} animationType="slide" onRequestClose={() => setDetayCari(null)}>
          <KeyboardAvoidingView
            style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }}
            behavior={Platform.OS === 'ios' ? 'padding' : undefined}
          >
            {detayCari && (
              <>
                <View style={styles.header}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.title}>{detayCari.adSoyadUnvan}</Text>
                    <Text style={{ color: COLORS.muted, fontSize: 11 }}>
                      #{detayCari.cariID} · {detayCari.telefon}
                      {detayCari.bakiye > 0
                        ? ' · 🔴 Müşteri Borçlu'
                        : detayCari.bakiye < 0
                          ? ' · 🟢 Alacaklı'
                          : ' · ⚪ Sıfırlandı'}
                    </Text>
                  </View>
                  <Pressable onPress={() => setDetayCari(null)}>
                    <Ionicons name="close" size={24} color={COLORS.muted} />
                  </Pressable>
                </View>

                <ScrollView contentContainerStyle={{ padding: 16, gap: 10, paddingBottom: 42 }} keyboardShouldPersistTaps="handled">
                  <View style={styles.kpiRow}>
                    <View style={styles.kpiBox}>
                      <Text style={styles.kpiLbl}>BAKİYE</Text>
                      <Text style={[styles.kpiVal, { color: detayCari.bakiye > 0 ? COLORS.danger : COLORS.success }]}>
                        {detayCari.bakiye.toFixed(2)} ₺
                      </Text>
                    </View>
                    <View style={styles.kpiBox}>
                      <Text style={styles.kpiLbl}>İŞ TUTARI</Text>
                      <Text style={[styles.kpiVal, { color: COLORS.info }]}>
                        {(detayCari.toplamIsTutari ?? 0).toFixed(0)} ₺
                      </Text>
                    </View>
                    <View style={styles.kpiBox}>
                      <Text style={styles.kpiLbl}>TAHSİLAT</Text>
                      <Text style={[styles.kpiVal, { color: COLORS.success }]}>
                        {(detayCari.toplamOdemeTutari ?? 0).toFixed(0)} ₺
                      </Text>
                    </View>
                  </View>

                  <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
                    <Pressable style={styles.actBtn} onPress={() => openForm(detayCari)}>
                      <Text style={[styles.actText, { color: COLORS.info }]}>✏️ Düzenle</Text>
                    </Pressable>
                    <Pressable style={styles.actBtn} onPress={() => shareCariEkstre(detayCari)}>
                      <Text style={[styles.actText, { color: COLORS.accent }]}>👁️ Ekstre Önizle</Text>
                    </Pressable>
                    <Pressable style={styles.actBtn} onPress={() => sendWhatsAppEkstre(detayCari)}>
                      <Text style={[styles.actText, { color: COLORS.success }]}>📄 WhatsApp Ekstre</Text>
                    </Pressable>
                    <Pressable
                      style={styles.actBtn}
                      onPress={() =>
                        Alert.alert('Bakiyeyi Sıfırla', 'Cari bakiye sıfırlansın mı?', [
                          { text: 'İptal', style: 'cancel' },
                          {
                            text: 'Sıfırla',
                            onPress: async () => {
                              await api.resetCariBakiye(detayCari.cariID);
                              await refreshDetayAll(detayCari.cariID);
                            },
                          },
                        ])
                      }
                    >
                      <Text style={[styles.actText, { color: COLORS.warning }]}>🧹 Bakiye Sıfırla</Text>
                    </Pressable>
                    <Pressable
                      style={styles.actBtn}
                      onPress={() =>
                        Alert.alert('Cariyi Sil', 'Bu cari kalıcı olarak silinsin mi?', [
                          { text: 'İptal', style: 'cancel' },
                          {
                            text: 'Sil',
                            style: 'destructive',
                            onPress: async () => {
                              const r = await api.deleteCari(detayCari.cariID);
                              if (r.ok) {
                                setDetayCari(null);
                                await loadCariler();
                              } else Alert.alert('Hata', r.error);
                            },
                          },
                        ])
                      }
                    >
                      <Text style={[styles.actText, { color: COLORS.danger }]}>🗑 Cariyi Sil</Text>
                    </Pressable>
                  </ScrollView>

                  {/* Tahsilat / Borç Formu */}
                  <View style={styles.box}>
                    <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 11.5 }}>
                      HIZLI TAHSİLAT / BORÇLANDIRMA
                    </Text>
                    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
                      {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                        <Pressable
                          key={o}
                          style={[styles.chip, odemeTuru === o && styles.chipActive]}
                          onPress={() => setOdemeTuru(o)}
                        >
                          <Text style={[styles.chipText, odemeTuru === o && { color: COLORS.bg }]}>{o}</Text>
                        </Pressable>
                      ))}
                    </View>
                    <View style={{ flexDirection: 'row', gap: 6 }}>
                      <TextInput
                        style={[styles.input, { flex: 1 }]}
                        value={tutarInput}
                        onChangeText={setTutarInput}
                        placeholder="Tutar (₺)"
                        placeholderTextColor={COLORS.dim}
                        keyboardType="decimal-pad"
                      />
                      <TextInput
                        style={[styles.input, { flex: 1.5 }]}
                        value={aciklamaInput}
                        onChangeText={setAciklamaInput}
                        placeholder="Açıklama"
                        placeholderTextColor={COLORS.dim}
                      />
                    </View>
                    <View style={{ flexDirection: 'row', gap: 8 }}>
                      <Pressable
                        style={[styles.saveBtn, { flex: 1, backgroundColor: COLORS.success }]}
                        onPress={() => handleCariHareket('Tahsilat')}
                      >
                        <Text style={{ color: '#FFF', fontWeight: '900' }}>+ Tahsilat Al</Text>
                      </Pressable>
                      <Pressable
                        style={[styles.saveBtn, { flex: 1, backgroundColor: COLORS.danger }]}
                        onPress={() => handleCariHareket('Borc')}
                      >
                        <Text style={{ color: '#FFF', fontWeight: '900' }}>+ Borç Yaz</Text>
                      </Pressable>
                    </View>
                  </View>

                  {/* Hareketler Filtre & Toplu İşlem */}
                  <View style={{ flexDirection: 'row', gap: 6 }}>
                    <TextInput
                      style={[styles.input, { flex: 1, minHeight: 42 }]}
                      value={harStart}
                      onChangeText={setHarStart}
                      placeholder="Başlangıç (YYYY-AA-GG)"
                      placeholderTextColor={COLORS.dim}
                    />
                    <TextInput
                      style={[styles.input, { flex: 1, minHeight: 42 }]}
                      value={harEnd}
                      onChangeText={setHarEnd}
                      placeholder="Bitiş (YYYY-AA-GG)"
                      placeholderTextColor={COLORS.dim}
                    />
                  </View>

                  {selectedIds.length > 0 && (
                    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
                      <Pressable
                        style={[styles.actBtn, { backgroundColor: COLORS.successSoft }]}
                        onPress={async () => {
                          await api.topluOdendiCari({
                            hareketIds: selectedIds,
                            odendiMi: true,
                            kasayaEkle: true,
                            odemeTuru,
                          });
                          setSelectedIds([]);
                          await refreshDetayAll(detayCari.cariID);
                        }}
                      >
                        <Text style={[styles.actText, { color: COLORS.success }]}>
                          ✓ Ödendi Yap ({selectedIds.length})
                        </Text>
                      </Pressable>
                      <Pressable
                        style={[styles.actBtn, { backgroundColor: COLORS.warningSoft }]}
                        onPress={async () => {
                          await api.topluOdendiCari({
                            hareketIds: selectedIds,
                            odendiMi: false,
                            kasayaEkle: false,
                            odemeTuru,
                          });
                          setSelectedIds([]);
                          await refreshDetayAll(detayCari.cariID);
                        }}
                      >
                        <Text style={[styles.actText, { color: COLORS.warning }]}>↩ Ödendi Geri Al</Text>
                      </Pressable>
                    </ScrollView>
                  )}

                  {filteredHareketler.map((h) => {
                    const checked = selectedIds.includes(h.hareketID);
                    const odemeDt = h.odemeTarihi ? new Date(h.odemeTarihi) : null;
                    const odemeTarihStr =
                      h.odendiMi && odemeDt && !isNaN(odemeDt.getTime()) && odemeDt.getFullYear() > 2000
                        ? odemeDt.toLocaleDateString('tr-TR')
                        : null;
                    return (
                      <View key={h.hareketID} style={styles.harCard}>
                        <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
                          <Pressable
                            onPress={() =>
                              setSelectedIds((prev) =>
                                checked ? prev.filter((x) => x !== h.hareketID) : [...prev, h.hareketID]
                              )
                            }
                          >
                            <Ionicons
                              name={checked ? 'checkbox' : 'square-outline'}
                              size={20}
                              color={checked ? COLORS.accent : COLORS.muted}
                            />
                          </Pressable>
                          <View style={{ flex: 1 }}>
                            <Text style={{ color: COLORS.text, fontWeight: '800', fontSize: 13 }}>
                              {h.islemTipi} · {h.tutar.toFixed(2)} ₺ {h.odendiMi ? '✅' : ''}
                            </Text>
                            <Text style={{ color: COLORS.muted, fontSize: 11 }}>
                              {(h.islemTarihi || '').slice(0, 10)} · {h.odemeTuru} · {h.aciklama}
                            </Text>
                            {odemeTarihStr && (
                              <Text style={{ color: COLORS.success, fontSize: 10.5, fontWeight: '700', marginTop: 2 }}>
                                📅 Ödeme Tarihi: {odemeTarihStr}
                              </Text>
                            )}
                          </View>
                        </View>
                        <View style={{ flexDirection: 'row', gap: 6, marginTop: 6 }}>
                          <Pressable
                            style={styles.miniAct}
                            onPress={() => {
                              setKismiTarget(h);
                              setKismiTutar(String(h.tutar));
                              setKismiOdeme('Nakit');
                              setKismiKasayaEkle(true);
                              setKismiVade('');
                            }}
                          >
                            <Text style={{ color: COLORS.success, fontWeight: '800', fontSize: 11 }}>
                              Kısmi Öde
                            </Text>
                          </Pressable>
                          <Pressable
                            style={styles.miniAct}
                            onPress={async () => {
                              const r = await api.resolveCariServis(h.hareketID, detayCari.cariID);
                              if (r.ok) {
                                const det = await api.getServisDetay(r.kayitId);
                                if (det.ok && det.data) setLinkedServis(det.data);
                              } else {
                                Alert.alert('Bilgi', 'Bağlı servis kaydı bulunamadı.');
                              }
                            }}
                          >
                            <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 11 }}>
                              Servis Aç
                            </Text>
                          </Pressable>
                          <Pressable
                            style={styles.miniAct}
                            onPress={() =>
                              Alert.alert('Hareketi Sil', 'Bu hareket silinsin mi?', [
                                { text: 'İptal', style: 'cancel' },
                                {
                                  text: 'Sil',
                                  style: 'destructive',
                                  onPress: async () => {
                                    await api.deleteCariHareket(h.hareketID);
                                    await refreshDetayAll(detayCari.cariID);
                                  },
                                },
                              ])
                            }
                          >
                            <Text style={{ color: COLORS.danger, fontWeight: '800', fontSize: 11 }}>Sil</Text>
                          </Pressable>
                        </View>
                      </View>
                    );
                  })}
                </ScrollView>
              </>
            )}
          </KeyboardAvoidingView>
        </Modal>

        {/* Kısmi Ödeme Popup */}
        <Modal visible={kismiTarget !== null} transparent animationType="fade" onRequestClose={() => setKismiTarget(null)}>
          <Pressable style={styles.modalBackdrop} onPress={() => setKismiTarget(null)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.title}>Kısmi Ödeme Al</Text>
              <TextInput style={styles.input} value={kismiTutar} onChangeText={setKismiTutar} placeholder="Ödenen Tutar (₺)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
              <TextInput style={styles.input} value={kismiVade} onChangeText={setKismiVade} placeholder="Kalan Vade (YYYY-AA-GG)" placeholderTextColor={COLORS.dim} />
              <View style={{ flexDirection: 'row', gap: 6 }}>
                {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                  <Pressable key={o} style={[styles.chip, kismiOdeme === o && styles.chipActive]} onPress={() => setKismiOdeme(o)}>
                    <Text style={[styles.chipText, kismiOdeme === o && { color: COLORS.bg }]}>{o}</Text>
                  </Pressable>
                ))}
              </View>
              <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                <Text style={{ color: COLORS.text, fontSize: 12.5, fontWeight: '700' }}>Kasaya Ekle</Text>
                <Switch value={kismiKasayaEkle} onValueChange={setKismiKasayaEkle} trackColor={{ true: COLORS.accent }} />
              </View>
              <Pressable
                style={styles.saveBtn}
                onPress={async () => {
                  if (!detayCari || !kismiTarget) return;
                  const t = parseFloat((kismiTutar || '0').replace(',', '.'));
                  if (!t || t <= 0) {
                    Alert.alert('Uyarı', 'Geçerli tutar girin.');
                    return;
                  }
                  const r = await api.kismiOdemeCari({
                    cariId: detayCari.cariID,
                    hareketIds: [kismiTarget.hareketID],
                    odenenTutar: t,
                    odemeTuru: kismiOdeme,
                    kasayaEkle: kismiKasayaEkle,
                    kalanVadeTarihi: kismiVade ? `${kismiVade}T00:00:00` : null,
                  });
                  if (r.ok) {
                    setKismiTarget(null);
                    await refreshDetayAll(detayCari.cariID);
                  } else Alert.alert('Hata', r.error);
                }}
              >
                <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Kaydet</Text>
              </Pressable>
            </Pressable>
          </Pressable>
        </Modal>

        <ServisDetayModal
          servis={linkedServis}
          onClose={() => setLinkedServis(null)}
          onEdit={() => setLinkedServis(null)}
          onUpdated={() => detayCari && refreshDetayAll(detayCari.cariID)}
        />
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
  newBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.pill, paddingHorizontal: 14, paddingVertical: 8 },
  newBtnText: { color: COLORS.bg, fontWeight: '900', fontSize: 12 },
  body: { flex: 1, padding: 16, gap: 8 },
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
  clearBtn: { backgroundColor: COLORS.dangerSoft, borderRadius: RADIUS.md, paddingHorizontal: 10, justifyContent: 'center' },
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
  saveBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 46,
    alignItems: 'center',
    justifyContent: 'center',
  },
  actBtn: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.sm, paddingHorizontal: 10, paddingVertical: 7 },
  actText: { fontWeight: '800', fontSize: 11.5 },
  box: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.lg, padding: 12, gap: 8 },
  harCard: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 10 },
  miniAct: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.sm, paddingHorizontal: 12, paddingVertical: 7 },
  modalBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.75)', justifyContent: 'center', padding: 20 },
  modalCard: { backgroundColor: COLORS.surface, borderRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 16, gap: 10 },
});

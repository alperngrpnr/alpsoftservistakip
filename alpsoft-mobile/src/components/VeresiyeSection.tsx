import React, { useMemo, useState } from 'react';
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
import { KayitliCihazDto, VeresiyeDebtDto, VeresiyeOzetDto } from '../types/api';
import { ServisDetayModal } from './ServisDetayModal';
import { escapeHtml, openWhatsApp, sharePdfFromHtml } from '../utils/deviceUtils';

interface VeresiyeSectionProps {
  mode: 'veresiye' | 'kismiOdemeler';
  ozet: VeresiyeOzetDto;
  debts: VeresiyeDebtDto[];
  kismiList: VeresiyeDebtDto[];
  onRefresh: () => Promise<void>;
}

export function VeresiyeSection({
  mode,
  ozet,
  debts,
  kismiList,
  onRefresh,
}: VeresiyeSectionProps) {
  const { session } = useAuth();
  const [search, setSearch] = useState('');
  const [sadeceBorclular, setSadeceBorclular] = useState(true);
  const [kismiFilter, setKismiFilter] = useState<'tumu' | 'gecen' | 'yaklasan'>('tumu');

  // Tahsilat modal
  const [tahsilatTarget, setTahsilatTarget] = useState<VeresiyeDebtDto | null>(null);
  const [tahsilatMod, setTahsilatMod] = useState<'tam' | 'kismi'>('tam');
  const [tahsilatTutar, setTahsilatTutar] = useState('');
  const [tahsilatOdeme, setTahsilatOdeme] = useState('Nakit');
  const [kalanVadeStr, setKalanVadeStr] = useState('');
  const [saving, setSaving] = useState(false);

  // Yeni Borç modal
  const [borcOpen, setBorcOpen] = useState(false);
  const [borcAd, setBorcAd] = useState('');
  const [borcTel, setBorcTel] = useState('');
  const [borcTutar, setBorcTutar] = useState('');
  const [borcAciklama, setBorcAciklama] = useState('');
  const [custPickerOpen, setCustPickerOpen] = useState(false);

  const [linkedServis, setLinkedServis] = useState<KayitliCihazDto | null>(null);

  const uniqueCustomers = useMemo(() => {
    const map = new Map<string, { name: string; phone: string }>();
    debts.forEach((d) => {
      const k = `${d.customerName}|${d.phone}`;
      if (!map.has(k) && d.customerName) map.set(k, { name: d.customerName, phone: d.phone });
    });
    return Array.from(map.values());
  }, [debts]);

  const isOverdue = (due?: string) => {
    if (!due) return false;
    const d = new Date(due);
    if (isNaN(d.getTime()) || d.getFullYear() <= 2000) return false;
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return d < today;
  };

  const isApproaching = (due?: string) => {
    if (!due) return false;
    const d = new Date(due);
    if (isNaN(d.getTime()) || d.getFullYear() <= 2000) return false;
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const diff = (d.getTime() - today.getTime()) / (1000 * 60 * 60 * 24);
    return diff >= 0 && diff <= 3;
  };

  const kismiKpis = useMemo(() => {
    const toplamKalan = kismiList.reduce((s, x) => s + x.remainingBalance, 0);
    const gecen = kismiList
      .filter((x) => isOverdue(x.dueDate))
      .reduce((s, x) => s + x.remainingBalance, 0);
    const yaklasan = kismiList
      .filter((x) => isApproaching(x.dueDate))
      .reduce((s, x) => s + x.remainingBalance, 0);
    const tahsil = kismiList.reduce((s, x) => s + x.paidAmount, 0);
    return { toplamKalan, gecen, yaklasan, tahsil };
  }, [kismiList]);

  const filteredData = useMemo(() => {
    const q = search.trim().toLowerCase();
    const base = mode === 'veresiye' ? debts : kismiList;
    return base.filter((x) => {
      if (mode === 'veresiye' && sadeceBorclular && x.remainingBalance <= 0) return false;
      if (mode === 'kismiOdemeler') {
        if (kismiFilter === 'gecen' && !isOverdue(x.dueDate)) return false;
        if (kismiFilter === 'yaklasan' && !isApproaching(x.dueDate)) return false;
      }
      if (!q) return true;
      return `${x.customerName} ${x.phone} ${x.description} ${x.refTag}`.toLowerCase().includes(q);
    });
  }, [mode, debts, kismiList, search, sadeceBorclular, kismiFilter]);

  const borcluMusteriSayisi = useMemo(() => {
    const set = new Set<string>();
    debts.filter((d) => d.remainingBalance > 0).forEach((d) => set.add(d.customerName));
    return set.size;
  }, [debts]);

  const openTahsilat = (item: VeresiyeDebtDto) => {
    setTahsilatTarget(item);
    setTahsilatMod('tam');
    setTahsilatTutar(item.remainingBalance.toFixed(2));
    setTahsilatOdeme('Nakit');
    const d = new Date();
    d.setDate(d.getDate() + 15);
    setKalanVadeStr(d.toISOString().slice(0, 10));
  };

  const confirmTahsilat = async () => {
    if (!tahsilatTarget || saving) return;
    const tutar =
      tahsilatMod === 'tam'
        ? tahsilatTarget.remainingBalance
        : parseFloat((tahsilatTutar || '0').replace(',', '.'));
    if (!tutar || tutar <= 0) {
      Alert.alert('Uyarı', 'Geçerli bir tahsilat tutarı girin.');
      return;
    }
    setSaving(true);
    const res = await api.postVeresiyeTahsilat({
      debtId: tahsilatTarget.debtID,
      customerId: tahsilatTarget.customerID,
      tutar,
      odemeTuru: tahsilatOdeme,
      dueDate: tahsilatMod === 'kismi' && kalanVadeStr ? `${kalanVadeStr}T00:00:00` : null,
    });
    setSaving(false);
    if (res.ok) {
      setTahsilatTarget(null);
      await onRefresh();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const sendWhatsAppHatirlat = (item: VeresiyeDebtDto) => {
    const vadeTxt = item.dueDate ? ` (Vade: ${new Date(item.dueDate).toLocaleDateString('tr-TR')})` : '';
    const msg = `Sayın ${item.customerName}, ${session?.companyName || 'Alpsoft'} nezdindeki ${item.description || 'servis/ürün'} hesabınızdan kalan ${item.remainingBalance.toFixed(2)} ₺ bakiyenizi${vadeTxt} hatırlatmak isteriz. İyi günler dileriz.`;
    openWhatsApp(item.phone, msg);
  };

  const shareEkstre = async (item: VeresiyeDebtDto) => {
    const vade = item.dueDate ? new Date(item.dueDate).toLocaleDateString('tr-TR') : '-';
    const text = [
      `${(session?.companyName || 'ALPSOFT').toUpperCase()} — VERESİYE EKSTRESİ`,
      `Müşteri    : ${item.customerName} (${item.phone})`,
      `Açıklama   : ${item.description} ${item.refTag ? `(${item.refTag})` : ''}`,
      `Toplam Borç: ${item.totalAmount.toFixed(2)} ₺`,
      `Ödenen     : ${item.paidAmount.toFixed(2)} ₺`,
      `Kalan Borç : ${item.remainingBalance.toFixed(2)} ₺`,
      `Vade Tarihi: ${vade}`,
    ].join('\n');
    const html = `<html><body style="font-family:sans-serif;padding:24px;color:#0f172a">
      <h2>${escapeHtml(session?.companyName || 'ALPSOFT')} — VERESİYE EKSTRESİ</h2>
      <p><b>Müşteri:</b> ${escapeHtml(item.customerName)} (${escapeHtml(item.phone)})</p>
      <p><b>Açıklama:</b> ${escapeHtml(item.description)}</p>
      <p><b>Toplam:</b> ${item.totalAmount.toFixed(2)} ₺ · <b>Ödenen:</b> ${item.paidAmount.toFixed(2)} ₺ · <b>Kalan:</b> ${item.remainingBalance.toFixed(2)} ₺</p>
      <p><b>Vade Tarihi:</b> ${escapeHtml(vade)}</p>
    </body></html>`;
    await sharePdfFromHtml(html, text);
  };

  const openLinkedService = async (item: VeresiyeDebtDto) => {
    let targetId = 0;
    const m = (item.refTag || item.description || '').match(/SRV-0*(\d+)/i);
    if (m) targetId = parseInt(m[1], 10);
    if (!targetId) {
      const res = await api.resolveVeresiyeServis(item.phone, item.customerName);
      if (res.ok) targetId = res.kayitId;
    }
    if (!targetId) {
      Alert.alert('Bilgi', 'Bu borç kaydına bağlı servis kaydı bulunamadı.');
      return;
    }
    const det = await api.getServisDetay(targetId);
    if (det.ok && det.data) setLinkedServis(det.data);
    else Alert.alert('Hata', 'Servis kaydı yüklenemedi.');
  };

  return (
    <View style={{ flex: 1, gap: 8 }}>
      {mode === 'veresiye' ? (
        <>
          <View style={styles.kpiRow}>
            <KpiBox label="AÇIK BORÇ" value={`${ozet.toplamAcikBorc.toFixed(2)} ₺`} color={COLORS.danger} />
            <KpiBox label="BORÇLU" value={`${borcluMusteriSayisi} Kişi`} color={COLORS.accent} />
            <KpiBox label="BU AY TAHSİLAT" value={`${ozet.buAyTahsilat.toFixed(2)} ₺`} color={COLORS.success} />
          </View>
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
              <Switch value={sadeceBorclular} onValueChange={setSadeceBorclular} trackColor={{ true: COLORS.accent }} />
              <Text style={{ color: COLORS.muted, fontSize: 11.5, fontWeight: '700' }}>
                Sadece Açık Borçlular ({filteredData.length})
              </Text>
            </View>
            <View style={{ flexDirection: 'row', gap: 6 }}>
              <Pressable style={styles.hdrBtn} onPress={() => setBorcOpen(true)}>
                <Text style={styles.hdrBtnText}>+ Borç Ekle</Text>
              </Pressable>
              <Pressable style={styles.iconBtn} onPress={onRefresh}>
                <Ionicons name="refresh" size={16} color={COLORS.text} />
              </Pressable>
            </View>
          </View>
        </>
      ) : (
        <>
          <View style={styles.kpiRow}>
            <KpiBox label="KALAN ALACAK" value={`${kismiKpis.toplamKalan.toFixed(0)} ₺`} color={COLORS.accent} />
            <KpiBox label="VADESİ GEÇEN" value={`${kismiKpis.gecen.toFixed(0)} ₺`} color={COLORS.danger} />
            <KpiBox label="YAKLAŞAN (3G)" value={`${kismiKpis.yaklasan.toFixed(0)} ₺`} color={COLORS.warning} />
            <KpiBox label="TAHSİL EDİLEN" value={`${kismiKpis.tahsil.toFixed(0)} ₺`} color={COLORS.success} />
          </View>
          <View style={{ flexDirection: 'row', gap: 6 }}>
            {(
              [
                ['tumu', 'Tümü'],
                ['gecen', '🚨 Vadesi Geçen'],
                ['yaklasan', '⏰ Yaklaşan (3G)'],
              ] as const
            ).map(([k, lbl]) => (
              <Pressable
                key={k}
                style={[styles.chip, kismiFilter === k && styles.chipActive]}
                onPress={() => setKismiFilter(k)}
              >
                <Text style={[styles.chipText, kismiFilter === k && { color: COLORS.bg }]}>
                  {lbl}
                </Text>
              </Pressable>
            ))}
          </View>
        </>
      )}

      <TextInput
        style={styles.input}
        value={search}
        onChangeText={setSearch}
        placeholder="Müşteri, telefon, açıklama veya SRV no ara..."
        placeholderTextColor={COLORS.dim}
      />

      <FlatList
        data={filteredData}
        keyExtractor={(x) => String(x.debtID)}
        initialNumToRender={15}
        maxToRenderPerBatch={15}
        windowSize={7}
        removeClippedSubviews={Platform.OS === 'android'}
        contentContainerStyle={{ gap: 8, paddingBottom: 24 }}
        ListEmptyComponent={<Text style={styles.empty}>Kayıt bulunamadı.</Text>}
        renderItem={({ item }) => {
          const overdue = isOverdue(item.dueDate) && item.remainingBalance > 0;
          const vadeStr =
            item.dueDate && new Date(item.dueDate).getFullYear() > 2000
              ? new Date(item.dueDate).toLocaleDateString('tr-TR')
              : '-';
          const status = item.remainingBalance <= 0 ? 'Ödendi' : overdue ? 'Gecikmiş' : 'Açık Borç';
          return (
            <View style={[styles.card, overdue && { borderColor: COLORS.danger }]}>
              <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                <Text style={styles.cTitle}>{item.customerName}</Text>
                <View
                  style={[
                    styles.statusBadge,
                    {
                      backgroundColor:
                        status === 'Ödendi'
                          ? COLORS.successSoft
                          : overdue
                            ? COLORS.dangerSoft
                            : COLORS.infoSoft,
                    },
                  ]}
                >
                  <Text
                    style={{
                      color:
                        status === 'Ödendi'
                          ? COLORS.success
                          : overdue
                            ? COLORS.danger
                            : COLORS.info,
                      fontSize: 10,
                      fontWeight: '800',
                    }}
                  >
                    {status}
                  </Text>
                </View>
              </View>
              <Text style={styles.cSub}>
                📞 {item.phone} · Vade: {vadeStr}
              </Text>
              <Text style={styles.cSub}>
                Toplam: {item.totalAmount.toFixed(2)} ₺ · Ödenen: {item.paidAmount.toFixed(2)} ₺ ·{' '}
                <Text style={{ color: COLORS.danger, fontWeight: '800' }}>
                  Kalan: {item.remainingBalance.toFixed(2)} ₺
                </Text>
              </Text>
              {!!item.description && (
                <Text numberOfLines={2} style={{ color: COLORS.textSecondary, fontSize: 11.5 }}>
                  {item.description}
                </Text>
              )}
              <ScrollView
                horizontal
                showsHorizontalScrollIndicator={false}
                contentContainerStyle={{ gap: 6, marginTop: 6 }}
              >
                <Pressable style={styles.actBtn} onPress={() => openTahsilat(item)}>
                  <Text style={[styles.actText, { color: COLORS.success }]}>💳 Öde / Tahsilat</Text>
                </Pressable>
                <Pressable style={styles.actBtn} onPress={() => sendWhatsAppHatirlat(item)}>
                  <Text style={[styles.actText, { color: COLORS.accent }]}>💬 Hatırlat</Text>
                </Pressable>
                <Pressable style={styles.actBtn} onPress={() => openLinkedService(item)}>
                  <Text style={[styles.actText, { color: COLORS.info }]}>🔧 Servis</Text>
                </Pressable>
                <Pressable style={styles.actBtn} onPress={() => shareEkstre(item)}>
                  <Text style={[styles.actText, { color: COLORS.text }]}>📄 Ekstre</Text>
                </Pressable>
              </ScrollView>
            </View>
          );
        }}
      />

      {/* Tahsilat Modalı (Tam / Kısmi + Vade + Ödeme Türü) */}
      <Modal
        visible={tahsilatTarget !== null}
        transparent
        animationType="fade"
        onRequestClose={() => setTahsilatTarget(null)}
      >
        <KeyboardAvoidingView
          style={styles.modalBackdrop}
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        >
          <Pressable style={styles.modalBackdropInner} onPress={() => setTahsilatTarget(null)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              {tahsilatTarget && (
                <ScrollView contentContainerStyle={{ gap: 10 }} keyboardShouldPersistTaps="handled">
                  <Text style={styles.modalTitle}>
                    Tahsilat: {tahsilatTarget.customerName}
                  </Text>
                  <Text style={{ color: COLORS.muted, fontSize: 12 }}>
                    Kalan Borç: {tahsilatTarget.remainingBalance.toFixed(2)} ₺
                  </Text>

                  <View style={{ flexDirection: 'row', gap: 6 }}>
                    <Pressable
                      style={[styles.chip, tahsilatMod === 'tam' && styles.chipActive]}
                      onPress={() => {
                        setTahsilatMod('tam');
                        setTahsilatTutar(tahsilatTarget.remainingBalance.toFixed(2));
                      }}
                    >
                      <Text style={[styles.chipText, tahsilatMod === 'tam' && { color: COLORS.bg }]}>
                        ✓ Tamamını Öde
                      </Text>
                    </Pressable>
                    <Pressable
                      style={[styles.chip, tahsilatMod === 'kismi' && styles.chipActive]}
                      onPress={() => setTahsilatMod('kismi')}
                    >
                      <Text style={[styles.chipText, tahsilatMod === 'kismi' && { color: COLORS.bg }]}>
                        ⏳ Kısmi Ödeme
                      </Text>
                    </Pressable>
                  </View>

                  {tahsilatMod === 'kismi' && (
                    <>
                      <TextInput
                        style={styles.input}
                        value={tahsilatTutar}
                        onChangeText={setTahsilatTutar}
                        placeholder="Tahsil Edilen Tutar (₺)"
                        placeholderTextColor={COLORS.dim}
                        keyboardType="decimal-pad"
                      />
                      <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
                        İşlem Sonrası Kalan:{' '}
                        {Math.max(
                          0,
                          tahsilatTarget.remainingBalance -
                            (parseFloat((tahsilatTutar || '0').replace(',', '.')) || 0)
                        ).toFixed(2)}{' '}
                        ₺
                      </Text>
                      <TextInput
                        style={styles.input}
                        value={kalanVadeStr}
                        onChangeText={setKalanVadeStr}
                        placeholder="Kalan Vade (YYYY-AA-GG)"
                        placeholderTextColor={COLORS.dim}
                      />
                      <View style={{ flexDirection: 'row', gap: 6 }}>
                        {[7, 15, 30].map((g) => (
                          <Pressable
                            key={g}
                            style={styles.vadeBtn}
                            onPress={() => {
                              const d = new Date();
                              d.setDate(d.getDate() + g);
                              setKalanVadeStr(d.toISOString().slice(0, 10));
                            }}
                          >
                            <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 11.5 }}>
                              +{g} Gün
                            </Text>
                          </Pressable>
                        ))}
                      </View>
                    </>
                  )}

                  <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
                    {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                      <Pressable
                        key={o}
                        style={[styles.chip, tahsilatOdeme === o && styles.chipActive]}
                        onPress={() => setTahsilatOdeme(o)}
                      >
                        <Text style={[styles.chipText, tahsilatOdeme === o && { color: COLORS.bg }]}>
                          {o}
                        </Text>
                      </Pressable>
                    ))}
                  </View>

                  <View style={{ flexDirection: 'row', gap: 8 }}>
                    <Pressable style={styles.cancelBtn} onPress={() => setTahsilatTarget(null)}>
                      <Text style={{ color: COLORS.text, fontWeight: '700' }}>İptal</Text>
                    </Pressable>
                    <Pressable style={styles.saveBtn} onPress={confirmTahsilat}>
                      <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Tahsilatı Kaydet</Text>
                    </Pressable>
                  </View>
                </ScrollView>
              )}
            </Pressable>
          </Pressable>
        </KeyboardAvoidingView>
      </Modal>

      {/* Yeni Borç Ekle Modalı + Kayıtlı Müşteri Seçici */}
      <Modal
        visible={borcOpen}
        transparent
        animationType="fade"
        onRequestClose={() => setBorcOpen(false)}
      >
        <KeyboardAvoidingView
          style={styles.modalBackdrop}
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        >
          <Pressable style={styles.modalBackdropInner} onPress={() => setBorcOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <ScrollView contentContainerStyle={{ gap: 8 }} keyboardShouldPersistTaps="handled">
                <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                  <Text style={styles.modalTitle}>Yeni Veresiye Borç</Text>
                  <Pressable onPress={() => setCustPickerOpen(true)}>
                    <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 12 }}>
                      Müşterilerden Seç
                    </Text>
                  </Pressable>
                </View>
                <TextInput style={styles.input} value={borcAd} onChangeText={setBorcAd} placeholder="Müşteri Adı Soyadı *" placeholderTextColor={COLORS.dim} />
                <TextInput style={styles.input} value={borcTel} onChangeText={setBorcTel} placeholder="Telefon" placeholderTextColor={COLORS.dim} keyboardType="phone-pad" />
                <TextInput style={styles.input} value={borcTutar} onChangeText={setBorcTutar} placeholder="Borç Tutarı (₺) *" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
                <TextInput style={styles.input} value={borcAciklama} onChangeText={setBorcAciklama} placeholder="Açıklama" placeholderTextColor={COLORS.dim} />
                <View style={{ flexDirection: 'row', gap: 8, marginTop: 4 }}>
                  <Pressable style={styles.cancelBtn} onPress={() => setBorcOpen(false)}>
                    <Text style={{ color: COLORS.text, fontWeight: '700' }}>İptal</Text>
                  </Pressable>
                  <Pressable
                    style={styles.saveBtn}
                    onPress={async () => {
                      const t = parseFloat((borcTutar || '0').replace(',', '.'));
                      if (!borcAd.trim() || !t || t <= 0) {
                        Alert.alert('Uyarı', 'Müşteri adı ve geçerli tutar zorunludur.');
                        return;
                      }
                      const res = await api.createVeresiyeBorc({
                        fullName: borcAd,
                        phone: borcTel,
                        tutar: t,
                        aciklama: borcAciklama,
                      });
                      if (res.ok) {
                        setBorcOpen(false);
                        setBorcAd('');
                        setBorcTel('');
                        setBorcTutar('');
                        setBorcAciklama('');
                        await onRefresh();
                      } else {
                        Alert.alert('Hata', res.error);
                      }
                    }}
                  >
                    <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Kaydet</Text>
                  </Pressable>
                </View>
              </ScrollView>
            </Pressable>
          </Pressable>
        </KeyboardAvoidingView>
      </Modal>

      <Modal visible={custPickerOpen} transparent animationType="fade" onRequestClose={() => setCustPickerOpen(false)}>
        <Pressable style={styles.modalBackdropInner} onPress={() => setCustPickerOpen(false)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <Text style={styles.modalTitle}>Kayıtlı Veresiye Müşterileri</Text>
            <ScrollView style={{ maxHeight: 280 }}>
              {uniqueCustomers.map((c, idx) => (
                <Pressable
                  key={idx}
                  style={styles.pickRow}
                  onPress={() => {
                    setBorcAd(c.name);
                    setBorcTel(c.phone);
                    setCustPickerOpen(false);
                  }}
                >
                  <Text style={{ color: COLORS.text, fontWeight: '700' }}>
                    {c.name} · {c.phone}
                  </Text>
                </Pressable>
              ))}
            </ScrollView>
          </Pressable>
        </Pressable>
      </Modal>

      <ServisDetayModal
        servis={linkedServis}
        onClose={() => setLinkedServis(null)}
        onEdit={() => setLinkedServis(null)}
        onUpdated={onRefresh}
      />
    </View>
  );
}

function KpiBox({ label, value, color }: { label: string; value: string; color: string }) {
  return (
    <View style={styles.kpiBox}>
      <Text style={styles.kpiLbl}>{label}</Text>
      <Text style={[styles.kpiVal, { color }]} numberOfLines={1}>
        {value}
      </Text>
    </View>
  );
}

const styles = StyleSheet.create({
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
  kpiVal: { fontSize: 13, fontWeight: '900', marginTop: 2 },
  hdrBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    height: 32,
    justifyContent: 'center',
  },
  hdrBtnText: { color: COLORS.bg, fontWeight: '900', fontSize: 11.5 },
  iconBtn: {
    width: 32,
    height: 32,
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
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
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
  card: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 12,
    gap: 3,
  },
  cTitle: { color: COLORS.text, fontWeight: '800', fontSize: 14 },
  statusBadge: { borderRadius: RADIUS.pill, paddingHorizontal: 8, paddingVertical: 2 },
  cSub: { color: COLORS.muted, fontSize: 11.5 },
  actBtn: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.sm,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  actText: { fontWeight: '800', fontSize: 11.5 },
  empty: { color: COLORS.muted, textAlign: 'center', marginTop: 32 },
  modalBackdrop: { flex: 1 },
  modalBackdropInner: {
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
  modalTitle: { color: COLORS.accent, fontSize: 16, fontWeight: '900' },
  vadeBtn: {
    flex: 1,
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.sm,
    paddingVertical: 7,
    alignItems: 'center',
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
    flex: 1.5,
    height: 44,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    alignItems: 'center',
    justifyContent: 'center',
  },
  pickRow: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 10,
    marginTop: 6,
  },
});

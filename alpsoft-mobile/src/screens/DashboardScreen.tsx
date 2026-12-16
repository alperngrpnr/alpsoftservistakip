import React, { useCallback, useEffect, useState } from 'react';
import {
  Alert,
  Modal,
  Pressable,
  RefreshControl,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import AsyncStorage from '@react-native-async-storage/async-storage';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { LANG_LABELS, useI18n } from '../services/i18n';
import { COLORS, RADIUS } from '../theme/obsidian';
import { BranchDto, DashboardOzet } from '../types/api';
import { TabKey } from '../components/FloatingTabBar';
import { ModuleKind, ModulesModal } from '../components/ModulesModal';
import { YeniServisModal } from '../components/YeniServisModal';
import { openWhatsApp } from '../utils/deviceUtils';
import { useLayoutMetrics } from '../utils/responsive';
import { CURRENT_VERSION_NAME } from '../utils/updateCheck';

export interface NavOptions {
  servisFilter?: string;
  stokTab?: 'stok' | 'alim' | 'satis';
  yonetimSection?: 'none' | 'toptanci' | 'personel' | 'ayarlar';
}

interface DashboardScreenProps {
  onNavigateTab: (tab: TabKey, opts?: NavOptions) => void;
  onPendingCountChange: (count: number) => void;
}

export function DashboardScreen({
  onNavigateTab,
  onPendingCountChange,
}: DashboardScreenProps) {
  const {
    session,
    branchVersion,
    hasPermission,
    switchBranch,
    signOut,
    unlockStockLicense,
  } = useAuth();
  const { lang, setLang, t } = useI18n();
  const { col2Width, col3Width, contentPad, gap } = useLayoutMetrics();

  const [ozet, setOzet] = useState<DashboardOzet>({
    bekleyenServisler: 0,
    islemdekiServisler: 0,
    bugunTamamlanan: 0,
    toplamKayit: 0,
  });
  const [usdKur, setUsdKur] = useState<number | null>(null);
  const [refreshing, setRefreshing] = useState(false);
  const [branchModal, setBranchModal] = useState(false);
  const [langModal, setLangModal] = useState(false);
  const [branches, setBranches] = useState<BranchDto[]>([]);
  const [yeniServisOpen, setYeniServisOpen] = useState(false);
  const [activeModule, setActiveModule] = useState<ModuleKind | null>(null);
  const [allModulesOpen, setAllModulesOpen] = useState(false);

  // Üst bildirim sayaçları
  const [transferAlertCount, setTransferAlertCount] = useState(0);
  const [overdueCount, setOverdueCount] = useState(0);

  // Stok lisans kilidi
  const [licenseModalOpen, setLicenseModalOpen] = useState(false);
  const [licenseKey, setLicenseKey] = useState('');

  const loadData = useCallback(async () => {
    setRefreshing(true);
    const [servisRes, kur, transfers, veresiyeRes] = await Promise.all([
      api.getServisler(),
      api.getUsdKur(),
      api.getBranchTransfers(),
      api.getVeresiyeData(),
    ]);
    if (servisRes.ok) {
      const calc = api.computeDashboardOzet(servisRes.data);
      setOzet(calc);
      onPendingCountChange(calc.bekleyenServisler);
    }
    if (kur) setUsdKur(kur);

    const pendingTransfers = transfers.filter((tr) => {
      const st = String(tr.durum ?? tr.Durum ?? tr.status ?? tr.Status ?? '').toLowerCase();
      return st.includes('yol') || st.includes('bekli') || st === '0' || st === '';
    }).length;
    setTransferAlertCount(pendingTransfers);

    if (veresiyeRes.ok) {
      const todayIso = new Date().toISOString().slice(0, 10);
      const due = veresiyeRes.debts.filter(
        (d) => d.dueDate && d.dueDate.slice(0, 10) <= todayIso
      ).length;
      setOverdueCount(due);
    }
    setRefreshing(false);
  }, [onPendingCountChange]);

  useEffect(() => {
    loadData();
  }, [loadData, session?.activeBranchId, branchVersion]);

  // Gerçek zamanlı Müşteri Fiyat Onayı dinleyicisi (10 sn)
  useEffect(() => {
    if (!session) return;
    const seenIds = new Set<string>();
    const timer = setInterval(async () => {
      const list = await api.getMusteriOnayBildirimleri(session.companyId);
      for (const item of list) {
        const key = String(item.servisNo ?? item.ServisNo ?? item.id ?? '');
        if (!key || seenIds.has(key)) continue;
        seenIds.add(key);
        const musteri = String(item.musteriAdi ?? item.MusteriAdi ?? '');
        const cihaz = String(item.cihaz ?? item.Cihaz ?? '');
        const fiyat = String(item.fiyatBilgisi ?? item.FiyatBilgisi ?? '');
        const onay = Boolean(item.onaylandi ?? item.Onaylandi ?? true);
        Alert.alert(
          onay ? 'Müşteri Fiyatı Onayladı' : 'Müşteri Fiyatı Reddetti',
          `${key} · ${musteri}\n${cihaz} (${fiyat} ₺)`
        );
      }
    }, 10000);
    return () => clearInterval(timer);
  }, [session?.companyId, session?.token]);

  // Otomatik Gün Sonu Patron Raporu kontrolü
  useEffect(() => {
    if (!session) return;
    (async () => {
      try {
        const todayKey = `gun_sonu_gosterildi_${new Date().toISOString().slice(0, 10)}`;
        const shown = await AsyncStorage.getItem(todayKey);
        if (shown === '1') return;

        const cRes = await api.getCompanySettings();
        if (!cRes.ok || !cRes.data) return;
        const aktif = Boolean(cRes.data.gunSonuRaporAktif ?? cRes.data.GunSonuRaporAktif ?? true);
        if (!aktif) return;

        const saatStr = String(cRes.data.gunSonuRaporSaati ?? cRes.data.GunSonuRaporSaati ?? '20:00');
        const [hh, mm] = saatStr.split(':').map((n) => parseInt(n, 10) || 0);
        const now = new Date();
        if (now.getHours() < hh || (now.getHours() === hh && now.getMinutes() < mm)) return;

        const ozetRes = await api.getGunSonuOzet();
        if (!ozetRes.ok || !ozetRes.mesaj) return;
        await AsyncStorage.setItem(todayKey, '1');

        const patronTel = String(cRes.data.patronTelefon ?? cRes.data.PatronTelefon ?? '').trim();
        Alert.alert('Gün Sonu Patron Raporu', ozetRes.mesaj, [
          { text: 'Kapat', style: 'cancel' },
          {
            text: 'WhatsApp ile Gönder',
            onPress: () => {
              openWhatsApp(patronTel, ozetRes.mesaj);
            },
          },
        ]);
      } catch {
        // ignore
      }
    })();
  }, [session]);

  const openBranchPicker = async () => {
    const res = await api.getBranches();
    if (res.ok) setBranches(res.data);
    setBranchModal(true);
  };

  const handleOpenStok = (tab: 'stok' | 'alim' | 'satis' = 'stok') => {
    if (!session?.hasStokTakibi) {
      setLicenseModalOpen(true);
      return;
    }
    onNavigateTab('stok', { stokTab: tab });
  };

  return (
    <ScrollView
      style={styles.scroll}
      contentContainerStyle={styles.content}
      refreshControl={
        <RefreshControl
          refreshing={refreshing}
          onRefresh={loadData}
          tintColor={COLORS.accent}
        />
      }
    >
      {/* Üst Başlık: Firma, Bildirim Rozetleri, Kur, Dil & Hızlı Çıkış */}
      <View style={styles.header}>
        <View style={{ flex: 1 }}>
          <Text style={styles.company}>{session?.companyName || 'AlpSoft ERP'}</Text>
          <Text style={styles.user} numberOfLines={1}>{session?.fullName}</Text>
        </View>

        <View style={styles.headerActions}>
          {transferAlertCount > 0 && (
            <Pressable
              style={[styles.iconBadge, { borderColor: COLORS.info }]}
              onPress={() => setActiveModule('subeler')}
            >
              <Ionicons name="cube-outline" size={16} color={COLORS.info} />
              <Text style={[styles.iconBadgeTxt, { color: COLORS.info }]}>{transferAlertCount}</Text>
            </Pressable>
          )}
          {overdueCount > 0 && (
            <Pressable
              style={[styles.iconBadge, { borderColor: COLORS.danger }]}
              onPress={() => setActiveModule('veresiye')}
            >
              <Ionicons name="alert-circle-outline" size={16} color={COLORS.danger} />
              <Text style={[styles.iconBadgeTxt, { color: COLORS.danger }]}>{overdueCount}</Text>
            </Pressable>
          )}
          <Pressable style={styles.langPill} onPress={() => setLangModal(true)}>
            <Text style={styles.langPillTxt}>{lang.toUpperCase()}</Text>
          </Pressable>
          <Pressable
            style={styles.exitBtn}
            onPress={() =>
              Alert.alert(t('cikisYap'), 'Oturum kapatılsın mı?', [
                { text: 'İptal', style: 'cancel' },
                { text: t('cikisYap'), style: 'destructive', onPress: signOut },
              ])
            }
          >
            <Ionicons name="log-out-outline" size={18} color={COLORS.danger} />
          </Pressable>
        </View>
      </View>

      {/* Şube Seçici & Tıklanabilir Döviz Rozeti */}
      <View style={{ flexDirection: 'row', gap: 8 }}>
        <Pressable style={[styles.branchBar, { flex: 1 }]} onPress={openBranchPicker}>
          <Ionicons name="business-outline" size={16} color={COLORS.accent} />
          <Text style={styles.branchText} numberOfLines={1}>
            {session?.activeBranchName || t('tumSubeler')}
          </Text>
          <Ionicons name="chevron-down" size={16} color={COLORS.accent} />
        </Pressable>

        <Pressable style={styles.kurBadge} onPress={() => setActiveModule('doviz')}>
          <Text style={styles.kurText}>
            {usdKur ? `$ ${usdKur.toFixed(2)} ₺` : 'Döviz'}
          </Text>
        </Pressable>
      </View>

      {/* Filtreli KPI Kartları */}
      <View style={[styles.kpiGrid, { gap }]}>
        <KpiCard
          label={t('bekleyen')}
          value={ozet.bekleyenServisler}
          color={COLORS.warning}
          width={col2Width}
          onPress={() => onNavigateTab('servisler', { servisFilter: 'Bekliyor' })}
        />
        <KpiCard
          label={t('islemde')}
          value={ozet.islemdekiServisler}
          color={COLORS.info}
          width={col2Width}
          onPress={() => onNavigateTab('servisler', { servisFilter: 'İşlemde' })}
        />
        <KpiCard
          label={t('bugunBiten')}
          value={ozet.bugunTamamlanan}
          color={COLORS.success}
          width={col2Width}
          onPress={() => onNavigateTab('servisler', { servisFilter: 'Tamamlandı' })}
        />
        <KpiCard
          label={t('toplamKayit')}
          value={ozet.toplamKayit}
          color={COLORS.accent}
          width={col2Width}
          onPress={() => onNavigateTab('servisler', { servisFilter: 'Tümü' })}
        />
      </View>

      <Text style={styles.sectionTitle}>{t('hizliErisim')}</Text>
      <View style={[styles.quickGrid, { gap }]}>
        {hasPermission('YeniServis') && (
          <QuickTile icon="add-circle" label={t('yeniServis')} color={COLORS.accent} width={col2Width} onPress={() => setYeniServisOpen(true)} />
        )}
        {hasPermission('Servisler') && (
          <QuickTile icon="construct" label={t('servisler')} color={COLORS.info} width={col2Width} onPress={() => onNavigateTab('servisler', { servisFilter: 'Tümü' })} />
        )}
        {hasPermission('KasaTakibi') && (
          <QuickTile icon="wallet" label={t('kasaTakibi')} color={COLORS.success} width={col2Width} onPress={() => onNavigateTab('kasa')} />
        )}
        {(hasPermission('StokTakibi') || hasPermission('HizliSatis')) && (
          <QuickTile icon="cube" label={t('stokSatis')} color={COLORS.accent} width={col2Width} onPress={() => handleOpenStok('stok')} />
        )}
        {hasPermission('CariHesaplar') && (
          <QuickTile icon="people" label={t('cariYonetim')} color={COLORS.warning} width={col2Width} onPress={() => onNavigateTab('yonetim', { yonetimSection: 'none' })} />
        )}
        <QuickTile icon="grid" label="Tüm Modüller" color={COLORS.info} width={col2Width} onPress={() => setAllModulesOpen(true)} />
      </View>

      {/* Alt Kullanıcı & Versiyon Kartı */}
      <View style={styles.footerCard}>
        <Text style={styles.footerText}>
          {session?.fullName} ({session?.role || 'Kullanıcı'}) · AlpSoft Mobile v{CURRENT_VERSION_NAME}
        </Text>
      </View>

      {/* Tüm Modüller & Araçlar Çekmecesi */}
      <Modal visible={allModulesOpen} transparent animationType="slide" onRequestClose={() => setAllModulesOpen(false)}>
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { maxHeight: '84%', padding: contentPad }]}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginBottom: 6 }}>
              <Text style={[styles.modalTitle, { marginBottom: 0, fontSize: 16 }]}>Tüm Modüller &amp; Araçlar</Text>
              <Pressable onPress={() => setAllModulesOpen(false)} hitSlop={10}>
                <Ionicons name="close" size={24} color={COLORS.muted} />
              </Pressable>
            </View>
            <ScrollView showsVerticalScrollIndicator={false} contentContainerStyle={{ gap: 12, paddingBottom: 8 }}>
              <Text style={styles.drawerGroup}>SERVİS &amp; MÜŞTERİ</Text>
              <View style={[styles.quickGrid, { gap }]}>
                {hasPermission('DisServis') && (
                  <QuickTile icon="swap-horizontal" label={t('disServis')} color={COLORS.info} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('disServis'); }} />
                )}
                {hasPermission('Randevular') && (
                  <QuickTile icon="calendar" label={t('randevular')} color={COLORS.accent} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('randevular'); }} />
                )}
                {hasPermission('TopluMesaj') && (
                  <QuickTile icon="chatbubbles" label={t('topluSms')} color={COLORS.accent} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('sms'); }} />
                )}
                {hasPermission('StokTakibi') && (
                  <QuickTile icon="receipt" label={t('satisGecmisi')} color={COLORS.info} width={col3Width} compact onPress={() => { setAllModulesOpen(false); handleOpenStok('satis'); }} />
                )}
              </View>

              <Text style={styles.drawerGroup}>FİNANS &amp; TEDARİK</Text>
              <View style={[styles.quickGrid, { gap }]}>
                {(hasPermission('Veresiye') || hasPermission('KismiOdemeler')) && (
                  <QuickTile icon="book" label={t('veresiyeDefteri')} color={COLORS.warning} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('veresiye'); }} />
                )}
                {hasPermission('AylikMuhasebe') && (
                  <QuickTile icon="bar-chart" label={t('aylikMuhasebe')} color={COLORS.success} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('muhasebe'); }} />
                )}
                <QuickTile icon="cash" label={t('dovizHesaplayici')} color={COLORS.success} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('doviz'); }} />
                {hasPermission('Toptancilar') && (
                  <QuickTile icon="briefcase" label={t('toptanciYonetimi')} color={COLORS.warning} width={col3Width} compact onPress={() => { setAllModulesOpen(false); onNavigateTab('yonetim', { yonetimSection: 'toptanci' }); }} />
                )}
              </View>

              <Text style={styles.drawerGroup}>ENVANTER &amp; SİSTEM</Text>
              <View style={[styles.quickGrid, { gap }]}>
                {hasPermission('TelefonEnvanter') && (
                  <QuickTile icon="phone-portrait" label={t('telefonEnvanteri')} color={COLORS.warning} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('telefon'); }} />
                )}
                {hasPermission('Kategoriler') && (
                  <QuickTile icon="pricetags" label={t('kategoriMarka')} color={COLORS.warning} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('kategoriler'); }} />
                )}
                {hasPermission('Subeler') && (
                  <QuickTile icon="business" label={t('subeYonetimi')} color={COLORS.info} width={col3Width} compact onPress={() => { setAllModulesOpen(false); setActiveModule('subeler'); }} />
                )}
                {hasPermission('PersonelYonetimi') && (
                  <QuickTile icon="shield-checkmark" label={t('personelYonetimi')} color={COLORS.success} width={col3Width} compact onPress={() => { setAllModulesOpen(false); onNavigateTab('yonetim', { yonetimSection: 'personel' }); }} />
                )}
                <QuickTile icon="settings" label={t('ayarlar')} color={COLORS.muted} width={col3Width} compact onPress={() => { setAllModulesOpen(false); onNavigateTab('yonetim', { yonetimSection: 'ayarlar' }); }} />
              </View>
            </ScrollView>
          </View>
        </View>
      </Modal>

      <YeniServisModal
        visible={yeniServisOpen}
        onClose={() => setYeniServisOpen(false)}
        onCreated={loadData}
      />

      <ModulesModal
        module={activeModule}
        onClose={() => setActiveModule(null)}
      />

      {/* Şube Seçim Modalı (ScrollView ile taşma korumalı) */}
      <Modal visible={branchModal} transparent animationType="fade" onRequestClose={() => setBranchModal(false)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setBranchModal(false)}>
          <View style={styles.modalCard}>
            <Text style={styles.modalTitle}>Şube Seçin</Text>
            <ScrollView style={{ maxHeight: 320 }} contentContainerStyle={{ gap: 6 }}>
              <Pressable
                style={styles.modalRow}
                onPress={async () => {
                  await switchBranch(0, t('tumSubeler'));
                  setBranchModal(false);
                }}
              >
                <Text style={styles.modalRowText}>{t('tumSubeler')}</Text>
              </Pressable>
              {branches.map((b) => (
                <Pressable
                  key={b.branchId}
                  style={styles.modalRow}
                  onPress={async () => {
                    await switchBranch(b.branchId, b.branchName);
                    setBranchModal(false);
                  }}
                >
                  <Text style={styles.modalRowText}>
                    {b.isMerkez ? `${b.branchName} (Merkez)` : b.branchName}
                  </Text>
                </Pressable>
              ))}
            </ScrollView>
          </View>
        </Pressable>
      </Modal>

      {/* Hızlı Dil Seçici Modalı */}
      <Modal visible={langModal} transparent animationType="fade" onRequestClose={() => setLangModal(false)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setLangModal(false)}>
          <View style={styles.modalCard}>
            <Text style={styles.modalTitle}>Dil / Language</Text>
            {LANG_LABELS.map((l) => (
              <Pressable
                key={l.key}
                style={[styles.modalRow, lang === l.key && { borderWidth: 1, borderColor: COLORS.accent }]}
                onPress={() => {
                  setLang(l.key);
                  setLangModal(false);
                }}
              >
                <Text style={styles.modalRowText}>{l.label}</Text>
              </Pressable>
            ))}
          </View>
        </Pressable>
      </Modal>

      {/* Stok Lisans Kilidi Modalı */}
      <Modal visible={licenseModalOpen} transparent animationType="fade" onRequestClose={() => setLicenseModalOpen(false)}>
        <View style={styles.modalBackdrop}>
          <View style={styles.modalCard}>
            <Text style={styles.modalTitle}>Stok Modülü Lisans Kilidi</Text>
            <Text style={{ color: COLORS.muted, fontSize: 12.5 }}>
              Stok modülünü aktifleştirmek için lisans anahtarınızı girin:
            </Text>
            <TextInput
              style={styles.licInput}
              value={licenseKey}
              onChangeText={setLicenseKey}
              placeholder="Lisans Anahtarı"
              placeholderTextColor={COLORS.dim}
              autoCapitalize="characters"
            />
            <Pressable
              style={styles.licBtn}
              onPress={async () => {
                if (!licenseKey.trim()) return;
                const r = await unlockStockLicense(licenseKey);
                if (r.ok) {
                  setLicenseModalOpen(false);
                  setLicenseKey('');
                  onNavigateTab('stok', { stokTab: 'stok' });
                } else {
                  Alert.alert('Hata', r.error || 'Lisans anahtarı geçersiz.');
                }
              }}
            >
              <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Aktifleştir</Text>
            </Pressable>
            <Pressable style={styles.modalRow} onPress={() => setLicenseModalOpen(false)}>
              <Text style={[styles.modalRowText, { textAlign: 'center', color: COLORS.muted }]}>Kapat</Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </ScrollView>
  );
}

function KpiCard({
  label,
  value,
  color,
  width,
  onPress,
}: {
  label: string;
  value: number;
  color: string;
  width: number;
  onPress: () => void;
}) {
  return (
    <Pressable style={[styles.kpiCard, { width }]} onPress={onPress}>
      <Text style={[styles.kpiValue, { color }]}>{value}</Text>
      <Text style={styles.kpiLabel}>{label}</Text>
    </Pressable>
  );
}

function QuickTile({
  icon,
  label,
  color,
  width,
  compact = false,
  onPress,
}: {
  icon: keyof typeof Ionicons.glyphMap;
  label: string;
  color: string;
  width: number;
  compact?: boolean;
  onPress: () => void;
}) {
  return (
    <Pressable
      style={[
        styles.quickTile,
        { width },
        compact && { padding: 11, minHeight: 88, alignItems: 'center', justifyContent: 'center' },
      ]}
      onPress={onPress}
    >
      <View style={[styles.quickIcon, { backgroundColor: `${color}22` }]}>
        <Ionicons name={icon} size={compact ? 20 : 22} color={color} />
      </View>
      <Text
        style={[styles.quickLabel, compact && { fontSize: 11.5, textAlign: 'center' }]}
        numberOfLines={2}
      >
        {label}
      </Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  scroll: { flex: 1 },
  content: { padding: 16, paddingBottom: 110, gap: 14 },
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 10,
  },
  company: {
    color: COLORS.accent,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.8,
    textTransform: 'uppercase',
  },
  user: { color: COLORS.text, fontSize: 20, fontWeight: '900' },
  headerActions: { flexDirection: 'row', alignItems: 'center', gap: 6 },
  iconBadge: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 8,
    paddingVertical: 5,
  },
  iconBadgeTxt: { fontSize: 11, fontWeight: '900' },
  langPill: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 9,
    paddingVertical: 6,
  },
  langPillTxt: { color: COLORS.text, fontSize: 11, fontWeight: '800' },
  exitBtn: {
    backgroundColor: COLORS.dangerSoft,
    borderRadius: RADIUS.pill,
    padding: 6,
  },
  kurBadge: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    justifyContent: 'center',
  },
  kurText: { color: COLORS.success, fontWeight: '800', fontSize: 12 },
  branchBar: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.borderStrong,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    paddingVertical: 11,
  },
  branchText: { flex: 1, color: COLORS.text, fontWeight: '700', fontSize: 13 },
  kpiGrid: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
  kpiCard: {
    width: '48.5%',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 16,
    gap: 4,
  },
  kpiValue: { fontSize: 28, fontWeight: '900' },
  kpiLabel: { color: COLORS.muted, fontSize: 12.5, fontWeight: '700' },
  sectionTitle: {
    color: COLORS.muted,
    fontSize: 11,
    fontWeight: '800',
    letterSpacing: 1.2,
    marginTop: 4,
  },
  drawerGroup: {
    color: COLORS.accent,
    fontSize: 11,
    fontWeight: '800',
    letterSpacing: 1,
    marginTop: 2,
  },
  quickGrid: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
  quickTile: {
    width: '48.5%',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 14,
    gap: 8,
  },
  quickIcon: {
    width: 40,
    height: 40,
    borderRadius: 12,
    alignItems: 'center',
    justifyContent: 'center',
  },
  quickLabel: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  footerCard: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.md,
    padding: 12,
    borderWidth: 1,
    borderColor: COLORS.border,
    alignItems: 'center',
  },
  footerText: { color: COLORS.dim, fontSize: 11.5, fontWeight: '700' },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.7)',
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
  modalTitle: {
    color: COLORS.accent,
    fontSize: 15,
    fontWeight: '800',
    marginBottom: 4,
  },
  modalRow: {
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 13,
  },
  modalRowText: { color: COLORS.text, fontWeight: '700', fontSize: 14 },
  licInput: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 46,
    color: COLORS.text,
  },
  licBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
});

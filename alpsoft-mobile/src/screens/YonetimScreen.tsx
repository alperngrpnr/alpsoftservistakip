import React, { useState } from 'react';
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
import { AyarlarModal } from '../components/AyarlarModal';
import { CariYonetimModal } from '../components/CariYonetimModal';
import { ToptanciYonetimModal } from '../components/ToptanciYonetimModal';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { AppLang, useI18n } from '../services/i18n';
import { COLORS, RADIUS } from '../theme/obsidian';
import { WorkerDto } from '../types/api';

const LANGS: { code: AppLang; label: string }[] = [
  { code: 'tr', label: 'TR' },
  { code: 'en', label: 'EN' },
  { code: 'de', label: 'DE' },
  { code: 'sq', label: 'SQ' },
  { code: 'pl', label: 'PL' },
];

const PERMISSION_GROUPS = [
  {
    title: 'Servis & Müşteri',
    items: [
      { key: 'Servisler', label: 'Servis Kayıtları' },
      { key: 'YeniServis', label: 'Yeni Servis Oluştur' },
      { key: 'DisServis', label: 'Dış Servis' },
      { key: 'Randevular', label: 'Online Randevular' },
    ],
  },
  {
    title: 'Kasa & Muhasebe',
    items: [
      { key: 'KasaTakibi', label: 'Günlük Kasa Takibi' },
      { key: 'Veresiye', label: 'Veresiye Defteri' },
      { key: 'KismiOdemeler', label: 'Kısmi Ödemeler' },
      { key: 'AylikMuhasebe', label: 'Aylık Muhasebe' },
      { key: 'CariHesaplar', label: 'Cari Hesaplar' },
    ],
  },
  {
    title: 'Stok & Satış',
    items: [
      { key: 'StokTakibi', label: 'Stok Takibi' },
      { key: 'HizliSatis', label: 'Hızlı / Cari Satış' },
      { key: 'Toptancilar', label: 'Toptancı Yönetimi' },
      { key: 'TelefonEnvanter', label: 'Telefon Envanteri' },
      { key: 'Kategoriler', label: 'Kategori / Marka / Model' },
    ],
  },
  {
    title: 'Yönetim & Ayarlar',
    items: [
      { key: 'Subeler', label: 'Şube Yönetimi' },
      { key: 'TopluMesaj', label: 'Toplu SMS & WhatsApp' },
      { key: 'PersonelYonetimi', label: 'Personel Yönetimi' },
    ],
  },
];

const ALL_PERM_KEYS = PERMISSION_GROUPS.flatMap((g) => g.items.map((i) => i.key));

export function YonetimScreen({
  initialSection,
  onSectionHandled,
}: {
  initialSection?: 'none' | 'toptanci' | 'personel' | 'ayarlar';
  onSectionHandled?: () => void;
} = {}) {
  const { session, signOut, hasPermission } = useAuth();
  const { lang, setLang } = useI18n();
  const [cariModal, setCariModal] = useState(false);
  const [topModal, setTopModal] = useState(false);

  const [workerModal, setWorkerModal] = useState(false);
  const [workers, setWorkers] = useState<WorkerDto[]>([]);
  const [wName, setWName] = useState('');
  const [wEmail, setWEmail] = useState('');
  const [wPass, setWPass] = useState('');
  const [yetkiTarget, setYetkiTarget] = useState<WorkerDto | null>(null);
  const [selectedPerms, setSelectedPerms] = useState<string[]>([]);

  const [ayarlarOpen, setAyarlarOpen] = useState(false);
  const [notesOpen, setNotesOpen] = useState(false);

  const isDemo =
    (session?.email || '').toLowerCase().includes('demo') ||
    (session?.role || '').toLowerCase().includes('demo');

  const maxUsers = session?.maxUsers || 5;

  const handleAddWorker = async () => {
    if (isDemo) {
      Alert.alert('Demo Hesap', 'Demo hesapta yeni personel eklenemez.');
      return;
    }
    if (workers.length >= maxUsers) {
      Alert.alert('Lisans Limiti', `Paketiniz en fazla ${maxUsers} kullanıcıya izin veriyor.`);
      return;
    }
    if (!wName.trim() || !wEmail.trim() || wPass.length < 6) {
      Alert.alert('Uyarı', 'Ad Soyad, E-posta ve en az 6 haneli şifre girin.');
      return;
    }
    const r = await api.createWorker({ fullName: wName, email: wEmail, password: wPass });
    if (r.ok) {
      setWName('');
      setWEmail('');
      setWPass('');
      const ref = await api.getWorkers();
      if (ref.ok) setWorkers(ref.data);
    } else {
      Alert.alert('Hata', r.error);
    }
  };

  const isPatronOrPermitted =
    (session?.role || '').toLowerCase().includes('patron') ||
    (session?.role || '').toLowerCase().includes('admin') ||
    hasPermission('PersonelYonetimi');

  const canCari = hasPermission('CariHesaplar');
  const canToptanci = hasPermission('Toptancilar');

  const openWorkers = async () => {
    const res = await api.getWorkers();
    if (res.ok) setWorkers(res.data);
    setWorkerModal(true);
  };

  React.useEffect(() => {
    if (!initialSection || initialSection === 'none') return;
    if (initialSection === 'toptanci' && canToptanci) setTopModal(true);
    else if (initialSection === 'personel' && isPatronOrPermitted) openWorkers();
    else if (initialSection === 'ayarlar') setAyarlarOpen(true);
    onSectionHandled?.();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialSection]);

  const openYetkiEditor = (w: WorkerDto) => {
    setYetkiTarget(w);
    const current = (w.permissions || '')
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean);
    setSelectedPerms(current.length > 0 ? current : ['Servisler', 'YeniServis', 'StokTakibi']);
  };

  const saveYetkiler = async () => {
    if (!yetkiTarget) return;
    const res = await api.updateWorkerPermissions(
      yetkiTarget.id || 0,
      yetkiTarget.email,
      selectedPerms.join(',')
    );
    if (res.ok) {
      setYetkiTarget(null);
      Alert.alert('Başarılı', 'Personel yetkileri güncellendi.');
      const ref = await api.getWorkers();
      if (ref.ok) setWorkers(ref.data);
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  return (
    <ScrollView contentContainerStyle={styles.content}>
      <Text style={styles.title}>Yönetim & Profil</Text>

      <View style={styles.profileCard}>
        <View style={styles.avatar}>
          <Text style={styles.avatarText}>
            {(session?.fullName || 'A').slice(0, 1).toUpperCase()}
          </Text>
        </View>
        <View style={{ flex: 1 }}>
          <Text style={styles.name}>{session?.fullName}</Text>
          <Text style={styles.meta}>
            {session?.companyName} · {session?.role}
          </Text>
          <Text style={styles.branch}>Aktif Şube: {session?.activeBranchName}</Text>
        </View>
      </View>

      {canCari && (
        <Pressable style={styles.menuBtn} onPress={() => setCariModal(true)}>
          <Ionicons name="people" size={20} color={COLORS.accent} />
          <Text style={styles.menuText}>Cari Hesaplar (Listele, Detay & Düzenle)</Text>
          <Ionicons name="chevron-forward" size={18} color={COLORS.muted} />
        </Pressable>
      )}

      {canToptanci && (
        <Pressable style={styles.menuBtn} onPress={() => setTopModal(true)}>
          <Ionicons name="briefcase" size={20} color={COLORS.info} />
          <Text style={styles.menuText}>Toptancılar & Parça Alım Geçmişi</Text>
          <Ionicons name="chevron-forward" size={18} color={COLORS.muted} />
        </Pressable>
      )}

      {isPatronOrPermitted && (
        <Pressable style={styles.menuBtn} onPress={openWorkers}>
          <Ionicons name="shield-checkmark" size={20} color={COLORS.success} />
          <Text style={styles.menuText}>Personel Yönetimi & 17 Yetki Ayarı</Text>
          <Ionicons name="chevron-forward" size={18} color={COLORS.muted} />
        </Pressable>
      )}

      <Pressable style={styles.menuBtn} onPress={() => setAyarlarOpen(true)}>
        <Ionicons name="settings" size={20} color={COLORS.warning} />
        <Text style={styles.menuText}>Firma, SMS & WhatsApp QR Ayarları</Text>
        <Ionicons name="chevron-forward" size={18} color={COLORS.muted} />
      </Pressable>

      <Pressable style={styles.menuBtn} onPress={() => setNotesOpen(true)}>
        <Ionicons name="sparkles-outline" size={20} color={COLORS.accent} />
        <Text style={styles.menuText}>Yenilikler &amp; Güncelleme Notları</Text>
        <Ionicons name="chevron-forward" size={18} color={COLORS.muted} />
      </Pressable>

      {/* Uygulama Dili Seçimi */}
      <View style={styles.langCard}>
        <Text style={styles.langTitle}>Uygulama Dili</Text>
        <View style={{ flexDirection: 'row', gap: 6 }}>
          {LANGS.map((l) => {
            const active = lang === l.code;
            return (
              <Pressable
                key={l.code}
                style={[styles.langBtn, active && styles.langBtnActive]}
                onPress={() => setLang(l.code)}
              >
                <Text style={[styles.langText, active && { color: COLORS.bg }]}>{l.label}</Text>
              </Pressable>
            );
          })}
        </View>
      </View>

      <Pressable
        style={[styles.menuBtn, { borderColor: COLORS.dangerSoft }]}
        onPress={() =>
          Alert.alert('Çıkış Yap', 'Oturumu kapatmak istiyor musunuz?', [
            { text: 'İptal', style: 'cancel' },
            { text: 'Çıkış Yap', style: 'destructive', onPress: signOut },
          ])
        }
      >
        <Ionicons name="log-out-outline" size={20} color={COLORS.danger} />
        <Text style={[styles.menuText, { color: COLORS.danger }]}>Çıkış Yap</Text>
      </Pressable>

      <CariYonetimModal visible={cariModal} onClose={() => setCariModal(false)} />
      <ToptanciYonetimModal visible={topModal} onClose={() => setTopModal(false)} />

      {/* Personel Yönetimi Modal */}
      <Modal visible={workerModal} transparent animationType="slide" onRequestClose={() => setWorkerModal(false)}>
        <KeyboardAvoidingView style={styles.modalBackdrop} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
          <View style={styles.modalCard}>
            <View style={styles.modalHeader}>
              <Text style={styles.modalTitle}>Personel Yönetimi</Text>
              <Pressable onPress={() => setWorkerModal(false)}>
                <Ionicons name="close" size={22} color={COLORS.muted} />
              </Pressable>
            </View>

            {/* Lisans Kullanım Kartı */}
            <View style={styles.licenseBox}>
              <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
                Lisans Kullanımı: {workers.length} / {maxUsers} Kullanıcı
              </Text>
              <View style={styles.pbTrack}>
                <View
                  style={[
                    styles.pbFill,
                    { width: `${Math.min(100, (workers.length / Math.max(1, maxUsers)) * 100)}%` },
                  ]}
                />
              </View>
            </View>

            <TextInput style={styles.input} value={wName} onChangeText={setWName} placeholder="Personel Ad Soyad *" placeholderTextColor={COLORS.dim} />
            <TextInput style={styles.input} value={wEmail} onChangeText={setWEmail} placeholder="E-posta *" placeholderTextColor={COLORS.dim} autoCapitalize="none" keyboardType="email-address" />
            <TextInput style={styles.input} value={wPass} onChangeText={setWPass} placeholder="Şifre (en az 6 hane) *" placeholderTextColor={COLORS.dim} secureTextEntry />
            <Pressable style={styles.addBtn} onPress={handleAddWorker}>
              <Text style={styles.addBtnText}>+ Yeni Personel Ekle</Text>
            </Pressable>

            <FlatList
              style={{ maxHeight: 240 }}
              data={workers}
              keyExtractor={(w) => w.email}
              renderItem={({ item }) => (
                <View style={styles.listRow}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.rowName}>{item.fullName}</Text>
                    <Text style={styles.rowSub}>
                      {item.email} · {item.role}
                    </Text>
                    <View style={{ flexDirection: 'row', gap: 6, marginTop: 4 }}>
                      <Pressable
                        style={styles.miniTag}
                        onPress={async () => {
                          const r = await api.toggleWorkerMobile(item.email, !item.allowMobileAccess);
                          if (r.ok) {
                            const ref = await api.getWorkers();
                            if (ref.ok) setWorkers(ref.data);
                          } else Alert.alert('Hata', r.error);
                        }}
                      >
                        <Text style={{ color: item.allowMobileAccess ? COLORS.success : COLORS.danger, fontSize: 11, fontWeight: '800' }}>
                          Mobil: {item.allowMobileAccess ? 'İzinli' : 'Kapalı'}
                        </Text>
                      </Pressable>
                      <Pressable style={styles.miniTag} onPress={() => openYetkiEditor(item)}>
                        <Text style={{ color: COLORS.accent, fontSize: 11, fontWeight: '800' }}>
                          🛡️ Yetkiler
                        </Text>
                      </Pressable>
                      <Pressable
                        style={styles.miniTag}
                        onPress={() =>
                          Alert.alert('Personeli Sil', `${item.fullName} silinsin mi?`, [
                            { text: 'İptal', style: 'cancel' },
                            {
                              text: 'Sil',
                              style: 'destructive',
                              onPress: async () => {
                                const r = await api.deleteWorker(item.email);
                                if (r.ok) {
                                  const ref = await api.getWorkers();
                                  if (ref.ok) setWorkers(ref.data);
                                } else Alert.alert('Hata', r.error);
                              },
                            },
                          ])
                        }
                      >
                        <Text style={{ color: COLORS.danger, fontSize: 11, fontWeight: '800' }}>Sil</Text>
                      </Pressable>
                    </View>
                  </View>
                </View>
              )}
            />
          </View>
        </KeyboardAvoidingView>
      </Modal>

      {/* 17-Yetki Modül Editörü (PersonelYetkiWindow) */}
      <Modal visible={yetkiTarget !== null} animationType="slide" onRequestClose={() => setYetkiTarget(null)}>
        <View style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }}>
          <View style={[styles.modalHeader, { paddingHorizontal: 18, paddingBottom: 12, borderBottomWidth: 1, borderColor: COLORS.border }]}>
            <Text style={styles.modalTitle}>Yetkiler: {yetkiTarget?.fullName}</Text>
            <Pressable onPress={() => setYetkiTarget(null)}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
          <ScrollView contentContainerStyle={{ padding: 16, gap: 10, paddingBottom: 40 }}>
            <View style={{ flexDirection: 'row', gap: 6 }}>
              <Pressable style={styles.presetBtn} onPress={() => setSelectedPerms(ALL_PERM_KEYS)}>
                <Text style={styles.presetText}>Tümünü Seç</Text>
              </Pressable>
              <Pressable
                style={styles.presetBtn}
                onPress={() => setSelectedPerms(['Servisler', 'YeniServis', 'DisServis', 'Randevular', 'StokTakibi', 'HizliSatis'])}
              >
                <Text style={styles.presetText}>Standart Personel</Text>
              </Pressable>
              <Pressable
                style={styles.presetBtn}
                onPress={() =>
                  setSelectedPerms((prev) =>
                    prev.filter((k) => !['KasaTakibi', 'AylikMuhasebe', 'Veresiye', 'CariHesaplar'].includes(k))
                  )
                }
              >
                <Text style={styles.presetText}>Kasa Kilitle</Text>
              </Pressable>
            </View>

            {PERMISSION_GROUPS.map((grp) => (
              <View key={grp.title} style={styles.permCard}>
                <Text style={styles.permTitle}>{grp.title}</Text>
                {grp.items.map((it) => {
                  const checked = selectedPerms.includes(it.key);
                  return (
                    <Pressable
                      key={it.key}
                      style={styles.permRow}
                      onPress={() =>
                        setSelectedPerms((prev) =>
                          checked ? prev.filter((k) => k !== it.key) : [...prev, it.key]
                        )
                      }
                    >
                      <Ionicons
                        name={checked ? 'checkbox' : 'square-outline'}
                        size={20}
                        color={checked ? COLORS.accent : COLORS.muted}
                      />
                      <Text style={{ color: COLORS.text, fontWeight: '700', fontSize: 13 }}>{it.label}</Text>
                    </Pressable>
                  );
                })}
              </View>
            ))}

            <Pressable style={styles.addBtn} onPress={saveYetkiler}>
              <Text style={styles.addBtnText}>Yetkileri Kaydet ({selectedPerms.length})</Text>
            </Pressable>
          </ScrollView>
        </View>
      </Modal>

      {/* Yenilikler & Güncelleme Notları (UpdateNotesWindow) */}
      <Modal visible={notesOpen} transparent animationType="fade" onRequestClose={() => setNotesOpen(false)}>
        <Pressable style={styles.notesBackdrop} onPress={() => setNotesOpen(false)}>
          <Pressable style={styles.notesCard} onPress={() => {}}>
            <Text style={styles.modalTitle}>✨ Sürüm v2.0 Yenilikleri</Text>
            <Text style={{ color: COLORS.text, fontSize: 12.5, lineHeight: 19 }}>
              • Tam Masaüstü (Desktop) Özellik Eşitliği sağlandı.{'\n'}
              • Servis Fişi, Termal Etiket, Müşteri Bildirim Merkezi (Fiyat Onayı + Google Yorum) &amp; Kamera Fotoğrafçısı eklendi.{'\n'}
              • Çoklu Şube, Şubesiz Kayıt Aktarımı ve Şube Stok Transferi eklendi.{'\n'}
              • Aylık Muhasebe (8 KPI + Günlük Kasa + CSV), Kısmi Ödemeler, Cari &amp; Toptancı Detayları ve Toplu SMS / WhatsApp Asistanı eklendi.{'\n'}
              • Personel 17 Modül Yetkilendirme ve 5 Dil Desteği aktif edildi.
            </Text>
            <Pressable style={styles.addBtn} onPress={() => setNotesOpen(false)}>
              <Text style={styles.addBtnText}>Tamam</Text>
            </Pressable>
          </Pressable>
        </Pressable>
      </Modal>

      <AyarlarModal visible={ayarlarOpen} onClose={() => setAyarlarOpen(false)} />
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  content: { padding: 16, paddingBottom: 110, gap: 12 },
  title: { color: COLORS.text, fontSize: 22, fontWeight: '900' },
  profileCard: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 16,
  },
  avatar: { width: 52, height: 52, borderRadius: 26, backgroundColor: COLORS.accentSoft, alignItems: 'center', justifyContent: 'center' },
  avatarText: { color: COLORS.accent, fontSize: 22, fontWeight: '900' },
  name: { color: COLORS.text, fontSize: 16, fontWeight: '800' },
  meta: { color: COLORS.muted, fontSize: 12.5 },
  branch: { color: COLORS.accent, fontSize: 12, fontWeight: '700', marginTop: 2 },
  menuBtn: { flexDirection: 'row', alignItems: 'center', gap: 12, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.lg, padding: 16 },
  menuText: { flex: 1, color: COLORS.text, fontSize: 14.5, fontWeight: '700' },
  langCard: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.lg, padding: 14, gap: 8 },
  langTitle: { color: COLORS.muted, fontSize: 12, fontWeight: '800' },
  langBtn: { flex: 1, backgroundColor: COLORS.surface2, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingVertical: 7, alignItems: 'center' },
  langBtnActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  langText: { color: COLORS.text, fontWeight: '800', fontSize: 12 },
  modalBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.72)', justifyContent: 'flex-end' },
  modalCard: { backgroundColor: COLORS.bg, borderTopLeftRadius: RADIUS.xl, borderTopRightRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 18, gap: 10, maxHeight: '88%' },
  modalHeader: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  modalTitle: { color: COLORS.accent, fontSize: 17, fontWeight: '900' },
  licenseBox: { backgroundColor: COLORS.surface, borderRadius: RADIUS.md, padding: 10, gap: 6 },
  pbTrack: { height: 6, backgroundColor: COLORS.surface2, borderRadius: 3, overflow: 'hidden' },
  pbFill: { height: 6, backgroundColor: COLORS.accent },
  input: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, paddingHorizontal: 12, height: 44, color: COLORS.text },
  addBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, height: 44, alignItems: 'center', justifyContent: 'center' },
  addBtnText: { color: COLORS.bg, fontWeight: '900' },
  listRow: { backgroundColor: COLORS.surface, borderRadius: RADIUS.md, padding: 12, marginTop: 6 },
  rowName: { color: COLORS.text, fontWeight: '700', fontSize: 14 },
  rowSub: { color: COLORS.muted, fontSize: 11.5 },
  miniTag: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.sm, paddingHorizontal: 8, paddingVertical: 4 },
  presetBtn: { flex: 1, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingVertical: 7, alignItems: 'center' },
  presetText: { color: COLORS.accent, fontWeight: '800', fontSize: 11 },
  permCard: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.lg, padding: 12, gap: 8 },
  permTitle: { color: COLORS.accent, fontSize: 12, fontWeight: '900' },
  permRow: { flexDirection: 'row', alignItems: 'center', gap: 10 },
  notesBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.75)', justifyContent: 'center', padding: 20 },
  notesCard: { backgroundColor: COLORS.surface, borderRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 18, gap: 12 },
});

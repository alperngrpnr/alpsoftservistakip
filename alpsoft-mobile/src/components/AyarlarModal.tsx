import React, { useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Image,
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
import { AppLang, LANG_LABELS, useI18n } from '../services/i18n';
import { COLORS, RADIUS } from '../theme/obsidian';
import { openWhatsApp } from '../utils/deviceUtils';

interface AyarlarModalProps {
  visible: boolean;
  onClose: () => void;
}

const SMS_PROVIDERS = ['Netgsm', 'İletiMerkezi', 'MutluCell', 'Özel HTTP API'] as const;

export function AyarlarModal({ visible, onClose }: AyarlarModalProps) {
  const { lang, setLang } = useI18n();
  const [tab, setTab] = useState<'firma' | 'sms' | 'whatsapp'>('firma');
  const [loading, setLoading] = useState(false);

  // Firma
  const [companyName, setCompanyName] = useState('');
  const [phone, setPhone] = useState('');
  const [address, setAddress] = useState('');
  const [iban, setIban] = useState('');
  const [vergiDairesi, setVergiDairesi] = useState('');
  const [vergiNo, setVergiNo] = useState('');
  const [logoUrl, setLogoUrl] = useState('');
  const [googleReviewUrl, setGoogleReviewUrl] = useState('');
  const [patronTel, setPatronTel] = useState('');
  const [gunSonuSaat, setGunSonuSaat] = useState('20:00');
  const [gunSonuAktif, setGunSonuAktif] = useState(true);

  // SMS
  const [smsProvider, setSmsProvider] = useState<string>('Netgsm');
  const [smsUser, setSmsUser] = useState('');
  const [smsPassword, setSmsPassword] = useState('');
  const [smsHeader, setSmsHeader] = useState('');
  const [smsApiUrlTemplate, setSmsApiUrlTemplate] = useState('');
  const [testSmsPhone, setTestSmsPhone] = useState('');
  const [autoKabul, setAutoKabul] = useState(false);
  const [autoTamam, setAutoTamam] = useState(false);

  // WhatsApp
  const [waConnected, setWaConnected] = useState(false);
  const [waGatewayConfigured, setWaGatewayConfigured] = useState(true);
  const [waPhone, setWaPhone] = useState('');
  const [waProfileName, setWaProfileName] = useState('');
  const [waQr, setWaQr] = useState('');
  const [waPairing, setWaPairing] = useState('');
  const [waTestPhone, setWaTestPhone] = useState('');

  // Yardım & Güncelleme Notları
  const [mailHelpOpen, setMailHelpOpen] = useState(false);

  const refreshWaStatus = async () => {
    const wRes = await api.getWhatsAppStatus();
    if (wRes.ok) {
      setWaConnected(wRes.connected);
      setWaGatewayConfigured(wRes.gatewayConfigured);
      setWaPhone(wRes.phoneNumber);
      setWaProfileName(wRes.profileName);
      if (wRes.connected) {
        setWaQr('');
        setWaPairing('');
      }
    }
  };

  const loadAll = async () => {
    setLoading(true);
    const [cRes, sRes] = await Promise.all([
      api.getCompanySettings(),
      api.getSmsSettings(),
      refreshWaStatus(),
    ]);

    if (cRes.ok && cRes.data) {
      const c = cRes.data;
      setCompanyName(String(c.companyName ?? c.CompanyName ?? ''));
      setPhone(String(c.phone ?? c.Phone ?? ''));
      setAddress(String(c.address ?? c.Address ?? ''));
      setIban(String(c.iban ?? c.Iban ?? ''));
      setVergiDairesi(String(c.vergiDairesi ?? c.VergiDairesi ?? ''));
      setVergiNo(String(c.vergiNo ?? c.VergiNo ?? ''));
      setLogoUrl(String(c.logoUrl ?? c.LogoUrl ?? ''));
      setGoogleReviewUrl(String(c.googleMapsReviewUrl ?? c.GoogleMapsReviewUrl ?? c.googleReviewUrl ?? ''));
      setPatronTel(String(c.patronTelefon ?? c.PatronTelefon ?? ''));
      setGunSonuSaat(String(c.gunSonuRaporSaati ?? c.GunSonuRaporSaati ?? '20:00'));
      setGunSonuAktif(Boolean(c.gunSonuRaporAktif ?? c.GunSonuRaporAktif ?? true));
    }

    if (sRes.ok && sRes.data) {
      const s = sRes.data;
      setSmsProvider(String(s.smsProvider ?? s.SmsProvider ?? 'Netgsm'));
      setSmsUser(String(s.smsUser ?? s.SmsUser ?? ''));
      setSmsPassword(String(s.smsPassword ?? s.SmsPassword ?? ''));
      setSmsHeader(String(s.smsHeader ?? s.SmsHeader ?? ''));
      setSmsApiUrlTemplate(String(s.smsApiUrlTemplate ?? s.SmsApiUrlTemplate ?? ''));
      setAutoKabul(Boolean(s.autoSmsOnKabul ?? s.AutoSmsOnKabul ?? false));
      setAutoTamam(Boolean(s.autoSmsOnCompleted ?? s.AutoSmsOnCompleted ?? false));
    }

    setLoading(false);
  };

  useEffect(() => {
    if (visible) loadAll();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visible]);

  // 3 sn WhatsApp QR otomatik polling
  useEffect(() => {
    if (!visible || !waQr || waConnected) return;
    const id = setInterval(() => {
      refreshWaStatus();
    }, 3000);
    return () => clearInterval(id);
  }, [visible, waQr, waConnected]);

  const saveCompany = async () => {
    const r = await api.saveCompanySettings({
      CompanyName: companyName.trim(),
      Phone: phone.trim(),
      Address: address.trim(),
      Iban: iban.trim(),
      VergiDairesi: vergiDairesi.trim(),
      VergiNo: vergiNo.trim(),
      LogoUrl: logoUrl.trim(),
      GoogleMapsReviewUrl: googleReviewUrl.trim(),
      PatronTelefon: patronTel.trim(),
      GunSonuRaporSaati: gunSonuSaat.trim(),
      GunSonuRaporAktif: gunSonuAktif,
    });
    Alert.alert(r.ok ? 'Kaydedildi' : 'Hata', r.ok ? 'Firma ayarları güncellendi.' : r.error);
  };

  const saveSms = async () => {
    const r = await api.saveSmsSettings({
      SmsProvider: smsProvider,
      SmsUser: smsUser.trim(),
      SmsPassword: smsPassword.trim(),
      SmsHeader: smsHeader.trim(),
      SmsApiUrlTemplate: smsApiUrlTemplate.trim(),
      AutoSmsOnKabul: autoKabul,
      AutoSmsOnCompleted: autoTamam,
    });
    Alert.alert(r.ok ? 'Kaydedildi' : 'Hata', r.ok ? 'SMS ayarları güncellendi.' : r.error);
  };

  const connectWa = async () => {
    setLoading(true);
    const r = await api.connectWhatsAppQr();
    setLoading(false);
    if (r.connected) {
      setWaConnected(true);
      setWaQr('');
      Alert.alert('Bağlı', 'WhatsApp hattı aktif.');
    } else if (r.qrBase64) {
      setWaQr(r.qrBase64);
      setWaPairing(r.pairingCode);
    } else {
      Alert.alert('Bilgi', r.error || 'QR üretilemedi.');
    }
  };

  const disconnectWa = () => {
    Alert.alert('Bağlantıyı Kes', 'WhatsApp bağlantısını kesmek istediğinize emin misiniz?', [
      { text: 'İptal', style: 'cancel' },
      {
        text: 'Bağlantıyı Kes',
        style: 'destructive',
        onPress: async () => {
          await api.disconnectWhatsApp();
          setWaConnected(false);
          setWaQr('');
          setWaPhone('');
        },
      },
    ]);
  };

  const sendTestRapor = async () => {
    if (!patronTel.trim()) {
      Alert.alert('Uyarı', 'Önce Patron Telefonunu girip kaydedin.');
      return;
    }
    const r = await api.getGunSonuOzet();
    if (!r.ok || !r.mesaj) {
      Alert.alert('Hata', r.error || 'Rapor oluşturulamadı.');
      return;
    }
    openWhatsApp(patronTel, r.mesaj);
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <KeyboardAvoidingView
        style={styles.root}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <View style={styles.header}>
          <Text style={styles.title}>Sistem Ayarları</Text>
          <View style={{ flexDirection: 'row', gap: 12, alignItems: 'center' }}>
            <Pressable onPress={() => setMailHelpOpen(true)}>
              <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 12 }}>
                📧 Mail Rehberi
              </Text>
            </Pressable>
            <Pressable onPress={onClose}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
        </View>

        <View style={styles.tabs}>
          {(
            [
              ['firma', 'Firma & Rapor'],
              ['sms', 'SMS Ayarları'],
              ['whatsapp', 'WhatsApp QR'],
            ] as const
          ).map(([k, lbl]) => (
            <Pressable
              key={k}
              style={[styles.tabPill, tab === k && styles.tabPillActive]}
              onPress={() => setTab(k)}
            >
              <Text style={[styles.tabText, tab === k && { color: COLORS.bg }]}>{lbl}</Text>
            </Pressable>
          ))}
        </View>

        {loading ? (
          <ActivityIndicator color={COLORS.accent} style={{ marginTop: 40 }} />
        ) : (
          <ScrollView contentContainerStyle={styles.body} keyboardShouldPersistTaps="handled">
            {tab === 'firma' && (
              <>
                <Text style={styles.lbl}>Uygulama Dili</Text>
                <View style={{ flexDirection: 'row', gap: 6 }}>
                  {LANG_LABELS.map((l) => (
                    <Pressable
                      key={l.key}
                      style={[styles.langBtn, lang === l.key && styles.tabPillActive]}
                      onPress={() => setLang(l.key as AppLang)}
                    >
                      <Text style={[styles.tabText, lang === l.key && { color: COLORS.bg }]}>
                        {l.label}
                      </Text>
                    </Pressable>
                  ))}
                </View>

                <Text style={styles.lbl}>Firma Adı</Text>
                <TextInput style={styles.input} value={companyName} onChangeText={setCompanyName} />
                <Text style={styles.lbl}>Firma Telefon</Text>
                <TextInput style={styles.input} value={phone} onChangeText={setPhone} keyboardType="phone-pad" />
                <Text style={styles.lbl}>Adres</Text>
                <TextInput style={styles.input} value={address} onChangeText={setAddress} />
                <Text style={styles.lbl}>IBAN</Text>
                <TextInput style={styles.input} value={iban} onChangeText={setIban} />
                <View style={{ flexDirection: 'row', gap: 8 }}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.lbl}>Vergi Dairesi</Text>
                    <TextInput style={styles.input} value={vergiDairesi} onChangeText={setVergiDairesi} />
                  </View>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.lbl}>Vergi No</Text>
                    <TextInput style={styles.input} value={vergiNo} onChangeText={setVergiNo} keyboardType="numeric" />
                  </View>
                </View>
                <Text style={styles.lbl}>Logo URL</Text>
                <TextInput style={styles.input} value={logoUrl} onChangeText={setLogoUrl} autoCapitalize="none" />
                <Text style={styles.lbl}>Google Haritalar Değerlendirme Linki</Text>
                <TextInput style={styles.input} value={googleReviewUrl} onChangeText={setGoogleReviewUrl} autoCapitalize="none" placeholder="https://g.page/r/..." placeholderTextColor={COLORS.dim} />
                <Text style={styles.lbl}>Gün Sonu Patron Telefonu</Text>
                <TextInput style={styles.input} value={patronTel} onChangeText={setPatronTel} keyboardType="phone-pad" />
                <Text style={styles.lbl}>Rapor Saati (HH:mm)</Text>
                <TextInput style={styles.input} value={gunSonuSaat} onChangeText={setGunSonuSaat} />
                <View style={styles.switchRow}>
                  <Text style={{ color: COLORS.text, fontWeight: '700' }}>Otomatik Gün Sonu Raporu</Text>
                  <Switch value={gunSonuAktif} onValueChange={setGunSonuAktif} thumbColor={COLORS.accent} />
                </View>
                <Pressable style={styles.saveBtn} onPress={saveCompany}>
                  <Text style={styles.saveText}>Firma Ayarlarını Kaydet</Text>
                </Pressable>
                <Pressable style={styles.secBtn} onPress={sendTestRapor}>
                  <Text style={styles.secText}>Patron Gün Sonu Raporunu Test Gönder</Text>
                </Pressable>
              </>
            )}

            {tab === 'sms' && (
              <>
                <Text style={styles.lbl}>SMS Sağlayıcı</Text>
                <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
                  {SMS_PROVIDERS.map((p) => (
                    <Pressable
                      key={p}
                      style={[styles.provChip, smsProvider === p && styles.tabPillActive]}
                      onPress={() => setSmsProvider(p)}
                    >
                      <Text style={[styles.tabText, smsProvider === p && { color: COLORS.bg }]}>
                        {p}
                      </Text>
                    </Pressable>
                  ))}
                </ScrollView>
                <Text style={styles.lbl}>Kullanıcı Adı / API Key</Text>
                <TextInput style={styles.input} value={smsUser} onChangeText={setSmsUser} autoCapitalize="none" />
                <Text style={styles.lbl}>Şifre / Secret</Text>
                <TextInput style={styles.input} value={smsPassword} onChangeText={setSmsPassword} secureTextEntry />
                <Text style={styles.lbl}>Gönderici Başlığı (Originator)</Text>
                <TextInput style={styles.input} value={smsHeader} onChangeText={setSmsHeader} />
                {smsProvider === 'Özel HTTP API' && (
                  <>
                    <Text style={styles.lbl}>Özel HTTP API URL Şablonu</Text>
                    <TextInput style={styles.input} value={smsApiUrlTemplate} onChangeText={setSmsApiUrlTemplate} autoCapitalize="none" />
                  </>
                )}
                <View style={styles.switchRow}>
                  <Text style={{ color: COLORS.text, fontWeight: '700' }}>Cihaz Kabulde Otomatik SMS</Text>
                  <Switch value={autoKabul} onValueChange={setAutoKabul} thumbColor={COLORS.accent} />
                </View>
                <View style={styles.switchRow}>
                  <Text style={{ color: COLORS.text, fontWeight: '700' }}>Tamamlanınca Otomatik SMS</Text>
                  <Switch value={autoTamam} onValueChange={setAutoTamam} thumbColor={COLORS.accent} />
                </View>
                <Pressable style={styles.saveBtn} onPress={saveSms}>
                  <Text style={styles.saveText}>SMS Ayarlarını Kaydet</Text>
                </Pressable>

                <View style={styles.waCard}>
                  <Text style={styles.lbl}>TEST SMS GÖNDER</Text>
                  <View style={{ flexDirection: 'row', gap: 8 }}>
                    <TextInput
                      style={[styles.input, { flex: 1 }]}
                      value={testSmsPhone}
                      onChangeText={setTestSmsPhone}
                      placeholder="05XX XXX XX XX"
                      placeholderTextColor={COLORS.dim}
                      keyboardType="phone-pad"
                    />
                    <Pressable
                      style={[styles.saveBtn, { paddingHorizontal: 14, marginTop: 0 }]}
                      onPress={async () => {
                        if (!testSmsPhone.trim()) return;
                        const r = await api.sendSms(testSmsPhone, 'Alpsoft SMS Test Mesajıdır.');
                        Alert.alert(r.ok ? 'Başarılı' : 'Hata', r.ok ? 'Test SMS gönderildi.' : r.error);
                      }}
                    >
                      <Text style={styles.saveText}>Gönder</Text>
                    </Pressable>
                  </View>
                </View>
              </>
            )}

            {tab === 'whatsapp' && (
              <View style={{ gap: 12 }}>
                <View style={styles.waCard}>
                  <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                    <Text style={styles.waTitle}>
                      Durum: {waConnected ? 'BAĞLI ✅' : waGatewayConfigured ? 'BAĞLI DEĞİL ⚪' : 'AĞ GEÇİDİ AYARLANMADI ⚠️'}
                    </Text>
                    <Pressable style={styles.refreshMini} onPress={refreshWaStatus}>
                      <Ionicons name="refresh" size={16} color={COLORS.accent} />
                    </Pressable>
                  </View>
                  {!!waProfileName && <Text style={styles.lbl}>Profil: {waProfileName}</Text>}
                  {!!waPhone && <Text style={styles.lbl}>Bağlı Numara: {waPhone}</Text>}
                </View>

                {!waConnected ? (
                  <Pressable style={styles.saveBtn} onPress={connectWa}>
                    <Text style={styles.saveText}>QR Kod Oluştur &amp; Bağlan</Text>
                  </Pressable>
                ) : (
                  <>
                    <View style={styles.waCard}>
                      <Text style={styles.lbl}>WhatsApp Test Telefonu</Text>
                      <View style={{ flexDirection: 'row', gap: 8 }}>
                        <TextInput
                          style={[styles.input, { flex: 1 }]}
                          value={waTestPhone}
                          onChangeText={setWaTestPhone}
                          placeholder="05XX XXX XX XX"
                          placeholderTextColor={COLORS.dim}
                          keyboardType="phone-pad"
                        />
                        <Pressable
                          style={[styles.saveBtn, { paddingHorizontal: 14, marginTop: 0 }]}
                          onPress={async () => {
                            if (!waTestPhone.trim()) return;
                            const r = await api.sendWhatsAppTest(waTestPhone);
                            Alert.alert(r.ok ? 'Başarılı' : 'Hata', r.ok ? 'Test mesajı gönderildi.' : r.error);
                          }}
                        >
                          <Text style={styles.saveText}>Test Gönder</Text>
                        </Pressable>
                      </View>
                    </View>

                    <Pressable style={[styles.saveBtn, { backgroundColor: COLORS.danger }]} onPress={disconnectWa}>
                      <Text style={[styles.saveText, { color: '#FFF' }]}>Bağlantıyı Kes</Text>
                    </Pressable>
                  </>
                )}

                {!!waQr && (
                  <View style={{ alignItems: 'center', gap: 8, marginTop: 10 }}>
                    <Image source={{ uri: waQr.startsWith('data:') ? waQr : `data:image/png;base64,${waQr}` }} style={{ width: 220, height: 220, borderRadius: 12, backgroundColor: '#FFF' }} />
                    {!!waPairing && <Text style={styles.title}>Eşleştirme Kodu: {waPairing}</Text>}
                    <Text style={{ color: COLORS.muted, fontSize: 11 }}>
                      Bağlantı durumu 3 saniyede bir otomatik kontrol ediliyor...
                    </Text>
                  </View>
                )}
              </View>
            )}
          </ScrollView>
        )}

        {/* Mail Kurulum Yardımı (PageMailKurulumYardim) */}
        <Modal visible={mailHelpOpen} transparent animationType="fade" onRequestClose={() => setMailHelpOpen(false)}>
          <Pressable style={styles.modalBackdrop} onPress={() => setMailHelpOpen(false)}>
            <Pressable style={styles.modalCard} onPress={() => {}}>
              <Text style={styles.title}>📧 Mail &amp; SMTP Kurulum Rehberi</Text>
              <Text style={{ color: COLORS.text, fontSize: 12.5, lineHeight: 19 }}>
                • <Text style={{ fontWeight: '900' }}>Gmail SMTP:</Text> Sunucu: smtp.gmail.com · Port: 587 (TLS). Google Hesap Güvenliği → 2 Adımlı Doğrulama → Uygulama Şifreleri menüsünden 16 haneli şifre oluşturun.{'\n\n'}
                • <Text style={{ fontWeight: '900' }}>Outlook / Office 365:</Text> Sunucu: smtp.office365.com · Port: 587 (STARTTLS).{'\n\n'}
                • <Text style={{ fontWeight: '900' }}>Kurumsal Alan Adı:</Text> Hosting panelinizdeki mail.alanadiniz.com (Port 587 veya 465 SSL) bilgilerini kullanın.
              </Text>
              <Pressable style={styles.saveBtn} onPress={() => setMailHelpOpen(false)}>
                <Text style={styles.saveText}>Anladım</Text>
              </Pressable>
            </Pressable>
          </Pressable>
        </Modal>
      </KeyboardAvoidingView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 },
  header: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 18, paddingBottom: 12, borderBottomWidth: 1, borderColor: COLORS.border },
  title: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  tabs: { flexDirection: 'row', gap: 6, paddingHorizontal: 16, paddingTop: 12 },
  tabPill: { flex: 1, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingVertical: 8, alignItems: 'center' },
  tabPillActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tabText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '800' },
  body: { padding: 16, gap: 10, paddingBottom: 40 },
  lbl: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  langBtn: { flex: 1, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingVertical: 7, alignItems: 'center' },
  provChip: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingHorizontal: 12, paddingVertical: 8 },
  input: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, paddingHorizontal: 12, height: 44, color: COLORS.text, fontSize: 13.5 },
  switchRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', backgroundColor: COLORS.surface, borderRadius: RADIUS.md, padding: 12, borderWidth: 1, borderColor: COLORS.border },
  saveBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, height: 48, alignItems: 'center', justifyContent: 'center', marginTop: 6 },
  saveText: { color: COLORS.bg, fontWeight: '900', fontSize: 14.5 },
  secBtn: { backgroundColor: COLORS.successSoft, borderRadius: RADIUS.md, height: 44, alignItems: 'center', justifyContent: 'center' },
  secText: { color: COLORS.success, fontWeight: '800', fontSize: 13 },
  waCard: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.lg, padding: 14, gap: 6 },
  waTitle: { color: COLORS.text, fontWeight: '900', fontSize: 14.5 },
  refreshMini: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.pill, padding: 6 },
  modalBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.75)', justifyContent: 'center', padding: 20 },
  modalCard: { backgroundColor: COLORS.surface, borderRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 16, gap: 10 },
});

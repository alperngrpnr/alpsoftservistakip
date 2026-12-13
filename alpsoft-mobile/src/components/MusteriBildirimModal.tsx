import React, { useEffect, useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  KeyboardAvoidingView,
  Linking,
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
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { KayitliCihazDto } from '../types/api';
import { openWhatsApp } from '../utils/deviceUtils';

export type BildirimTemplateType =
  | 'Kabul'
  | 'FiyatOnay'
  | 'Tamamlandi'
  | 'TeslimEdildi'
  | 'Ozel';

interface MusteriBildirimModalProps {
  visible: boolean;
  servis: KayitliCihazDto | null;
  initialTemplate?: BildirimTemplateType;
  onClose: () => void;
  onFiyatOnaySent?: (yeniFiyat: string) => void;
}

const TEMPLATES: { key: BildirimTemplateType; label: string; icon: string }[] = [
  { key: 'Kabul', label: 'Cihaz Kabul', icon: '📥' },
  { key: 'FiyatOnay', label: 'Fiyat Onayı', icon: '💰' },
  { key: 'Tamamlandi', label: 'Tamir Hazır', icon: '✅' },
  { key: 'TeslimEdildi', label: 'Teslim Edildi', icon: '🤝' },
  { key: 'Ozel', label: 'Serbest Not', icon: '📝' },
];

export function MusteriBildirimModal({
  visible,
  servis,
  initialTemplate,
  onClose,
  onFiyatOnaySent,
}: MusteriBildirimModalProps) {
  const { session } = useAuth();
  const [template, setTemplate] = useState<BildirimTemplateType>(initialTemplate || 'Kabul');
  const [fiyatTeklifi, setFiyatTeklifi] = useState('');
  const [mesaj, setMesaj] = useState('');
  const [durumBilgisi, setDurumBilgisi] = useState('');
  const [durumColor, setDurumColor] = useState<string>(COLORS.muted);
  const [busy, setBusy] = useState(false);

  const [firmaAdi, setFirmaAdi] = useState('');
  const [firmaTel, setFirmaTel] = useState('');
  const [googleReviewUrl, setGoogleReviewUrl] = useState('');

  useEffect(() => {
    if (!visible) return;
    setTemplate(initialTemplate || 'Kabul');
    setFiyatTeklifi(servis?.fiyatBilgisi || '');
    setDurumBilgisi('');
    setDurumColor(COLORS.muted);
    (async () => {
      const res = await api.getCompanySettings();
      if (res.ok && res.data) {
        const d = res.data as Record<string, unknown>;
        setFirmaAdi(String(d.companyName || d.CompanyName || session?.companyName || 'Alpsoft Teknik Servis'));
        setFirmaTel(String(d.phone || d.Phone || d.companyPhone || d.CompanyPhone || ''));
        setGoogleReviewUrl(String(d.googleMapsReviewUrl || d.GoogleMapsReviewUrl || d.googleReviewUrl || d.GoogleReviewUrl || ''));
      } else {
        setFirmaAdi(session?.companyName || 'Alpsoft Teknik Servis');
      }
    })();
  }, [visible, servis, initialTemplate, session?.companyName]);

  const srvNo = servis ? `SRV-${String(servis.id).padStart(6, '0')}` : '';

  const buildTemplateMessage = (t: BildirimTemplateType, priceOverride?: string) => {
    if (!servis) return '';
    const firma = firmaAdi.trim() || session?.companyName || 'Alpsoft Teknik Servis';
    const tel = firmaTel.trim() ? `\nİletişim: ${firmaTel.trim()}` : '';
    const musteri = servis.isimSoyisim?.trim() || 'Değerli Müşterimiz';
    const cihaz = `${servis.marka || ''} ${servis.model || ''}`.trim() || 'cihazınız';
    const srvTag = srvNo ? `(${srvNo}) ` : '';
    const takipLink = `https://alpsoftservistakip.com/takip/${srvNo}`;
    const takipBilgi = `\n📱 Canlı Takip: ${takipLink}`;
    const googleUrl = googleReviewUrl.trim();
    const googleYorum = googleUrl
      ? `\n\n⭐ Hizmetimizden memnun kaldıysanız Google'da bizi 5 yıldızla değerlendirerek destek olur musunuz? 👇\n${googleUrl}`
      : '';
    const tutarVal = (priceOverride ?? fiyatTeklifi ?? servis.fiyatBilgisi ?? '').trim();

    switch (t) {
      case 'Kabul':
        return `Sayın ${musteri}, ${cihaz} ${srvTag}servisimize kabul edilmiştir. Cihazınız sırasıyla inceleme ve test sürecine alınacaktır.${takipBilgi}\n${firma}${tel}`;
      case 'FiyatOnay': {
        const tutarStr = tutarVal ? `${tutarVal} ₺` : 'belirlenen tutar';
        const arizaStr = servis.arizaAciklamasi ? `Arıza: ${servis.arizaAciklamasi}\n` : '';
        const onayLink = `https://alpsoftservistakip.com/takip/onay/${srvNo}`;
        return `Sayın ${musteri}, ${cihaz} ${srvTag}cihazınızın incelemesi tamamlanmıştır.\n${arizaStr}Tahmini Onarım Bedeli: ${tutarStr}\nİşleme devam edilmesi için aşağıdaki bağlantıdan onayınızı rica ederiz.\n✅ Fiyat Onayı Verme Ekranı: ${onayLink}\n${firma}${tel}`;
      }
      case 'Tamamlandi': {
        const tutarBilgi = tutarVal ? `\nÖdenecek Tutar: ${tutarVal} ₺` : '';
        const islemBilgi = servis.yapilanIslem ? `\nYapılan İşlem: ${servis.yapilanIslem}` : '';
        return `Sayın ${musteri}, ${cihaz} ${srvTag}cihazınızın tamir ve test işlemleri başarıyla tamamlanmıştır!${islemBilgi} Cihazınızı servisimizden teslim alabilirsiniz.${tutarBilgi}${takipBilgi}${googleYorum}\n${firma}${tel}`;
      }
      case 'TeslimEdildi':
        return `Sayın ${musteri}, ${cihaz} ${srvTag}cihazınız tarafınıza teslim edilmiştir. ${firma} olarak bizi tercih ettiğiniz için teşekkür eder, sağlıklı günler dileriz.${googleYorum}\n${firma}${tel}`;
      case 'Ozel':
      default:
        return `Sayın ${musteri}, ${cihaz} cihazınız hakkında bilgilendirme: ${takipBilgi}${googleYorum}\n\n${firma}${tel}`;
    }
  };

  useEffect(() => {
    if (!visible || !servis) return;
    setMesaj(buildTemplateMessage(template));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [template, visible, servis?.id, firmaAdi, firmaTel, googleReviewUrl]);

  const charStats = useMemo(() => {
    const len = mesaj.length;
    const smsCount = len > 160 ? Math.ceil(len / 153) : 1;
    return `${len} Karakter | ${smsCount} SMS`;
  }, [mesaj]);

  if (!servis) return null;

  const ensureFiyatOnaySaved = async () => {
    const isFiyatOnay =
      template === 'FiyatOnay' || mesaj.toLowerCase().includes('/takip/onay/');
    if (!isFiyatOnay) return;
    const cleanFiyat = fiyatTeklifi.trim();
    if (servis.id > 0) {
      await api.fiyatOnayBekliyor(servis.id, cleanFiyat);
      onFiyatOnaySent?.(cleanFiyat);
    }
  };

  const handleAddGoogleReview = () => {
    const url = googleReviewUrl.trim();
    if (!url) {
      Alert.alert(
        'Google Yorum Linki Yok',
        'Ayarlar > Google Haritalar Değerlendirme Bağlantısı alanına linkinizi kaydedin.'
      );
      return;
    }
    if (mesaj.toLowerCase().includes(url.toLowerCase())) {
      setDurumBilgisi('⭐ Google yorum linki mesajın içinde zaten mevcut.');
      setDurumColor(COLORS.accent);
      return;
    }
    const ek = `\n\n⭐ Hizmetimizden memnun kaldıysanız Google'da bizi 5 yıldızla değerlendirerek destek olur musunuz? 👇\n${url}`;
    setMesaj((prev) => prev.trimEnd() + ek);
    setDurumBilgisi('⭐ Google değerlendirme linki mesaja eklendi!');
    setDurumColor(COLORS.success);
  };

  const handleCopyShare = async () => {
    if (!mesaj.trim()) return;
    await ensureFiyatOnaySaved();
    await Share.share({ message: mesaj });
    setDurumBilgisi('📋 Mesaj metni paylaşıma açıldı / kopyalandı!');
    setDurumColor(COLORS.info);
  };

  const handleSendWhatsApp = async () => {
    if (!servis.cepTelefonu?.trim()) {
      Alert.alert('Eksik Bilgi', 'Müşterinin telefon numarası bulunamadı!');
      return;
    }
    setBusy(true);
    await ensureFiyatOnaySaved();
    setBusy(false);
    openWhatsApp(servis.cepTelefonu, mesaj);
    setDurumBilgisi('🟢 WhatsApp başlatıldı. Mesaj hazır olarak açıldı.');
    setDurumColor(COLORS.success);
  };

  const handleSendSms = async () => {
    if (!servis.cepTelefonu?.trim()) {
      Alert.alert('Eksik Bilgi', 'Müşterinin telefon numarası bulunamadı!');
      return;
    }
    setBusy(true);
    setDurumBilgisi('⏳ SMS gönderiliyor, lütfen bekleyin...');
    setDurumColor(COLORS.accent);
    await ensureFiyatOnaySaved();
    const res = await api.sendSms(servis.cepTelefonu, mesaj);
    setBusy(false);
    if (res.ok) {
      setDurumBilgisi('✅ SMS başarıyla gönderildi!');
      setDurumColor(COLORS.success);
      Alert.alert('Başarılı', 'SMS başarıyla gönderildi!');
    } else {
      setDurumBilgisi(`❌ ${res.error || 'SMS gönderilemedi.'}`);
      setDurumColor(COLORS.danger);
      Alert.alert('SMS Gönderim Uyarısı', res.error || 'SMS gönderilemedi.');
    }
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <KeyboardAvoidingView
        style={{ flex: 1, backgroundColor: COLORS.bg }}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <View style={styles.header}>
          <View>
            <Text style={styles.title}>Müşteri Bildirim Merkezi</Text>
            <Text style={styles.subTitle}>
              {srvNo} · {servis.isimSoyisim} ({servis.cepTelefonu})
            </Text>
          </View>
          <Pressable onPress={onClose} style={styles.closeBtn}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>

        <ScrollView contentContainerStyle={styles.body} keyboardShouldPersistTaps="handled">
          <Text style={styles.section}>HAZIR ŞABLONLAR</Text>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
            {TEMPLATES.map((t) => {
              const active = template === t.key;
              return (
                <Pressable
                  key={t.key}
                  style={[styles.tplChip, active && styles.tplChipActive]}
                  onPress={() => setTemplate(t.key)}
                >
                  <Text style={[styles.tplText, active && { color: COLORS.bg }]}>
                    {t.icon} {t.label}
                  </Text>
                </Pressable>
              );
            })}
          </ScrollView>

          {template === 'FiyatOnay' && (
            <View style={styles.fiyatCard}>
              <Text style={styles.fiyatLabel}>💰 Tahmini Onarım Bedeli (₺)</Text>
              <TextInput
                style={styles.fiyatInput}
                value={fiyatTeklifi}
                onChangeText={(txt) => {
                  setFiyatTeklifi(txt);
                  setMesaj(buildTemplateMessage('FiyatOnay', txt));
                }}
                keyboardType="decimal-pad"
                placeholder="Örn: 1500"
                placeholderTextColor={COLORS.dim}
              />
              <Text style={styles.fiyatHint}>
                Gönderildiğinde servis durumu otomatik &quot;Fiyat Onayı Bekliyor&quot; olarak güncellenir.
              </Text>
            </View>
          )}

          <View style={styles.msgHeaderRow}>
            <Text style={styles.section}>MESAJ METNİ</Text>
            <Pressable style={styles.reviewBtn} onPress={handleAddGoogleReview}>
              <Text style={styles.reviewBtnText}>⭐ Yorum Linki Ekle</Text>
            </Pressable>
          </View>

          <TextInput
            style={styles.msgInput}
            value={mesaj}
            onChangeText={setMesaj}
            multiline
            textAlignVertical="top"
            placeholder="Bildirim mesajını yazın..."
            placeholderTextColor={COLORS.dim}
          />

          <View style={styles.counterRow}>
            <Text style={styles.counterText}>{charStats}</Text>
            {!!durumBilgisi && (
              <Text style={[styles.statusNote, { color: durumColor }]}>{durumBilgisi}</Text>
            )}
          </View>

          <View style={styles.actionsCol}>
            <View style={{ flexDirection: 'row', gap: 10 }}>
              <Pressable
                style={[styles.actBtn, { backgroundColor: COLORS.surface2, borderColor: COLORS.border, borderWidth: 1 }]}
                onPress={handleCopyShare}
                disabled={busy}
              >
                <Ionicons name="copy-outline" size={18} color={COLORS.info} />
                <Text style={[styles.actText, { color: COLORS.info }]}>Kopyala / Paylaş</Text>
              </Pressable>
              <Pressable
                style={[styles.actBtn, { backgroundColor: '#1E3A8A' }]}
                onPress={handleSendSms}
                disabled={busy}
              >
                {busy ? (
                  <ActivityIndicator color={COLORS.text} size="small" />
                ) : (
                  <>
                    <Ionicons name="chatbox-ellipses-outline" size={18} color="#FFFFFF" />
                    <Text style={[styles.actText, { color: '#FFFFFF' }]}>SMS GÖNDER</Text>
                  </>
                )}
              </Pressable>
            </View>

            <Pressable
              style={[styles.waBtn, busy && { opacity: 0.7 }]}
              onPress={handleSendWhatsApp}
              disabled={busy}
            >
              <Ionicons name="logo-whatsapp" size={20} color="#FFFFFF" />
              <Text style={styles.waBtnText}>WHATSAPP İLE GÖNDER</Text>
            </Pressable>
          </View>
        </ScrollView>
      </KeyboardAvoidingView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  header: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingHorizontal: 18,
    paddingTop: 52,
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderColor: COLORS.border,
  },
  title: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  subTitle: { color: COLORS.muted, fontSize: 12, marginTop: 2 },
  closeBtn: { padding: 4 },
  body: { padding: 16, gap: 12, paddingBottom: 36 },
  section: { color: COLORS.accent, fontSize: 11, fontWeight: '800', letterSpacing: 1 },
  tplChip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 14,
    paddingVertical: 9,
  },
  tplChipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tplText: { color: COLORS.text, fontWeight: '800', fontSize: 12.5 },
  fiyatCard: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.accent,
    borderRadius: RADIUS.lg,
    padding: 12,
    gap: 6,
  },
  fiyatLabel: { color: COLORS.accent, fontWeight: '800', fontSize: 12.5 },
  fiyatInput: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
    color: COLORS.text,
    fontSize: 16,
    fontWeight: '800',
  },
  fiyatHint: { color: COLORS.muted, fontSize: 11 },
  msgHeaderRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginTop: 4 },
  reviewBtn: {
    backgroundColor: COLORS.accentSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderWidth: 1,
    borderColor: COLORS.accent,
  },
  reviewBtnText: { color: COLORS.accent, fontWeight: '800', fontSize: 11.5 },
  msgInput: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 14,
    minHeight: 190,
    color: COLORS.text,
    fontSize: 13.5,
    lineHeight: 20,
  },
  counterRow: { gap: 4 },
  counterText: { color: COLORS.muted, fontSize: 11.5, fontWeight: '700' },
  statusNote: { fontSize: 12, fontWeight: '700' },
  actionsCol: { gap: 10, marginTop: 6 },
  actBtn: {
    flex: 1,
    height: 48,
    borderRadius: RADIUS.md,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  actText: { fontWeight: '800', fontSize: 13 },
  waBtn: {
    height: 52,
    borderRadius: RADIUS.md,
    backgroundColor: '#16A34A',
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  waBtnText: { color: '#FFFFFF', fontWeight: '900', fontSize: 14 },
});

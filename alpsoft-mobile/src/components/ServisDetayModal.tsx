import React, { useEffect, useState } from 'react';
import {
  Alert,
  Linking,
  Modal,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { KayitliCihazDto } from '../types/api';
import { FisEtiketModal } from './FisEtiketModal';
import { MusteriBildirimModal } from './MusteriBildirimModal';
import { ServisFotoModal } from './ServisFotoModal';
import { openPhoneDialer } from '../utils/deviceUtils';

const STATUS_OPTIONS = [
  'Kabul Edildi',
  'Bekliyor',
  'İşlemde',
  'Parça Bekliyor',
  'Fiyat Teklifi Verildi',
  'Fiyat Onayı Bekliyor',
  'Onaylandı - Tamir Aşamasında',
  'Onaylanmadı - İade Edilecek',
  "Dış Servis'te",
  'Tamamlandı',
  'Teslim Edildi',
  'İade Edildi',
];

interface ServisDetayModalProps {
  servis: KayitliCihazDto | null;
  onClose: () => void;
  onEdit: (servis: KayitliCihazDto) => void;
  onUpdated: () => void;
}

export function ServisDetayModal({
  servis,
  onClose,
  onEdit,
  onUpdated,
}: ServisDetayModalProps) {
  const [busy, setBusy] = useState(false);
  const [detay, setDetay] = useState<KayitliCihazDto | null>(servis);
  const [bildirimOpen, setBildirimOpen] = useState(false);
  const [fisMode, setFisMode] = useState<'fis' | 'etiket' | null>(null);
  const [fotoOpen, setFotoOpen] = useState(false);

  useEffect(() => {
    setDetay(servis);
    if (!servis) return;
    let alive = true;
    (async () => {
      const res = await api.getServisDetay(servis.id);
      if (alive && res.ok && res.data) {
        setDetay({ ...servis, ...res.data });
      }
    })();
    return () => {
      alive = false;
    };
  }, [servis]);

  if (!servis) return null;
  const active = detay || servis;
  const srvNo = `SRV-${String(active.id).padStart(6, '0')}`;

  const handleStatus = async (status: string) => {
    setBusy(true);
    const res = await api.updateServisDurumu(active.id, status);
    setBusy(false);
    if (res.ok) {
      onUpdated();
      onClose();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const handleDelete = () => {
    Alert.alert('Servisi Sil', `${srvNo} kaydı silinsin mi?`, [
      { text: 'İptal', style: 'cancel' },
      {
        text: 'Sil',
        style: 'destructive',
        onPress: async () => {
          const res = await api.deleteServis(active.id);
          if (res.ok) {
            onUpdated();
            onClose();
          } else {
            Alert.alert('Hata', res.error);
          }
        },
      },
    ]);
  };

  const formattedTarih = active.kayitTarihi
    ? new Date(active.kayitTarihi).toLocaleString('tr-TR', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      })
    : '-';

  const formattedVade =
    active.sonOdemeTarihi && new Date(active.sonOdemeTarihi).getFullYear() > 2000
      ? new Date(active.sonOdemeTarihi).toLocaleDateString('tr-TR')
      : '';

  return (
    <Modal visible={Boolean(servis)} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <View>
            <Text style={styles.title}>{srvNo}</Text>
            <Text style={styles.subHeader}>
              {formattedTarih}
              {active.branchName ? ` · ${active.branchName}` : ''}
            </Text>
          </View>
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12 }}>
            <Pressable
              onPress={() => {
                const target = active;
                onClose();
                onEdit(target);
              }}
            >
              <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 13 }}>
                Düzenle
              </Text>
            </Pressable>
            <Pressable onPress={onClose}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
        </View>

        <ScrollView contentContainerStyle={styles.body}>
          <View style={styles.card}>
            <Text style={styles.customer}>{active.isimSoyisim}</Text>
            <Text style={styles.sub}>{active.cepTelefonu}</Text>
            {!!active.bayiAdi && (
              <Text style={styles.sub}>Bayi / Kurum: {active.bayiAdi}</Text>
            )}
            <Text style={styles.sub}>
              {active.marka} {active.model} ({active.cihazTuru})
            </Text>

            <View style={styles.actionRow}>
              <Pressable
                style={[styles.actBtn, { backgroundColor: COLORS.infoSoft }]}
                onPress={() => openPhoneDialer(active.cepTelefonu)}
              >
                <Ionicons name="call" size={16} color={COLORS.info} />
                <Text style={[styles.actText, { color: COLORS.info }]}>Ara</Text>
              </Pressable>
              <Pressable
                style={[styles.actBtn, { backgroundColor: COLORS.successSoft }]}
                onPress={() => setBildirimOpen(true)}
              >
                <Ionicons name="logo-whatsapp" size={16} color={COLORS.success} />
                <Text style={[styles.actText, { color: COLORS.success }]}>
                  Bildir
                </Text>
              </Pressable>
              <Pressable
                style={[styles.actBtn, { backgroundColor: COLORS.accentSoft }]}
                onPress={() => setFisMode('fis')}
              >
                <Ionicons name="receipt-outline" size={16} color={COLORS.accent} />
                <Text style={[styles.actText, { color: COLORS.accent }]}>
                  Fiş
                </Text>
              </Pressable>
            </View>

            <View style={[styles.actionRow, { marginTop: 6 }]}>
              <Pressable
                style={[styles.actBtn, { backgroundColor: COLORS.surface2 }]}
                onPress={() => setFisMode('etiket')}
              >
                <Ionicons name="pricetag-outline" size={16} color={COLORS.text} />
                <Text style={[styles.actText, { color: COLORS.text }]}>Etiket</Text>
              </Pressable>
              <Pressable
                style={[styles.actBtn, { backgroundColor: COLORS.surface2 }]}
                onPress={() => setFotoOpen(true)}
              >
                <Ionicons name="camera-outline" size={16} color={COLORS.accent} />
                <Text style={[styles.actText, { color: COLORS.accent }]}>Fotoğraf</Text>
              </Pressable>
            </View>
          </View>

          <View style={styles.card}>
            <InfoLine label="Giriş Tarihi" value={formattedTarih} />
            {!!active.branchName && <InfoLine label="Şube" value={active.branchName} />}
            {!!active.bayiAdi && <InfoLine label="Bayi Adı" value={active.bayiAdi} />}
            {!!active.imei && <InfoLine label="IMEI / Seri No" value={active.imei} />}
            {!!active.ePosta && <InfoLine label="E-Posta" value={active.ePosta} />}
            {!!active.adres && <InfoLine label="Adres" value={active.adres} />}
            <InfoLine label="Durum" value={active.servisDurumu} />
            <InfoLine label="Arıza" value={active.arizaAciklamasi || '-'} />
            <InfoLine label="Yapılan İşlem" value={active.yapilanIslem || '-'} />
            {!!active.ekBilgiler && (
              <InfoLine label="Ek Notlar / Şifre" value={active.ekBilgiler} />
            )}
            <InfoLine label="Teknisyen" value={active.servisTeknisyen || '-'} />
            <InfoLine
              label="Ücret / Ödeme"
              value={`${active.fiyatBilgisi || '0'} ₺ (${active.odemeTuru || '-'})`}
            />
            {!!active.odenenTutar && active.odenenTutar > 0 && (
              <InfoLine
                label="Peşin Alınan"
                value={`${active.odenenTutar.toFixed(2)} ₺ (${active.pesinOdemeYontemi || 'Nakit'})`}
              />
            )}
            {!!formattedVade && <InfoLine label="Vade Tarihi" value={formattedVade} />}
            {!!active.parcalar && active.parcalar.length > 0 && (
              <View style={{ marginTop: 4 }}>
                <Text style={{ color: COLORS.muted, fontSize: 11, fontWeight: '700', marginBottom: 4 }}>
                  Kullanılan Parçalar
                </Text>
                {active.parcalar.map((p, idx) => (
                  <Text key={idx} style={{ color: COLORS.textSecondary, fontSize: 12.5 }}>
                    • {p.parcaAdi} ({p.adet} x ${p.birimFiyati.toFixed(2)}) — {p.toptanciAdi}
                  </Text>
                ))}
              </View>
            )}
          </View>

          <Text style={styles.section}>DURUM GÜNCELLE</Text>
          <View style={styles.statusGrid}>
            {STATUS_OPTIONS.map((st) => {
              const activeSt = st === active.servisDurumu;
              return (
                <Pressable
                  key={st}
                  disabled={busy}
                  style={[styles.stBtn, activeSt && styles.stBtnActive]}
                  onPress={() => handleStatus(st)}
                >
                  <Text
                    style={[
                      styles.stText,
                      activeSt && { color: COLORS.bg },
                    ]}
                    numberOfLines={2}
                  >
                    {st}
                  </Text>
                </Pressable>
              );
            })}
          </View>

          <Pressable style={styles.delBtn} onPress={handleDelete}>
            <Ionicons name="trash-outline" size={18} color={COLORS.danger} />
            <Text style={styles.delText}>Servis Kaydını Sil</Text>
          </Pressable>
        </ScrollView>

        <MusteriBildirimModal
          visible={bildirimOpen}
          servis={active}
          onClose={() => setBildirimOpen(false)}
          onFiyatOnaySent={() => {
            onUpdated();
          }}
        />

        <FisEtiketModal
          visible={fisMode !== null}
          mode={fisMode || 'fis'}
          servis={active}
          onClose={() => setFisMode(null)}
        />

        <ServisFotoModal
          visible={fotoOpen}
          servisId={active.id}
          onClose={() => setFotoOpen(false)}
        />
      </View>
    </Modal>
  );
}

function InfoLine({ label, value }: { label: string; value: string }) {
  return (
    <View style={{ marginBottom: 8 }}>
      <Text style={{ color: COLORS.muted, fontSize: 11, fontWeight: '700' }}>
        {label}
      </Text>
      <Text style={{ color: COLORS.text, fontSize: 13.5, fontWeight: '600' }}>
        {value}
      </Text>
    </View>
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
  subHeader: { color: COLORS.muted, fontSize: 11, marginTop: 2 },
  body: { padding: 16, gap: 12, paddingBottom: 42 },
  card: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 15,
    gap: 4,
  },
  customer: { color: COLORS.text, fontSize: 18, fontWeight: '900' },
  sub: { color: COLORS.muted, fontSize: 13 },
  actionRow: { flexDirection: 'row', gap: 8, marginTop: 10 },
  actBtn: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 6,
    borderRadius: RADIUS.md,
    paddingVertical: 10,
  },
  actText: { fontWeight: '800', fontSize: 12.5 },
  section: { color: COLORS.accent, fontSize: 11, fontWeight: '800', letterSpacing: 1 },
  statusGrid: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  stBtn: {
    width: '48.5%',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingVertical: 11,
    paddingHorizontal: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  stBtnActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  stText: { color: COLORS.text, fontWeight: '700', fontSize: 12, textAlign: 'center' },
  delBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    borderWidth: 1,
    borderColor: COLORS.dangerSoft,
    borderRadius: RADIUS.md,
    paddingVertical: 13,
    marginTop: 10,
  },
  delText: { color: COLORS.danger, fontWeight: '800', fontSize: 14 },
});

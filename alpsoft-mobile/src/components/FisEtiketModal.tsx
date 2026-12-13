import React, { useMemo, useState } from 'react';
import {
  Modal,
  Pressable,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import { COLORS, RADIUS } from '../theme/obsidian';
import { KayitliCihazDto } from '../types/api';
import { escapeHtml, sharePdfFromHtml } from '../utils/deviceUtils';

interface FisEtiketModalProps {
  visible: boolean;
  mode: 'fis' | 'etiket';
  servis: KayitliCihazDto | null;
  onClose: () => void;
}

const LABEL_SIZES = ['50x30 mm', '40x25 mm', '60x40 mm', '80x50 mm'] as const;
const ZOOMS = [1, 1.25, 1.5] as const;

export function FisEtiketModal({
  visible,
  mode: initialMode,
  servis,
  onClose,
}: FisEtiketModalProps) {
  const { session } = useAuth();
  const [mode, setMode] = useState<'fis' | 'etiket'>(initialMode);
  const [labelSize, setLabelSize] = useState<(typeof LABEL_SIZES)[number]>('50x30 mm');
  const [kopyaAdedi, setKopyaAdedi] = useState(1);
  const [zoom, setZoom] = useState<(typeof ZOOMS)[number]>(1);
  const [opts, setOpts] = useState({
    barkod: true,
    qr: true,
    sifre: true,
    ariza: true,
  });

  React.useEffect(() => {
    if (visible) setMode(initialMode);
  }, [visible, initialMode]);

  const barcodeBars = useMemo(() => {
    if (!servis) return [];
    const seed = `SRV${servis.id}`;
    const bars: number[] = [];
    for (let i = 0; i < 36; i++) {
      const ch = seed.charCodeAt(i % seed.length);
      bars.push(((ch + i * 7) % 3) + 1);
    }
    return bars;
  }, [servis]);

  if (!servis) return null;

  const srvNo = `SRV-${String(servis.id).padStart(6, '0')}`;
  const takipUrl = `https://alpsoftservistakip.com/takip/${srvNo}`;
  const tarihStr = servis.kayitTarihi
    ? new Date(servis.kayitTarihi).toLocaleString('tr-TR', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      })
    : new Date().toLocaleString('tr-TR');

  const handleShareFis = async () => {
    const lines = [
      `================================`,
      `${(session?.companyName || 'ALPSOFT TEKNİK SERVİS').toUpperCase()}`,
      `TEKNİK SERVİS KABUL FİŞİ`,
      `================================`,
      `Servis No   : ${srvNo}`,
      `Kayıt Tarihi: ${tarihStr}`,
      servis.branchName ? `Şube        : ${servis.branchName}` : '',
      `Müşteri     : ${servis.isimSoyisim}`,
      `Telefon     : ${servis.cepTelefonu}`,
      servis.bayiAdi ? `Bayi/Kurum  : ${servis.bayiAdi}` : '',
      servis.adres ? `Adres       : ${servis.adres}` : '',
      `--------------------------------`,
      `Cihaz       : ${servis.cihazTuru} - ${servis.marka} ${servis.model}`,
      servis.imei ? `IMEI/Seri   : ${servis.imei}` : '',
      `Arıza       : ${servis.arizaAciklamasi || '-'}`,
      servis.yapilanIslem ? `Yapılan İşl.: ${servis.yapilanIslem}` : '',
      servis.ekBilgiler ? `Ek Notlar   : ${servis.ekBilgiler}` : '',
      `Durum       : ${servis.servisDurumu}`,
      servis.servisTeknisyen ? `Teknisyen   : ${servis.servisTeknisyen}` : '',
      `Ücret       : ${servis.fiyatBilgisi || '0'} ₺ (${servis.odemeTuru || 'Nakit'})`,
      `--------------------------------`,
      `Canlı Takip : ${takipUrl}`,
      `================================`,
    ]
      .filter(Boolean)
      .join('\n');
    const html = `<html><body style="font-family:sans-serif;padding:24px;color:#0f172a">
      <div style="display:flex;justify-content:space-between;align-items:center;border-bottom:2px solid #0f172a;padding-bottom:10px">
        <div><h2 style="margin:0">${escapeHtml(session?.companyName || 'ALPSOFT TEKNİK SERVİS')}</h2><small>TEKNİK SERVİS KABUL & TESLİM FİŞİ</small></div>
        <div style="background:#0f172a;color:#ffd026;padding:6px 12px;border-radius:6px;font-weight:bold">${escapeHtml(srvNo)}</div>
      </div>
      <p><b>Kayıt Tarihi:</b> ${escapeHtml(tarihStr)}${servis.branchName ? ` · <b>Şube:</b> ${escapeHtml(servis.branchName)}` : ''}</p>
      <p><b>Müşteri:</b> ${escapeHtml(servis.isimSoyisim)} (${escapeHtml(servis.cepTelefonu)})${servis.bayiAdi ? ` · <b>Bayi:</b> ${escapeHtml(servis.bayiAdi)}` : ''}</p>
      <p><b>Cihaz:</b> ${escapeHtml(servis.cihazTuru)} - ${escapeHtml(servis.marka)} ${escapeHtml(servis.model)}${servis.imei ? ` · <b>IMEI:</b> ${escapeHtml(servis.imei)}` : ''}</p>
      <p><b>Arıza:</b> ${escapeHtml(servis.arizaAciklamasi || '-')}</p>
      ${servis.yapilanIslem ? `<p><b>Yapılan İşlem:</b> ${escapeHtml(servis.yapilanIslem)}</p>` : ''}
      <p><b>Durum:</b> ${escapeHtml(servis.servisDurumu)} · <b>Ücret:</b> ${escapeHtml(servis.fiyatBilgisi || '0')} ₺ (${escapeHtml(servis.odemeTuru || 'Nakit')})</p>
      <hr/><p><small>Canlı Takip: ${escapeHtml(takipUrl)}</small></p>
    </body></html>`;
    await sharePdfFromHtml(html, lines);
  };

  const handleShareEtiket = async () => {
    const lines = [
      `[ETİKET ${labelSize} x${kopyaAdedi} KOPYA]`,
      `${srvNo} | ${tarihStr}`,
      `${servis.isimSoyisim} (${servis.cepTelefonu})`,
      `${servis.marka} ${servis.model}${servis.imei ? ` · ${servis.imei}` : ''}`,
      opts.ariza ? `Arıza: ${servis.arizaAciklamasi || '-'}` : '',
      opts.sifre && servis.ekBilgiler ? `Not/Şifre: ${servis.ekBilgiler}` : '',
      opts.qr ? `Takip: ${takipUrl}` : '',
    ]
      .filter(Boolean)
      .join('\n');
    const html = `<html><body style="font-family:sans-serif;padding:16px;color:#0f172a">
      <div style="border:2px solid #0f172a;padding:12px;max-width:340px">
        <div style="display:flex;justify-content:space-between;font-weight:bold"><span>${escapeHtml(srvNo)}</span><span>${escapeHtml(labelSize)} (x${kopyaAdedi})</span></div>
        <div style="font-size:15px;font-weight:bold;margin-top:4px">${escapeHtml(servis.isimSoyisim)}</div>
        <div style="font-size:12px">${escapeHtml(servis.marka)} ${escapeHtml(servis.model)} · ${escapeHtml(servis.cepTelefonu)}</div>
        ${opts.ariza ? `<div style="font-size:11px;margin-top:4px">Arıza: ${escapeHtml(servis.arizaAciklamasi || '-')}</div>` : ''}
        ${opts.sifre && servis.ekBilgiler ? `<div style="font-size:11px">Not: ${escapeHtml(servis.ekBilgiler)}</div>` : ''}
      </div>
    </body></html>`;
    await sharePdfFromHtml(html, lines);
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>
            {mode === 'fis' ? `Servis Fişi · ${srvNo}` : `Termal Etiket · ${srvNo}`}
          </Text>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>

        <View style={styles.modeRow}>
          <Pressable
            style={[styles.modeBtn, mode === 'fis' && styles.modeBtnActive]}
            onPress={() => setMode('fis')}
          >
            <Text style={[styles.modeText, mode === 'fis' && { color: COLORS.bg }]}>
              🧾 Servis Fişi (A4/A5)
            </Text>
          </Pressable>
          <Pressable
            style={[styles.modeBtn, mode === 'etiket' && styles.modeBtnActive]}
            onPress={() => setMode('etiket')}
          >
            <Text style={[styles.modeText, mode === 'etiket' && { color: COLORS.bg }]}>
              🏷️ Termal Cihaz Etiketi
            </Text>
          </Pressable>
        </View>

        <ScrollView contentContainerStyle={styles.body}>
          {mode === 'fis' ? (
            <>
              <View style={styles.paperCard}>
                <View style={styles.paperTop}>
                  <View style={{ flex: 1 }}>
                    <Text style={styles.paperCompany}>
                      {session?.companyName || 'ALPSOFT TEKNİK SERVİS'}
                    </Text>
                    <Text style={styles.paperSub}>TEKNİK SERVİS KABUL & TESLİM FİŞİ</Text>
                  </View>
                  <View style={styles.srvBadge}>
                    <Text style={styles.srvBadgeText}>{srvNo}</Text>
                  </View>
                </View>

                <View style={styles.paperDivider} />

                <PaperRow label="Kayıt Tarihi" value={tarihStr} />
                {!!servis.branchName && <PaperRow label="Şube" value={servis.branchName} />}
                <PaperRow label="Müşteri" value={`${servis.isimSoyisim} (${servis.cepTelefonu})`} />
                {!!servis.bayiAdi && <PaperRow label="Bayi / Kurum" value={servis.bayiAdi} />}
                {!!servis.adres && <PaperRow label="Adres" value={servis.adres} />}

                <View style={styles.paperDivider} />

                <PaperRow
                  label="Cihaz"
                  value={`${servis.cihazTuru} · ${servis.marka} ${servis.model}`}
                />
                {!!servis.imei && <PaperRow label="IMEI / Seri" value={servis.imei} />}
                <PaperRow label="Arıza" value={servis.arizaAciklamasi || '-'} />
                {!!servis.yapilanIslem && (
                  <PaperRow label="Yapılan İşlem" value={servis.yapilanIslem} />
                )}
                {!!servis.ekBilgiler && (
                  <PaperRow label="Ek Notlar" value={servis.ekBilgiler} />
                )}

                <View style={styles.paperDivider} />

                <PaperRow label="Servis Durumu" value={servis.servisDurumu} />
                <PaperRow
                  label="Teknisyen"
                  value={servis.servisTeknisyen || 'Atanmadı'}
                />
                <PaperRow
                  label="Ücret / Ödeme"
                  value={`${servis.fiyatBilgisi || '0'} ₺ (${servis.odemeTuru || 'Nakit'})`}
                />

                <View style={styles.paperDivider} />

                {/* Code128 Görsel Barkod + Canlı Takip QR Bilgisi */}
                <View style={styles.barcodeBox}>
                  <View style={styles.barsRow}>
                    {barcodeBars.map((w, i) => (
                      <View
                        key={i}
                        style={{
                          width: w * 1.5,
                          height: 36,
                          backgroundColor: i % 2 === 0 ? '#0F172A' : 'transparent',
                        }}
                      />
                    ))}
                  </View>
                  <Text style={styles.barcodeText}>{srvNo}</Text>
                </View>

                <View style={styles.qrInfoBox}>
                  <Ionicons name="qr-code-outline" size={34} color="#0F172A" />
                  <View style={{ flex: 1 }}>
                    <Text style={styles.qrTitle}>Canlı Durum Takibi</Text>
                    <Text style={styles.qrUrl}>{takipUrl}</Text>
                  </View>
                </View>
              </View>

              <Pressable style={styles.primaryBtn} onPress={handleShareFis}>
                <Ionicons name="print-outline" size={20} color={COLORS.bg} />
                <Text style={styles.primaryBtnText}>Fişi Yazdır / Paylaş</Text>
              </Pressable>
            </>
          ) : (
            <>
              <View style={styles.controlsCard}>
                <Text style={styles.ctrlLabel}>Etiket Boyutu</Text>
                <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
                  {LABEL_SIZES.map((sz) => (
                    <Pressable
                      key={sz}
                      style={[styles.ctrlChip, labelSize === sz && styles.ctrlChipActive]}
                      onPress={() => setLabelSize(sz)}
                    >
                      <Text
                        style={[styles.ctrlChipText, labelSize === sz && { color: COLORS.bg }]}
                      >
                        {sz}
                      </Text>
                    </Pressable>
                  ))}
                </ScrollView>

                <View style={styles.rowBetween}>
                  <Text style={styles.ctrlLabel}>Kopya Adedi</Text>
                  <View style={styles.qtyRow}>
                    <Pressable
                      style={styles.qtyBtn}
                      onPress={() => setKopyaAdedi((k) => Math.max(1, k - 1))}
                    >
                      <Text style={styles.qtyBtnText}>-</Text>
                    </Pressable>
                    <Text style={styles.qtyVal}>{kopyaAdedi}</Text>
                    <Pressable
                      style={styles.qtyBtn}
                      onPress={() => setKopyaAdedi((k) => Math.min(20, k + 1))}
                    >
                      <Text style={styles.qtyBtnText}>+</Text>
                    </Pressable>
                  </View>
                </View>

                <View style={styles.rowBetween}>
                  <Text style={styles.ctrlLabel}>Önizleme Yakınlaştırma</Text>
                  <View style={{ flexDirection: 'row', gap: 6 }}>
                    {ZOOMS.map((z) => (
                      <Pressable
                        key={z}
                        style={[styles.ctrlChip, zoom === z && styles.ctrlChipActive]}
                        onPress={() => setZoom(z)}
                      >
                        <Text style={[styles.ctrlChipText, zoom === z && { color: COLORS.bg }]}>
                          %{Math.round(z * 100)}
                        </Text>
                      </Pressable>
                    ))}
                  </View>
                </View>

                <Text style={styles.ctrlLabel}>Etiket İçeriği</Text>
                <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8 }}>
                  {(
                    [
                      ['barkod', 'Barkod'],
                      ['qr', 'QR Kod'],
                      ['sifre', 'Cihaz Şifresi'],
                      ['ariza', 'Arıza Metni'],
                    ] as const
                  ).map(([k, lbl]) => {
                    const active = opts[k];
                    return (
                      <Pressable
                        key={k}
                        style={[styles.ctrlChip, active && styles.ctrlChipActive]}
                        onPress={() => setOpts((p) => ({ ...p, [k]: !p[k] }))}
                      >
                        <Text style={[styles.ctrlChipText, active && { color: COLORS.bg }]}>
                          {active ? '✓ ' : ''}
                          {lbl}
                        </Text>
                      </Pressable>
                    );
                  })}
                </View>
              </View>

              {/* Canlı Termal Etiket Önizleme */}
              <View style={styles.stickerWrap}>
                <View
                  style={[
                    styles.stickerCard,
                    { transform: [{ scale: zoom === 1 ? 1 : zoom === 1.25 ? 1.06 : 1.12 }] },
                  ]}
                >
                  <View style={styles.stickerTop}>
                    <Text style={styles.stickerSrv}>{srvNo}</Text>
                    <Text style={styles.stickerMeta}>{labelSize}</Text>
                  </View>
                  <Text style={styles.stickerName}>{servis.isimSoyisim}</Text>
                  <Text style={styles.stickerSub}>
                    {servis.marka} {servis.model} · {servis.cepTelefonu}
                  </Text>
                  {opts.ariza && (
                    <Text numberOfLines={2} style={styles.stickerDetail}>
                      Arıza: {servis.arizaAciklamasi || '-'}
                    </Text>
                  )}
                  {opts.sifre && !!servis.ekBilgiler && (
                    <Text numberOfLines={1} style={styles.stickerDetail}>
                      Not/Şifre: {servis.ekBilgiler}
                    </Text>
                  )}
                  <View style={styles.stickerFooter}>
                    {opts.barkod && (
                      <View style={styles.barsRow}>
                        {barcodeBars.slice(0, 24).map((w, i) => (
                          <View
                            key={i}
                            style={{
                              width: w * 1.2,
                              height: 22,
                              backgroundColor: i % 2 === 0 ? '#0F172A' : 'transparent',
                            }}
                          />
                        ))}
                      </View>
                    )}
                    {opts.qr && <Ionicons name="qr-code" size={26} color="#0F172A" />}
                  </View>
                </View>
              </View>

              <Pressable style={styles.primaryBtn} onPress={handleShareEtiket}>
                <Ionicons name="pricetag-outline" size={20} color={COLORS.bg} />
                <Text style={styles.primaryBtnText}>
                  Etiketi Yazdır / Paylaş ({kopyaAdedi} Kopya)
                </Text>
              </Pressable>
            </>
          )}
        </ScrollView>
      </View>
    </Modal>
  );
}

function PaperRow({ label, value }: { label: string; value: string }) {
  return (
    <View style={styles.paperRow}>
      <Text style={styles.paperLabel}>{label}:</Text>
      <Text style={styles.paperVal}>{value}</Text>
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
  title: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  modeRow: { flexDirection: 'row', gap: 8, paddingHorizontal: 16, paddingTop: 12 },
  modeBtn: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingVertical: 10,
    alignItems: 'center',
  },
  modeBtnActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  modeText: { color: COLORS.text, fontWeight: '800', fontSize: 12.5 },
  body: { padding: 16, gap: 14, paddingBottom: 40 },
  paperCard: {
    backgroundColor: '#F8FAFC',
    borderRadius: RADIUS.lg,
    padding: 16,
    gap: 6,
  },
  paperTop: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', gap: 8 },
  paperCompany: { color: '#0F172A', fontSize: 15, fontWeight: '900' },
  paperSub: { color: '#475569', fontSize: 10.5, fontWeight: '700' },
  srvBadge: {
    backgroundColor: '#0F172A',
    borderRadius: RADIUS.sm,
    paddingHorizontal: 10,
    paddingVertical: 5,
  },
  srvBadgeText: { color: '#FFD026', fontWeight: '900', fontSize: 12 },
  paperDivider: { height: 1, backgroundColor: '#CBD5E1', marginVertical: 4 },
  paperRow: { flexDirection: 'row', gap: 8 },
  paperLabel: { color: '#475569', fontSize: 12, fontWeight: '700', width: 96 },
  paperVal: { color: '#0F172A', fontSize: 12, fontWeight: '700', flex: 1 },
  barcodeBox: { alignItems: 'center', marginTop: 6, gap: 3 },
  barsRow: { flexDirection: 'row', alignItems: 'center' },
  barcodeText: { color: '#0F172A', fontSize: 11, fontWeight: '800', letterSpacing: 2 },
  qrInfoBox: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    backgroundColor: '#E2E8F0',
    borderRadius: RADIUS.md,
    padding: 10,
    marginTop: 6,
  },
  qrTitle: { color: '#0F172A', fontSize: 11.5, fontWeight: '800' },
  qrUrl: { color: '#334155', fontSize: 10.5 },
  primaryBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 50,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  primaryBtnText: { color: COLORS.bg, fontWeight: '900', fontSize: 14.5 },
  controlsCard: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 14,
    gap: 10,
  },
  ctrlLabel: { color: COLORS.accent, fontSize: 11.5, fontWeight: '800' },
  ctrlChip: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  ctrlChipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  ctrlChipText: { color: COLORS.text, fontSize: 12, fontWeight: '700' },
  rowBetween: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  qtyRow: { flexDirection: 'row', alignItems: 'center', gap: 10 },
  qtyBtn: {
    width: 32,
    height: 32,
    borderRadius: RADIUS.sm,
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  qtyBtnText: { color: COLORS.text, fontSize: 16, fontWeight: '900' },
  qtyVal: { color: COLORS.text, fontSize: 15, fontWeight: '900', minWidth: 22, textAlign: 'center' },
  stickerWrap: { alignItems: 'center', paddingVertical: 14 },
  stickerCard: {
    width: '92%',
    backgroundColor: '#FFFFFF',
    borderRadius: RADIUS.md,
    borderWidth: 2,
    borderColor: '#0F172A',
    padding: 12,
    gap: 4,
  },
  stickerTop: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  stickerSrv: { color: '#0F172A', fontWeight: '900', fontSize: 13 },
  stickerMeta: { color: '#64748B', fontWeight: '700', fontSize: 10.5 },
  stickerName: { color: '#0F172A', fontWeight: '800', fontSize: 13.5 },
  stickerSub: { color: '#334155', fontSize: 11.5, fontWeight: '600' },
  stickerDetail: { color: '#475569', fontSize: 11 },
  stickerFooter: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginTop: 6,
    paddingTop: 6,
    borderTopWidth: 1,
    borderColor: '#E2E8F0',
  },
});

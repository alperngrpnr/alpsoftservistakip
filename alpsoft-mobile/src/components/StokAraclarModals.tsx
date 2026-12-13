import React, { useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Modal,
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
import { CariListeDto, SatisKalem, StokUrunDto } from '../types/api';
import { escapeHtml, sharePdfFromHtml } from '../utils/deviceUtils';

export function ExcelStokAktarModal({
  visible,
  onClose,
  onImported,
}: {
  visible: boolean;
  onClose: () => void;
  onImported: () => void;
}) {
  const [csvText, setCsvText] = useState(
    'iPhone 13 OLED Ekran;8690001001;Ekran;Apple;5;45;85\nSamsung A54 Batarya;8690001002;Batarya;Samsung;10;12;25'
  );
  const [importing, setImporting] = useState(false);

  const parsedRows = useMemo(() => {
    return csvText
      .split(/\r?\n/)
      .map((l) => l.trim())
      .filter(Boolean)
      .map((line) => {
        const parts = line.includes(';') ? line.split(';') : line.split(',');
        return {
          urunAdi: (parts[0] || '').trim(),
          barkod: (parts[1] || '').trim(),
          kategori: (parts[2] || 'Genel').trim(),
          marka: (parts[3] || '').trim(),
          mevcutStok: parseInt((parts[4] || '0').trim(), 10) || 0,
          alisFiyati: parseFloat((parts[5] || '0').replace(',', '.')) || 0,
          satisFiyati: parseFloat((parts[6] || '0').replace(',', '.')) || 0,
        };
      })
      .filter((r) => r.urunAdi.length > 0);
  }, [csvText]);

  const handleImport = async () => {
    if (parsedRows.length === 0) {
      Alert.alert('Uyarı', 'Aktarılacak geçerli satır bulunamadı.');
      return;
    }
    setImporting(true);
    let okCount = 0;
    for (const row of parsedRows) {
      const r = await api.saveStokUrun(row);
      if (r.ok) okCount++;
    }
    setImporting(false);
    Alert.alert('Aktarım Tamamlandı', `${okCount} / ${parsedRows.length} ürün başarıyla eklendi.`);
    onImported();
    onClose();
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>Excel / CSV Toplu Ürün Aktarımı</Text>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>
        <ScrollView contentContainerStyle={styles.body}>
          <Text style={styles.hint}>
            Format: Ürün Adı;Barkod;Kategori;Marka;Stok;Alış($);Satış($)
          </Text>
          <TextInput
            style={[styles.input, { height: 180, paddingTop: 10 }]}
            value={csvText}
            onChangeText={setCsvText}
            multiline
            textAlignVertical="top"
          />
          <Text style={styles.sub}>Önizleme: {parsedRows.length} ürün satırı algılandı</Text>
          {parsedRows.slice(0, 8).map((r, i) => (
            <View key={i} style={styles.rowCard}>
              <Text style={styles.rowTitle}>{r.urunAdi}</Text>
              <Text style={styles.sub}>
                {r.barkod || '-'} · {r.kategori} · Stok: {r.mevcutStok} · Alış: ${r.alisFiyati} ·
                Satış: ${r.satisFiyati}
              </Text>
            </View>
          ))}
          <Pressable style={styles.primaryBtn} onPress={handleImport} disabled={importing}>
            {importing ? (
              <ActivityIndicator color={COLORS.bg} />
            ) : (
              <Text style={styles.primaryText}>Toplu Aktarımı Başlat ({parsedRows.length})</Text>
            )}
          </Pressable>
        </ScrollView>
      </View>
    </Modal>
  );
}

const TEMPLATES = ['Tanex TW-2024 (70x37mm)', 'Termal 50x30mm', 'Termal 40x25mm'] as const;

export function BarkodYazdirModal({
  visible,
  urunler,
  initialUrun,
  usdKur,
  onClose,
}: {
  visible: boolean;
  urunler: StokUrunDto[];
  initialUrun?: StokUrunDto | null;
  usdKur: number;
  onClose: () => void;
}) {
  const [template, setTemplate] = useState<(typeof TEMPLATES)[number]>(TEMPLATES[0]);
  const [startSlot, setStartSlot] = useState('1');
  const [offsetMm, setOffsetMm] = useState('0');
  const [queue, setQueue] = useState<{ urun: StokUrunDto; adet: number }[]>([]);

  React.useEffect(() => {
    if (!visible) return;
    if (initialUrun) setQueue([{ urun: initialUrun, adet: 1 }]);
    else if (urunler.length > 0) setQueue([{ urun: urunler[0], adet: 1 }]);
    else setQueue([]);
  }, [visible, initialUrun, urunler]);

  const handleShare = async () => {
    const lines = [
      `[BARKOD ETİKET MERKEZİ · ${template}]`,
      `Başlangıç Slotu: ${startSlot} · Kalibrasyon: ${offsetMm}mm`,
      `--------------------------------`,
      ...queue.map(
        (q) =>
          `${q.urun.urunAdi} x${q.adet} | Barkod: ${q.urun.barkod || q.urun.urunKodu || q.urun.urunID} | $${q.urun.satisFiyati.toFixed(2)} (${(q.urun.satisFiyati * usdKur).toFixed(0)} ₺)`
      ),
    ].join('\n');
    const html = `<html><body style="font-family:sans-serif;padding:20px;color:#0f172a">
      <h2>BARKOD ETİKET MERKEZİ · ${escapeHtml(template)}</h2>
      <p><b>Başlangıç Slotu:</b> ${escapeHtml(startSlot)} · <b>Kalibrasyon:</b> ${escapeHtml(offsetMm)}mm</p>
      <div style="display:flex;flex-wrap:wrap;gap:12px">
        ${queue
          .map(
            (q) => `<div style="border:1px solid #cbd5e1;border-radius:8px;padding:10px;min-width:200px">
              <b>${escapeHtml(q.urun.urunAdi)}</b> x${q.adet}<br/>
              <small>Barkod: ${escapeHtml(q.urun.barkod || q.urun.urunKodu || String(q.urun.urunID))}</small><br/>
              <strong>$${q.urun.satisFiyati.toFixed(2)} (${(q.urun.satisFiyati * usdKur).toFixed(0)} ₺)</strong>
            </div>`
          )
          .join('')}
      </div>
    </body></html>`;
    await sharePdfFromHtml(html, lines);
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>Toplu Barkod Etiketi Merkezi</Text>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>
        <ScrollView contentContainerStyle={styles.body}>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
            {TEMPLATES.map((t) => (
              <Pressable
                key={t}
                style={[styles.chip, template === t && styles.chipActive]}
                onPress={() => setTemplate(t)}
              >
                <Text style={[styles.chipText, template === t && { color: COLORS.bg }]}>{t}</Text>
              </Pressable>
            ))}
          </ScrollView>
          <View style={{ flexDirection: 'row', gap: 8 }}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={startSlot}
              onChangeText={setStartSlot}
              placeholder="Başlangıç Slotu (1-24)"
              placeholderTextColor={COLORS.dim}
              keyboardType="numeric"
            />
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={offsetMm}
              onChangeText={setOffsetMm}
              placeholder="Kalibrasyon (mm)"
              placeholderTextColor={COLORS.dim}
              keyboardType="numeric"
            />
          </View>

          <Text style={styles.sub}>Etiket Kuyruğu ({queue.length} ürün)</Text>
          {queue.map((q, i) => (
            <View key={q.urun.urunID} style={styles.labelPreview}>
              <Text style={{ color: '#0F172A', fontWeight: '900', fontSize: 13 }}>{q.urun.urunAdi}</Text>
              <Text style={{ color: '#334155', fontSize: 11 }}>
                Barkod: {q.urun.barkod || q.urun.urunKodu || q.urun.urunID} · ${(q.urun.satisFiyati).toFixed(2)} (
                {(q.urun.satisFiyati * usdKur).toFixed(0)} ₺)
              </Text>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8, marginTop: 4 }}>
                <Pressable
                  style={styles.qtyBtn}
                  onPress={() =>
                    setQueue((prev) =>
                      prev.map((x, idx) =>
                        idx === i ? { ...x, adet: Math.max(1, x.adet - 1) } : x
                      )
                    )
                  }
                >
                  <Text style={{ color: '#FFF', fontWeight: '900' }}>-</Text>
                </Pressable>
                <Text style={{ color: '#0F172A', fontWeight: '900' }}>{q.adet} Adet</Text>
                <Pressable
                  style={styles.qtyBtn}
                  onPress={() =>
                    setQueue((prev) =>
                      prev.map((x, idx) => (idx === i ? { ...x, adet: x.adet + 1 } : x))
                    )
                  }
                >
                  <Text style={{ color: '#FFF', fontWeight: '900' }}>+</Text>
                </Pressable>
                <Pressable
                  style={{ marginLeft: 'auto' }}
                  onPress={() => setQueue((prev) => prev.filter((_, idx) => idx !== i))}
                >
                  <Text style={{ color: '#EF4444', fontWeight: '800', fontSize: 12 }}>Çıkar</Text>
                </Pressable>
              </View>
            </View>
          ))}

          <Text style={styles.sub}>Kuyruğa Ürün Ekle</Text>
          {urunler.slice(0, 12).map((u) => (
            <Pressable
              key={u.urunID}
              style={styles.rowCard}
              onPress={() => {
                if (!queue.some((q) => q.urun.urunID === u.urunID)) {
                  setQueue((p) => [...p, { urun: u, adet: 1 }]);
                }
              }}
            >
              <Text style={styles.rowTitle}>+ {u.urunAdi}</Text>
            </Pressable>
          ))}

          <Pressable style={styles.primaryBtn} onPress={handleShare}>
            <Text style={styles.primaryText}>Etiketleri Yazdır / Paylaş</Text>
          </Pressable>
        </ScrollView>
      </View>
    </Modal>
  );
}

export function SatisFisiModal({
  visible,
  kalemler,
  usdKur,
  odemeTuru,
  cari,
  not,
  onClose,
}: {
  visible: boolean;
  kalemler: SatisKalem[];
  usdKur: number;
  odemeTuru: string;
  cari: CariListeDto | null;
  not: string;
  onClose: () => void;
}) {
  const { session } = useAuth();
  const toplamUsd = kalemler.reduce((s, k) => s + k.miktar * k.birimSatisFiyati, 0);
  const toplamTl = toplamUsd * usdKur;

  const handleShare = async () => {
    const lines = [
      `${(session?.companyName || 'ALPSOFT').toUpperCase()} — SATIŞ FİŞİ`,
      `Tarih: ${new Date().toLocaleString('tr-TR')}`,
      cari ? `Cari: ${cari.adSoyadUnvan} (${cari.telefon})` : 'Müşteri: Perakende',
      `Ödeme: ${odemeTuru}`,
      not ? `Not: ${not}` : '',
      `--------------------------------`,
      ...kalemler.map(
        (k) =>
          `${k.urunAdi} (${k.miktar} x $${k.birimSatisFiyati.toFixed(2)}) = $${(k.miktar * k.birimSatisFiyati).toFixed(2)}`
      ),
      `--------------------------------`,
      `TOPLAM: $${toplamUsd.toFixed(2)} (${toplamTl.toFixed(2)} ₺)`,
    ]
      .filter(Boolean)
      .join('\n');
    const html = `<html><body style="font-family:sans-serif;padding:20px;color:#0f172a">
      <h2>${escapeHtml(session?.companyName || 'ALPSOFT')} — SATIŞ FİŞİ</h2>
      <p><b>Tarih:</b> ${escapeHtml(new Date().toLocaleString('tr-TR'))}<br/>
      <b>Müşteri:</b> ${escapeHtml(cari ? `${cari.adSoyadUnvan} (${cari.telefon})` : 'Perakende')}<br/>
      <b>Ödeme:</b> ${escapeHtml(odemeTuru)}</p>
      <ul>${kalemler.map((k) => `<li>${escapeHtml(k.urunAdi)} (${k.miktar} x $${k.birimSatisFiyati.toFixed(2)}) = $${(k.miktar * k.birimSatisFiyati).toFixed(2)}</li>`).join('')}</ul>
      <h3>TOPLAM: $${toplamUsd.toFixed(2)} (${toplamTl.toFixed(2)} ₺)</h3>
    </body></html>`;
    await sharePdfFromHtml(html, lines);
  };

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onClose}>
      <View style={styles.modalBackdrop}>
        <View style={styles.paperModal}>
          <Text style={{ color: '#0F172A', fontWeight: '900', fontSize: 16 }}>
            {session?.companyName || 'ALPSOFT'} · SATIŞ FİŞİ
          </Text>
          <Text style={{ color: '#475569', fontSize: 11.5 }}>
            {cari ? `Cari: ${cari.adSoyadUnvan}` : 'Perakende Satış'} · {odemeTuru}
          </Text>
          {kalemler.map((k) => (
            <Text key={k.urunId} style={{ color: '#0F172A', fontSize: 12.5 }}>
              • {k.urunAdi} ({k.miktar} x ${k.birimSatisFiyati.toFixed(2)})
            </Text>
          ))}
          <Text style={{ color: '#0F172A', fontWeight: '900', fontSize: 15, marginTop: 6 }}>
            TOPLAM: ${toplamUsd.toFixed(2)} ({toplamTl.toFixed(2)} ₺)
          </Text>
          <View style={{ flexDirection: 'row', gap: 8, marginTop: 10 }}>
            <Pressable style={styles.cancelPaper} onPress={onClose}>
              <Text style={{ color: '#0F172A', fontWeight: '800' }}>Kapat</Text>
            </Pressable>
            <Pressable style={[styles.primaryBtn, { flex: 1.5 }]} onPress={handleShare}>
              <Text style={styles.primaryText}>Yazdır / Paylaş</Text>
            </Pressable>
          </View>
        </View>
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
  title: { color: COLORS.accent, fontSize: 17, fontWeight: '900' },
  body: { padding: 16, gap: 10, paddingBottom: 40 },
  hint: { color: COLORS.accent, fontSize: 11.5, fontWeight: '700' },
  sub: { color: COLORS.muted, fontSize: 12, fontWeight: '700' },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
    color: COLORS.text,
    fontSize: 13,
  },
  rowCard: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 10,
  },
  rowTitle: { color: COLORS.text, fontWeight: '800', fontSize: 13 },
  primaryBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 48,
    alignItems: 'center',
    justifyContent: 'center',
  },
  primaryText: { color: COLORS.bg, fontWeight: '900', fontSize: 14 },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontWeight: '700', fontSize: 11.5 },
  labelPreview: {
    backgroundColor: '#FFFFFF',
    borderRadius: RADIUS.md,
    borderWidth: 2,
    borderColor: '#0F172A',
    padding: 10,
    gap: 2,
  },
  qtyBtn: {
    backgroundColor: '#0F172A',
    width: 26,
    height: 26,
    borderRadius: 6,
    alignItems: 'center',
    justifyContent: 'center',
  },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.75)',
    justifyContent: 'center',
    padding: 20,
  },
  paperModal: {
    backgroundColor: '#FFFFFF',
    borderRadius: RADIUS.lg,
    padding: 16,
    gap: 6,
  },
  cancelPaper: {
    flex: 1,
    backgroundColor: '#E2E8F0',
    borderRadius: RADIUS.md,
    height: 48,
    alignItems: 'center',
    justifyContent: 'center',
  },
});

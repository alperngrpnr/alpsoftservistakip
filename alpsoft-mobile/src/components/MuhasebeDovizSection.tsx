import { useState } from 'react';
import {
  Alert,
  Pressable,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { AylikMuhasebeOzetDto } from '../types/api';
import { openWhatsApp } from '../utils/deviceUtils';

const AYLAR = [
  'Ocak',
  'Şubat',
  'Mart',
  'Nisan',
  'Mayıs',
  'Haziran',
  'Temmuz',
  'Ağustos',
  'Eylül',
  'Ekim',
  'Kasım',
  'Aralık',
];

const GIDER_KATEGORILER = [
  'Kira',
  'Elektrik / Su / Doğalgaz',
  'İnternet & Telefon',
  'Personel Maaşı & Prim',
  'Yemek & Mutfak',
  'Kargo & Ulaşım',
  'Vergi & Harç',
  'Ofis / Dükkan Malzemesi',
  'Diğer Gider',
];

interface MuhasebeSectionProps {
  yil: number;
  ay: number;
  onChangePeriod: (y: number, m: number) => void;
  ozet: AylikMuhasebeOzetDto;
  toptanciAlimlari: Record<string, unknown>[];
  digerGiderler: Record<string, unknown>[];
  gunlukKasa: Record<string, unknown>[];
  cariAlacaklar: Record<string, unknown>[];
  veresiyeAlacaklar: Record<string, unknown>[];
  onRefresh: () => Promise<void>;
}

export function AylikMuhasebeSection({
  yil,
  ay,
  onChangePeriod,
  ozet,
  toptanciAlimlari,
  digerGiderler,
  gunlukKasa,
  cariAlacaklar,
  veresiyeAlacaklar,
  onRefresh,
}: MuhasebeSectionProps) {
  const [tab, setTab] = useState<'toptanci' | 'gider' | 'gunluk' | 'cari' | 'veresiye'>('toptanci');
  const [search, setSearch] = useState('');
  const [giderKategori, setGiderKategori] = useState(GIDER_KATEGORILER[0]);
  const [giderTutar, setGiderTutar] = useState('');
  const [giderAciklama, setGiderAciklama] = useState('');
  const [giderOdeme, setGiderOdeme] = useState('Nakit');

  const genelToptanciBorcu = ozet.genelKalanToptanciBorcu ?? 0;
  const netDenge = ozet.toplamCariAlacak + ozet.toplamVeresiyeAlacak - genelToptanciBorcu;

  const exportCsv = async () => {
    const lines = [
      `Dönem,${AYLAR[ay - 1]} ${yil}`,
      `Aylık Ciro,${ozet.toplamGelir.toFixed(2)}`,
      `Parça Maliyeti,${ozet.toptanciGideri.toFixed(2)}`,
      `Sabit & Genel Giderler,${ozet.digerGiderler.toFixed(2)}`,
      `Net Kâr,${ozet.netKar.toFixed(2)}`,
      `Cari Alacaklar,${ozet.toplamCariAlacak.toFixed(2)}`,
      `Veresiye Alacaklar,${ozet.toplamVeresiyeAlacak.toFixed(2)}`,
      `Toptancı Borcu,${genelToptanciBorcu.toFixed(2)}`,
      `Net Alacak/Borç Dengesi,${netDenge.toFixed(2)}`,
    ].join('\n');
    await Share.share({ message: lines });
  };

  const q = search.trim().toLowerCase();
  const matchQ = (obj: Record<string, unknown>) =>
    !q || JSON.stringify(obj).toLowerCase().includes(q);

  return (
    <ScrollView contentContainerStyle={{ gap: 10, paddingBottom: 32 }} keyboardShouldPersistTaps="handled">
      <View style={styles.periodBar}>
        <Pressable
          style={styles.periodBtn}
          onPress={() => onChangePeriod(ay === 1 ? yil - 1 : yil, ay === 1 ? 12 : ay - 1)}
        >
          <Ionicons name="chevron-back" size={18} color={COLORS.text} />
        </Pressable>
        <View style={{ alignItems: 'center' }}>
          <Text style={styles.periodText}>
            {AYLAR[ay - 1]} {yil}
          </Text>
          <Text style={{ color: COLORS.muted, fontSize: 10 }}>Aylık Muhasebe Dönemi</Text>
        </View>
        <Pressable
          style={styles.periodBtn}
          onPress={() => onChangePeriod(ay === 12 ? yil + 1 : yil, ay === 12 ? 1 : ay + 1)}
        >
          <Ionicons name="chevron-forward" size={18} color={COLORS.text} />
        </Pressable>
        <Pressable style={styles.iconBtn} onPress={onRefresh}>
          <Ionicons name="refresh" size={16} color={COLORS.text} />
        </Pressable>
        <Pressable style={styles.csvBtn} onPress={exportCsv}>
          <Text style={{ color: COLORS.bg, fontWeight: '900', fontSize: 11 }}>CSV</Text>
        </Pressable>
      </View>

      {/* 8 Finansal KPI Kartı */}
      <View style={styles.kpiGrid}>
        <KpiCard label="AYLIK CİRO" value={`${ozet.toplamGelir.toFixed(0)} ₺`} color={COLORS.success} />
        <KpiCard label="PARÇA MALİYETİ" value={`${ozet.toptanciGideri.toFixed(0)} ₺`} color={COLORS.warning} />
        <KpiCard label="SABİT GİDERLER" value={`${ozet.digerGiderler.toFixed(0)} ₺`} color={COLORS.danger} />
        <KpiCard label="AYLIK NET KÂR" value={`${ozet.netKar.toFixed(0)} ₺`} color={COLORS.accent} />
        <KpiCard label="CARİ ALACAK" value={`${ozet.toplamCariAlacak.toFixed(0)} ₺`} color={COLORS.info} />
        <KpiCard label="VERESİYE ALACAK" value={`${ozet.toplamVeresiyeAlacak.toFixed(0)} ₺`} color={COLORS.info} />
        <KpiCard label="TOPTANCI BORCU" value={`${genelToptanciBorcu.toFixed(0)} ₺`} color={COLORS.danger} />
        <KpiCard
          label="NET DENGE"
          value={`${netDenge.toFixed(0)} ₺`}
          color={netDenge >= 0 ? COLORS.success : COLORS.danger}
        />
      </View>

      <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
        {(
          [
            ['toptanci', `Toptancı (${toptanciAlimlari.length})`],
            ['gider', `Giderler (${digerGiderler.length})`],
            ['gunluk', `📈 Günlük Kasa (${gunlukKasa.length})`],
            ['cari', `Cariler (${cariAlacaklar.length})`],
            ['veresiye', `Veresiye (${veresiyeAlacaklar.length})`],
          ] as const
        ).map(([k, lbl]) => (
          <Pressable
            key={k}
            style={[styles.chip, tab === k && styles.chipActive]}
            onPress={() => setTab(k)}
          >
            <Text style={[styles.chipText, tab === k && { color: COLORS.bg }]}>{lbl}</Text>
          </Pressable>
        ))}
      </ScrollView>

      <TextInput
        style={styles.input}
        value={search}
        onChangeText={setSearch}
        placeholder="Tabloda ara..."
        placeholderTextColor={COLORS.dim}
      />

      {tab === 'gider' && (
        <View style={styles.giderForm}>
          <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 12 }}>
            + Sabit / Genel Gider Ekle
          </Text>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
            {GIDER_KATEGORILER.map((k) => (
              <Pressable
                key={k}
                style={[styles.chip, giderKategori === k && styles.chipActive]}
                onPress={() => setGiderKategori(k)}
              >
                <Text style={[styles.chipText, giderKategori === k && { color: COLORS.bg }]}>{k}</Text>
              </Pressable>
            ))}
          </ScrollView>
          <View style={{ flexDirection: 'row', gap: 6 }}>
            {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
              <Pressable
                key={o}
                style={[styles.chip, giderOdeme === o && styles.chipActive]}
                onPress={() => setGiderOdeme(o)}
              >
                <Text style={[styles.chipText, giderOdeme === o && { color: COLORS.bg }]}>{o}</Text>
              </Pressable>
            ))}
          </View>
          <View style={{ flexDirection: 'row', gap: 6 }}>
            <TextInput
              style={[styles.input, { width: 100 }]}
              value={giderTutar}
              onChangeText={setGiderTutar}
              placeholder="Tutar ₺"
              placeholderTextColor={COLORS.dim}
              keyboardType="decimal-pad"
            />
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={giderAciklama}
              onChangeText={setGiderAciklama}
              placeholder="Açıklama"
              placeholderTextColor={COLORS.dim}
            />
            <Pressable
              style={styles.addBtn}
              onPress={async () => {
                const t = parseFloat((giderTutar || '0').replace(',', '.'));
                if (!t || t <= 0) {
                  Alert.alert('Uyarı', 'Geçerli bir tutar girin.');
                  return;
                }
                const r = await api.addMuhasebeGider({
                  kategori: giderKategori,
                  tutar: t,
                  odemeTuru: giderOdeme,
                  aciklama: giderAciklama || giderKategori,
                });
                if (r.ok) {
                  setGiderTutar('');
                  setGiderAciklama('');
                  await onRefresh();
                } else {
                  Alert.alert('Hata', r.error);
                }
              }}
            >
              <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Ekle</Text>
            </Pressable>
          </View>
        </View>
      )}

      {tab === 'toptanci' &&
        toptanciAlimlari.filter(matchQ).map((x, i) => (
          <View key={i} style={styles.rowCard}>
            <Text style={styles.rowTitle}>
              {String(x.toptanciAdi || x.ToptanciAdi || '-')} · {String(x.parcaAdi || x.ParcaAdi || '-')}
            </Text>
            <Text style={styles.rowSub}>
              Adet: {String(x.adet || x.Adet || 1)} · Birim: ${Number(x.birimFiyati || x.BirimFiyati || 0).toFixed(2)} ·
              Toplam: ${Number(x.toplamTutarUsd || x.ToplamTutarUsd || 0).toFixed(2)} (
              {Number(x.toplamTutarTl || x.ToplamTutarTl || 0).toFixed(2)} ₺)
            </Text>
            <Text style={styles.rowSub}>
              Ödenen: ${Number(x.odenenTutar || x.OdenenTutar || 0).toFixed(2)} · Kalan: $
              {Number(x.kalanBorc || x.KalanBorc || 0).toFixed(2)}
            </Text>
          </View>
        ))}

      {tab === 'gider' &&
        digerGiderler.filter(matchQ).map((x, i) => (
          <View key={i} style={styles.rowCard}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
              <Text style={styles.rowTitle}>{String(x.kategori || x.Kategori || 'Gider')}</Text>
              <Text style={{ color: COLORS.danger, fontWeight: '900' }}>
                {Number(x.tutar || x.Tutar || 0).toFixed(2)} ₺
              </Text>
            </View>
            <Text style={styles.rowSub}>
              {String(x.aciklama || x.Aciklama || '-')} · {String(x.odemeTuru || x.OdemeTuru || 'Nakit')}
            </Text>
          </View>
        ))}

      {tab === 'gunluk' &&
        gunlukKasa.filter(matchQ).map((x, i) => (
          <View key={i} style={styles.rowCard}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
              <Text style={styles.rowTitle}>
                {String(x.gun || x.Gun || '')} {String(x.tarih || x.Tarih || '')}
              </Text>
              <Text style={{ color: COLORS.accent, fontWeight: '900' }}>
                Net: {Number(x.gunlukNetKasa || x.GunlukNetKasa || 0).toFixed(2)} ₺
              </Text>
            </View>
            <Text style={styles.rowSub}>
              Ciro: {Number(x.gunlukCiro || x.GunlukCiro || 0).toFixed(2)} ₺ · Parça Maliyeti:{' '}
              {Number(x.gunlukParcaMaliyeti || x.GunlukParcaMaliyeti || 0).toFixed(2)} ₺
            </Text>
          </View>
        ))}

      {tab === 'cari' &&
        cariAlacaklar.filter(matchQ).map((x, i) => (
          <View key={i} style={styles.rowCard}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
              <Text style={styles.rowTitle}>{String(x.adSoyadUnvan || x.AdSoyadUnvan || x.bayiAdi || '-')}</Text>
              <Text style={{ color: COLORS.info, fontWeight: '900' }}>
                {Number(x.kalanAlacak || x.KalanAlacak || x.bakiye || 0).toFixed(2)} ₺
              </Text>
            </View>
            <Text style={styles.rowSub}>
              📞 {String(x.telefon || x.Telefon || '-')} · Borç: {Number(x.buAyBorc || x.BuAyBorc || 0).toFixed(2)} ₺ ·
              Tahsilat: {Number(x.buAyTahsilat || x.BuAyTahsilat || 0).toFixed(2)} ₺
            </Text>
          </View>
        ))}

      {tab === 'veresiye' &&
        veresiyeAlacaklar.filter(matchQ).map((x, i) => {
          const tel = String(x.telefon || x.Telefon || '');
          const name = String(x.musteriAdi || x.MusteriAdi || '-');
          const kalan = Number(x.kalan || x.Kalan || x.remainingBalance || 0);
          return (
            <View key={i} style={styles.rowCard}>
              <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                <Text style={styles.rowTitle}>{name}</Text>
                <Text style={{ color: COLORS.danger, fontWeight: '900' }}>{kalan.toFixed(2)} ₺</Text>
              </View>
              <Text style={styles.rowSub}>
                📞 {tel} · Toplam: {Number(x.toplam || x.Toplam || 0).toFixed(2)} ₺ · Tahsil:{' '}
                {Number(x.tahsilEdilen || x.TahsilEdilen || 0).toFixed(2)} ₺
              </Text>
              {!!tel && (
                <Pressable
                  style={styles.waMini}
                  onPress={() => {
                    const msg = `Sayın ${name}, ${kalan.toFixed(2)} ₺ tutarındaki açık veresiye bakiyenizi hatırlatırız.`;
                    openWhatsApp(tel, msg);
                  }}
                >
                  <Text style={{ color: COLORS.success, fontWeight: '800', fontSize: 11.5 }}>
                    💬 WhatsApp Hatırlat
                  </Text>
                </Pressable>
              )}
            </View>
          );
        })}
    </ScrollView>
  );
}

export function DovizHesaplayiciSection({
  rates,
  onRefresh,
}: {
  rates: { usd: number; eur: number; gbp: number };
  onRefresh: () => Promise<void>;
}) {
  const [amount, setAmount] = useState('100');
  const [fromCur, setFromCur] = useState<'USD' | 'EUR' | 'TRY'>('USD');
  const [toCur, setToCur] = useState<'TRY' | 'USD' | 'EUR'>('TRY');

  const usdAlis = rates.usd * 0.996;
  const usdEfektif = rates.usd * 1.003;
  const eurAlis = rates.eur * 0.996;
  const eurEfektif = rates.eur * 1.003;
  const parite = rates.usd > 0 ? rates.eur / rates.usd : 1.08;

  const rateToTry = (c: 'USD' | 'EUR' | 'TRY') =>
    c === 'USD' ? rates.usd : c === 'EUR' ? rates.eur : 1;

  const num = parseFloat((amount || '0').replace(',', '.')) || 0;
  const inTry = num * rateToTry(fromCur);
  const targetRate = rateToTry(toCur);
  const result = targetRate > 0 ? inTry / targetRate : 0;

  const secondaryCur = toCur === 'TRY' ? (fromCur === 'USD' ? 'EUR' : 'USD') : 'TRY';
  const secRate = rateToTry(secondaryCur);
  const secondaryVal = secRate > 0 ? inTry / secRate : 0;

  const swap = () => {
    const f = fromCur;
    const t = toCur;
    setFromCur(t);
    setToCur(f);
  };

  return (
    <ScrollView contentContainerStyle={{ gap: 12, paddingBottom: 32 }}>
      <View style={styles.liveRow}>
        <View style={styles.liveBadge}>
          <Text style={styles.liveText}>● TCMB CANLI</Text>
        </View>
        <Text style={{ color: COLORS.muted, fontSize: 11 }}>
          Son Güncelleme: {new Date().toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })}
        </Text>
        <Pressable style={styles.iconBtn} onPress={onRefresh}>
          <Ionicons name="refresh" size={16} color={COLORS.text} />
        </Pressable>
      </View>

      <View style={{ flexDirection: 'row', gap: 8 }}>
        <View style={styles.rateCard}>
          <Text style={styles.rateTitle}>🇺🇸 USD / TRY</Text>
          <Text style={styles.rateMain}>{rates.usd.toFixed(4)} ₺</Text>
          <Text style={styles.rateSub}>Alış: {usdAlis.toFixed(4)} · Efektif: {usdEfektif.toFixed(4)}</Text>
        </View>
        <View style={styles.rateCard}>
          <Text style={styles.rateTitle}>🇪🇺 EUR / TRY</Text>
          <Text style={styles.rateMain}>{rates.eur.toFixed(4)} ₺</Text>
          <Text style={styles.rateSub}>
            Alış: {eurAlis.toFixed(4)} · Efektif: {eurEfektif.toFixed(4)}
          </Text>
          <Text style={styles.rateSub}>EUR/USD Parite: {parite.toFixed(4)}</Text>
        </View>
      </View>

      <View style={{ flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: 6 }}>
        <Text style={{ color: COLORS.muted, fontSize: 11, fontWeight: '800' }}>Kaynak:</Text>
        {(['USD', 'EUR', 'TRY'] as const).map((c) => (
          <Pressable
            key={c}
            style={[styles.chip, fromCur === c && styles.chipActive]}
            onPress={() => setFromCur(c)}
          >
            <Text style={[styles.chipText, fromCur === c && { color: COLORS.bg }]}>{c}</Text>
          </Pressable>
        ))}
        <Pressable style={styles.swapBtn} onPress={swap}>
          <Text style={{ color: COLORS.accent, fontWeight: '900', fontSize: 15 }}>⇄</Text>
        </Pressable>
        {(['TRY', 'USD', 'EUR'] as const).map((c) => (
          <Pressable
            key={c}
            style={[styles.chip, toCur === c && styles.chipActive]}
            onPress={() => setToCur(c)}
          >
            <Text style={[styles.chipText, toCur === c && { color: COLORS.bg }]}>{c}</Text>
          </Pressable>
        ))}
      </View>

      <View style={{ flexDirection: 'row', gap: 8 }}>
        <TextInput
          style={[styles.input, { flex: 1 }]}
          value={amount}
          onChangeText={setAmount}
          keyboardType="decimal-pad"
          placeholder="Tutar"
          placeholderTextColor={COLORS.dim}
        />
        <Pressable style={styles.resetBtn} onPress={() => setAmount('')}>
          <Text style={{ color: COLORS.danger, fontWeight: '800', fontSize: 12 }}>Sıfırla</Text>
        </Pressable>
      </View>

      <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
        {['25', '100', '200', '500', '1000', '5000'].map((p) => (
          <Pressable key={p} style={styles.chip} onPress={() => setAmount(p)}>
            <Text style={styles.chipText}>{p}</Text>
          </Pressable>
        ))}
      </ScrollView>

      <View style={styles.resultBox}>
        <Text style={{ color: COLORS.muted, fontSize: 11, fontWeight: '700' }}>
          {num} {fromCur} Karşılığı
        </Text>
        <Text style={styles.resultVal}>
          {result.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} {toCur}
        </Text>
        <Text style={{ color: COLORS.muted, fontSize: 11.5 }}>
          Alternatif: {secondaryVal.toFixed(2)} {secondaryCur}
        </Text>
        <Text style={{ color: COLORS.dim, fontSize: 11, marginTop: 4 }}>
          1 {fromCur} = {(targetRate > 0 ? rateToTry(fromCur) / targetRate : 0).toFixed(4)} {toCur}
        </Text>
      </View>

      <Pressable
        style={styles.copyBtn}
        onPress={() =>
          Share.share({
            message: `${num} ${fromCur} = ${result.toFixed(2)} ${toCur} (TCMB Kur: 1 USD=${rates.usd.toFixed(2)} ₺, 1 EUR=${rates.eur.toFixed(2)} ₺)`,
          })
        }
      >
        <Text style={{ color: COLORS.bg, fontWeight: '900' }}>📋 Sonucu Kopyala / Paylaş</Text>
      </Pressable>
    </ScrollView>
  );
}

function KpiCard({ label, value, color }: { label: string; value: string; color: string }) {
  return (
    <View style={styles.kpiCard}>
      <Text style={styles.kpiLbl}>{label}</Text>
      <Text style={[styles.kpiVal, { color }]}>{value}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  periodBar: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 6 },
  periodBtn: {
    width: 40,
    height: 40,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  periodText: { color: COLORS.text, fontWeight: '900', fontSize: 15 },
  iconBtn: {
    width: 40,
    height: 40,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  csvBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 40,
    justifyContent: 'center',
  },
  kpiGrid: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  kpiCard: {
    flexBasis: '47%',
    flexGrow: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 9,
  },
  kpiLbl: { color: COLORS.muted, fontSize: 9.5, fontWeight: '800' },
  kpiVal: { fontSize: 14.5, fontWeight: '900', marginTop: 2 },
  chip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontSize: 11, fontWeight: '700' },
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
  giderForm: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 12,
    gap: 8,
  },
  addBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    paddingHorizontal: 14,
    justifyContent: 'center',
  },
  rowCard: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 11,
    gap: 3,
  },
  rowTitle: { color: COLORS.text, fontWeight: '800', fontSize: 13 },
  rowSub: { color: COLORS.muted, fontSize: 11 },
  waMini: {
    alignSelf: 'flex-start',
    backgroundColor: COLORS.successSoft,
    borderRadius: RADIUS.sm,
    paddingHorizontal: 10,
    paddingVertical: 5,
    marginTop: 4,
  },
  liveRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  liveBadge: {
    backgroundColor: COLORS.successSoft,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 4,
  },
  liveText: { color: COLORS.success, fontWeight: '900', fontSize: 11 },
  rateCard: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    padding: 12,
    gap: 3,
  },
  rateTitle: { color: COLORS.muted, fontSize: 11, fontWeight: '800' },
  rateMain: { color: COLORS.accent, fontSize: 18, fontWeight: '900' },
  rateSub: { color: COLORS.dim, fontSize: 10 },
  swapBtn: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 10,
    paddingVertical: 4,
  },
  resetBtn: {
    backgroundColor: COLORS.dangerSoft,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    justifyContent: 'center',
  },
  resultBox: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.accent,
    borderRadius: RADIUS.lg,
    padding: 16,
    alignItems: 'center',
    gap: 2,
  },
  resultVal: { color: COLORS.accent, fontSize: 24, fontWeight: '900' },
  copyBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 46,
    alignItems: 'center',
    justifyContent: 'center',
  },
});

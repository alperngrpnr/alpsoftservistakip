import React, { useMemo, useState } from 'react';
import {
  Alert,
  FlatList,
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
import { COLORS, RADIUS } from '../theme/obsidian';
import { KategoriDto, MarkaDto, TelefonEnvanterDto } from '../types/api';
import { ServisFotoModal } from './ServisFotoModal';

export function KategoriYonetimSection({
  kategoriler,
  markalar,
  modeller,
  onRefresh,
}: {
  kategoriler: KategoriDto[];
  markalar: MarkaDto[];
  modeller: { id: number; modelAd: string; markaId: number }[];
  onRefresh: () => Promise<void>;
}) {
  const [tab, setTab] = useState<'kat' | 'marka' | 'model'>('kat');
  const [search, setSearch] = useState('');
  const [yeniAd, setYeniAd] = useState('');
  const [seciliMarkaId, setSeciliMarkaId] = useState<number>(markalar[0]?.id || 0);
  const [editing, setEditing] = useState<{ id: number; ad: string } | null>(null);

  React.useEffect(() => {
    if (markalar.length > 0 && seciliMarkaId === 0) setSeciliMarkaId(markalar[0].id);
  }, [markalar, seciliMarkaId]);

  const handleAddOrUpdate = async () => {
    const val = editing ? editing.ad.trim() : yeniAd.trim();
    if (!val) return;
    let r: { ok: boolean; error: string } = { ok: false, error: '' };
    if (editing) {
      if (tab === 'kat') r = await api.updateKategori(editing.id, val);
      else if (tab === 'marka') r = await api.updateMarka(editing.id, val);
      else r = await api.updateModel(editing.id, seciliMarkaId, val);
      setEditing(null);
    } else {
      if (tab === 'kat') r = await api.addKategori(val);
      else if (tab === 'marka') r = await api.addMarka(val);
      else r = await api.addModel(val, seciliMarkaId);
      setYeniAd('');
    }
    if (r.ok) await onRefresh();
    else Alert.alert('Hata', r.error);
  };

  const handleDelete = (id: number, label: string) => {
    Alert.alert('Sil', `${label} silinsin mi?`, [
      { text: 'İptal', style: 'cancel' },
      {
        text: 'Sil',
        style: 'destructive',
        onPress: async () => {
          const r =
            tab === 'kat'
              ? await api.deleteKategori(id)
              : tab === 'marka'
                ? await api.deleteMarka(id)
                : await api.deleteModel(id);
          if (r.ok) await onRefresh();
          else Alert.alert('Hata', r.error);
        },
      },
    ]);
  };

  const q = search.trim().toLowerCase();
  const listData = useMemo(() => {
    if (tab === 'kat') {
      return kategoriler
        .filter((k) => !q || k.ad.toLowerCase().includes(q) || String(k.id).includes(q))
        .map((k) => ({ id: k.id, ad: k.ad }));
    }
    if (tab === 'marka') {
      return markalar
        .filter((m) => !q || m.markaAd.toLowerCase().includes(q) || String(m.id).includes(q))
        .map((m) => ({ id: m.id, ad: m.markaAd }));
    }
    return modeller
      .filter(
        (m) =>
          (!seciliMarkaId || m.markaId === seciliMarkaId) &&
          (!q || m.modelAd.toLowerCase().includes(q) || String(m.id).includes(q))
      )
      .map((m) => ({ id: m.id, ad: m.modelAd }));
  }, [tab, kategoriler, markalar, modeller, seciliMarkaId, q]);

  return (
    <View style={{ flex: 1, gap: 8 }}>
      <View style={{ flexDirection: 'row', gap: 6 }}>
        {(
          [
            ['kat', `Kategoriler (${kategoriler.length})`],
            ['marka', `Markalar (${markalar.length})`],
            ['model', `Modeller (${modeller.length})`],
          ] as const
        ).map(([k, lbl]) => (
          <Pressable
            key={k}
            style={[styles.tabPill, tab === k && styles.tabPillActive]}
            onPress={() => {
              setTab(k);
              setEditing(null);
            }}
          >
            <Text style={[styles.tabText, tab === k && { color: COLORS.bg }]}>{lbl}</Text>
          </Pressable>
        ))}
      </View>

      {tab === 'model' && (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
          {markalar.map((m) => (
            <Pressable
              key={m.id}
              style={[styles.chip, seciliMarkaId === m.id && styles.chipActive]}
              onPress={() => setSeciliMarkaId(m.id)}
            >
              <Text style={[styles.chipText, seciliMarkaId === m.id && { color: COLORS.bg }]}>
                {m.markaAd}
              </Text>
            </Pressable>
          ))}
        </ScrollView>
      )}

      <TextInput
        style={styles.input}
        value={search}
        onChangeText={setSearch}
        placeholder="ID veya ad ara..."
        placeholderTextColor={COLORS.dim}
      />

      <View style={{ flexDirection: 'row', gap: 6 }}>
        <TextInput
          style={[styles.input, { flex: 1 }]}
          value={editing ? editing.ad : yeniAd}
          onChangeText={(txt) =>
            editing ? setEditing({ ...editing, ad: txt }) : setYeniAd(txt)
          }
          placeholder={editing ? 'Yeni ad...' : 'Yeni kayıt adı...'}
          placeholderTextColor={COLORS.dim}
        />
        {editing && (
          <Pressable style={styles.cancelMini} onPress={() => setEditing(null)}>
            <Text style={{ color: COLORS.muted, fontWeight: '800' }}>İptal</Text>
          </Pressable>
        )}
        <Pressable style={styles.addBtn} onPress={handleAddOrUpdate}>
          <Text style={{ color: COLORS.bg, fontWeight: '900' }}>
            {editing ? 'Güncelle' : '+ Ekle'}
          </Text>
        </Pressable>
      </View>

      <FlatList
        data={listData}
        keyExtractor={(x) => `${tab}-${x.id}`}
        contentContainerStyle={{ gap: 6, paddingBottom: 24 }}
        renderItem={({ item }) => (
          <View style={styles.rowCard}>
            <Text style={styles.idBadge}>#{item.id}</Text>
            <Text style={[styles.rowTitle, { flex: 1 }]}>{item.ad}</Text>
            <Pressable onPress={() => setEditing(item)} style={{ paddingHorizontal: 8 }}>
              <Ionicons name="create-outline" size={18} color={COLORS.info} />
            </Pressable>
            <Pressable onPress={() => handleDelete(item.id, item.ad)} style={{ paddingHorizontal: 6 }}>
              <Ionicons name="trash-outline" size={18} color={COLORS.danger} />
            </Pressable>
          </View>
        )}
      />
    </View>
  );
}

const BRAND_PRESETS = ['Apple', 'Samsung', 'Xiaomi', 'Huawei', 'Oppo', 'Realme'];

export function TelefonEnvanterSection({
  telefonlar,
  onRefresh,
}: {
  telefonlar: TelefonEnvanterDto[];
  onRefresh: () => Promise<void>;
}) {
  const [filter, setFilter] = useState<'all' | 0 | 1>(0);
  const [search, setSearch] = useState('');

  // Alım / Detay modal
  const [alimOpen, setAlimOpen] = useState(false);
  const [editingTel, setEditingTel] = useState<TelefonEnvanterDto | null>(null);
  const [marka, setMarka] = useState('');
  const [model, setModel] = useState('');
  const [imei, setImei] = useState('');
  const [renk, setRenk] = useState('');
  const [hafiza, setHafiza] = useState('');
  const [ram, setRam] = useState('');
  const [garanti, setGaranti] = useState('');
  const [pil, setPil] = useState('');
  const [kozmetik, setKozmetik] = useState('');
  const [adet, setAdet] = useState('1');
  const [alis, setAlis] = useState('');
  const [satis, setSatis] = useState('');
  const [kimden, setKimden] = useState('');
  const [saticiTel, setSaticiTel] = useState('');
  const [tcNo, setTcNo] = useState('');
  const [alimOdeme, setAlimOdeme] = useState('Nakit');
  const [notlar, setNotlar] = useState('');
  const [kasayaGider, setKasayaGider] = useState(true);

  // Satış modal
  const [sellTarget, setSellTarget] = useState<TelefonEnvanterDto | null>(null);
  const [sFiyat, setSFiyat] = useState('');
  const [sMusteri, setSMusteri] = useState('');
  const [sTel, setSTel] = useState('');
  const [sTc, setSTc] = useState('');
  const [sOdeme, setSOdeme] = useState('Nakit');
  const [sVade, setSVade] = useState('');
  const [sKasayaGelir, setSKasayaGelir] = useState(true);
  const [sNot, setSNot] = useState('');

  // Foto galeri modal (using ServisFotoModal with phone prefix ID offset 900000+)
  const [fotoTargetId, setFotoTargetId] = useState<number | null>(null);

  const kpis = useMemo(() => {
    const stokta = telefonlar.filter((t) => t.alisDurumu === 0);
    const satilan = telefonlar.filter((t) => t.alisDurumu === 1);
    const maliyet = stokta.reduce((s, t) => s + t.alisFiyati, 0);
    const kar = satilan.reduce((s, t) => s + (t.satisFiyati - t.alisFiyati), 0);
    return { stokCount: stokta.length, maliyet, satilanCount: satilan.length, kar };
  }, [telefonlar]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return telefonlar.filter((t) => {
      if (filter !== 'all' && t.alisDurumu !== filter) return false;
      if (!q) return true;
      return `${t.marka} ${t.model} ${t.imei} ${t.renk || ''} ${t.hafiza || ''}`
        .toLowerCase()
        .includes(q);
    });
  }, [telefonlar, filter, search]);

  const openAlimOrEdit = (t: TelefonEnvanterDto | null) => {
    setEditingTel(t);
    setMarka(t?.marka || '');
    setModel(t?.model || '');
    setImei(t?.imei || '');
    setRenk(t?.renk || '');
    setHafiza(t?.hafiza || '');
    setRam(t?.ram || '');
    setGaranti(t?.garantiDurumu || '');
    setPil(t?.pilSagligi || '');
    setKozmetik(t?.kozmetikDurum || '');
    setAdet(String(t?.adet || 1));
    setAlis(t ? String(t.alisFiyati) : '');
    setSatis(t ? String(t.satisFiyati) : '');
    setKimden(t?.kimdenAlindi || '');
    setSaticiTel(t?.saticiTelefon || '');
    setTcNo(t?.tcKimlik || '');
    setNotlar(t?.notlar || '');
    setKasayaGider(true);
    setAlimOpen(true);
  };

  const handleSaveTel = async () => {
    if (!marka.trim() || !model.trim()) {
      Alert.alert('Uyarı', 'Marka ve Model zorunludur.');
      return;
    }
    const alisNum = parseFloat((alis || '0').replace(',', '.')) || 0;
    const satisNum = parseFloat((satis || '0').replace(',', '.')) || 0;
    const res = editingTel
      ? await api.updateTelefon(editingTel.id, {
          EnvanterKayitId: editingTel.id,
          Marka: marka.trim(),
          Model: model.trim(),
          IMEI: imei.trim(),
          Renk: renk.trim(),
          Hafiza: hafiza.trim(),
          RAM: ram.trim(),
          GarantiDurumu: garanti.trim(),
          PilSagligi: pil.trim(),
          KozmetikDurum: kozmetik.trim(),
          Adedi: parseInt(adet || '1', 10) || 1,
          AlisHiyati: alisNum,
          SatisHiyati: satisNum,
          MusteriAdSoyad: kimden.trim(),
          MusteriTelefonNo: saticiTel.trim(),
          TcKimlikNo: tcNo.trim(),
          Notlar: notlar.trim(),
        })
      : await api.postTelefonAlim({
          marka,
          model,
          imei,
          renk,
          hafiza,
          ram,
          garantiDurumu: garanti,
          pilSagligi: pil,
          kozmetikDurum: kozmetik,
          adet: parseInt(adet || '1', 10) || 1,
          alisFiyati: alisNum,
          satisFiyati: satisNum,
          musteriAdSoyad: kimden,
          musteriTelefon: saticiTel,
          tcKimlik: tcNo,
          odemeTuru: alimOdeme,
          notlar,
          kasayaGiderIsle: kasayaGider,
        });
    if (res.ok) {
      setAlimOpen(false);
      await onRefresh();
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  const sPriceNum = parseFloat((sFiyat || '0').replace(',', '.')) || 0;
  const sProfit = sellTarget ? sPriceNum - sellTarget.alisFiyati : 0;
  const sProfitPct =
    sellTarget && sellTarget.alisFiyati > 0 ? (sProfit / sellTarget.alisFiyati) * 100 : 0;

  return (
    <View style={{ flex: 1, gap: 8 }}>
      <View style={styles.kpiRow}>
        <KpiMini label="STOKTA" value={`${kpis.stokCount}`} color={COLORS.accent} />
        <KpiMini label="MALİYET" value={`${kpis.maliyet.toFixed(0)} ₺`} color={COLORS.warning} />
        <KpiMini label="SATILAN" value={`${kpis.satilanCount}`} color={COLORS.info} />
        <KpiMini label="NET KÂR" value={`${kpis.kar.toFixed(0)} ₺`} color={COLORS.success} />
      </View>

      <View style={{ flexDirection: 'row', gap: 6, alignItems: 'center' }}>
        {(
          [
            ['all', 'Tümü'],
            [0, 'Stokta'],
            [1, 'Satıldı'],
          ] as const
        ).map(([k, lbl]) => (
          <Pressable
            key={String(k)}
            style={[styles.tabPill, filter === k && styles.tabPillActive]}
            onPress={() => setFilter(k)}
          >
            <Text style={[styles.tabText, filter === k && { color: COLORS.bg }]}>{lbl}</Text>
          </Pressable>
        ))}
        <Pressable style={styles.iconBtn} onPress={onRefresh}>
          <Ionicons name="refresh" size={16} color={COLORS.text} />
        </Pressable>
      </View>

      <View style={{ flexDirection: 'row', gap: 6 }}>
        <TextInput
          style={[styles.input, { flex: 1 }]}
          value={search}
          onChangeText={setSearch}
          placeholder="Marka, model, IMEI, renk ara..."
          placeholderTextColor={COLORS.dim}
        />
        <Pressable style={styles.addBtn} onPress={() => openAlimOrEdit(null)}>
          <Text style={{ color: COLORS.bg, fontWeight: '900' }}>+ Alım</Text>
        </Pressable>
      </View>

      <FlatList
        data={filtered}
        keyExtractor={(x) => String(x.id)}
        contentContainerStyle={{ gap: 8, paddingBottom: 24 }}
        renderItem={({ item }) => {
          const kar = item.satisFiyati - item.alisFiyati;
          return (
            <View style={styles.telCard}>
              <View style={{ flexDirection: 'row', gap: 10 }}>
                {!!item.fotoBase64 && (
                  <Image
                    source={{ uri: `data:image/jpeg;base64,${item.fotoBase64}` }}
                    style={{ width: 54, height: 54, borderRadius: RADIUS.sm }}
                  />
                )}
                <View style={{ flex: 1, gap: 2 }}>
                  <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                    <Text style={styles.rowTitle}>
                      {item.marka} {item.model}
                    </Text>
                    <Text style={{ color: COLORS.accent, fontWeight: '900', fontSize: 13.5 }}>
                      {item.satisFiyati.toFixed(0)} ₺
                    </Text>
                  </View>
                  <Text style={styles.sub}>
                    IMEI: {item.imei || '-'} · Alış: {item.alisFiyati.toFixed(0)} ₺ · Kâr:{' '}
                    {kar.toFixed(0)} ₺
                  </Text>
                  <Text style={styles.sub}>
                    {[item.hafiza, item.ram, item.renk, item.pilSagligi ? `Pil:%${item.pilSagligi}` : '', item.kozmetikDurum, item.garantiDurumu]
                      .filter(Boolean)
                      .join(' · ') || 'Donanım detayı girilmemiş'}
                  </Text>
                  {item.alisDurumu === 1 && !!item.satisMusteri && (
                    <Text style={{ color: COLORS.success, fontSize: 11, fontWeight: '700' }}>
                      Satılan: {item.satisMusteri}
                    </Text>
                  )}
                </View>
              </View>

              <View style={{ flexDirection: 'row', gap: 6, marginTop: 6 }}>
                <Pressable style={styles.miniAct} onPress={() => openAlimOrEdit(item)}>
                  <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 11 }}>
                    Detay / Düzenle
                  </Text>
                </Pressable>
                <Pressable style={styles.miniAct} onPress={() => setFotoTargetId(900000 + item.id)}>
                  <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 11 }}>
                    📷 Fotoğraflar
                  </Text>
                </Pressable>
                {item.alisDurumu === 0 && (
                  <Pressable
                    style={[styles.miniAct, { backgroundColor: COLORS.successSoft }]}
                    onPress={() => {
                      setSellTarget(item);
                      setSFiyat(String(item.satisFiyati));
                      setSMusteri('');
                      setSTel('');
                      setSTc('');
                      setSOdeme('Nakit');
                      setSVade('');
                      setSKasayaGelir(true);
                      setSNot('');
                    }}
                  >
                    <Text style={{ color: COLORS.success, fontWeight: '800', fontSize: 11 }}>
                      Satış Yap
                    </Text>
                  </Pressable>
                )}
                <Pressable
                  style={[styles.miniAct, { backgroundColor: COLORS.dangerSoft }]}
                  onPress={() =>
                    Alert.alert('Sil', `${item.marka} ${item.model} silinsin mi?`, [
                      { text: 'İptal', style: 'cancel' },
                      {
                        text: 'Sil',
                        style: 'destructive',
                        onPress: async () => {
                          await api.deleteTelefon(item.id);
                          await onRefresh();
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
        }}
      />

      {/* Telefon Alım / Detay & Düzenle Modalı */}
      <Modal visible={alimOpen} animationType="slide" onRequestClose={() => setAlimOpen(false)}>
        <KeyboardAvoidingView
          style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }}
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        >
          <View style={styles.modalHeader}>
            <Text style={styles.modalTitle}>
              {editingTel ? `Cihaz Detay & Düzenle (#${editingTel.id})` : 'Yeni Telefon Alımı'}
            </Text>
            <Pressable onPress={() => setAlimOpen(false)}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
          <ScrollView contentContainerStyle={{ padding: 16, gap: 8, paddingBottom: 40 }} keyboardShouldPersistTaps="handled">
            <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
              {BRAND_PRESETS.map((b) => (
                <Pressable key={b} style={[styles.chip, marka === b && styles.chipActive]} onPress={() => setMarka(b)}>
                  <Text style={[styles.chipText, marka === b && { color: COLORS.bg }]}>{b}</Text>
                </Pressable>
              ))}
            </ScrollView>
            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={marka} onChangeText={setMarka} placeholder="Marka *" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { flex: 1 }]} value={model} onChangeText={setModel} placeholder="Model *" placeholderTextColor={COLORS.dim} />
            </View>
            <TextInput style={styles.input} value={imei} onChangeText={setImei} placeholder="IMEI / Seri No" placeholderTextColor={COLORS.dim} keyboardType="number-pad" />
            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={hafiza} onChangeText={setHafiza} placeholder="Hafıza (128GB)" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { flex: 1 }]} value={ram} onChangeText={setRam} placeholder="RAM (8GB)" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { flex: 1 }]} value={renk} onChangeText={setRenk} placeholder="Renk" placeholderTextColor={COLORS.dim} />
            </View>
            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={pil} onChangeText={setPil} placeholder="Pil Sağlığı (%)" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { flex: 1 }]} value={kozmetik} onChangeText={setKozmetik} placeholder="Kozmetik (A/B)" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { flex: 1 }]} value={garanti} onChangeText={setGaranti} placeholder="Garanti" placeholderTextColor={COLORS.dim} />
            </View>
            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={alis} onChangeText={setAlis} placeholder="Alış (₺)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
              <TextInput style={[styles.input, { flex: 1 }]} value={satis} onChangeText={setSatis} placeholder="Satış (₺)" placeholderTextColor={COLORS.dim} keyboardType="decimal-pad" />
              <TextInput style={[styles.input, { width: 70 }]} value={adet} onChangeText={setAdet} placeholder="Adet" placeholderTextColor={COLORS.dim} keyboardType="numeric" />
            </View>
            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={kimden} onChangeText={setKimden} placeholder="Kimden Alındı" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.input, { flex: 1 }]} value={saticiTel} onChangeText={setSaticiTel} placeholder="Satıcı Tel" placeholderTextColor={COLORS.dim} keyboardType="phone-pad" />
            </View>
            <TextInput style={styles.input} value={tcNo} onChangeText={setTcNo} placeholder="T.C. Kimlik No" placeholderTextColor={COLORS.dim} keyboardType="number-pad" maxLength={11} />
            {!editingTel && (
              <>
                <View style={{ flexDirection: 'row', gap: 6 }}>
                  {['Nakit', 'Kredi Kartı', 'Havale / EFT'].map((o) => (
                    <Pressable key={o} style={[styles.chip, alimOdeme === o && styles.chipActive]} onPress={() => setAlimOdeme(o)}>
                      <Text style={[styles.chipText, alimOdeme === o && { color: COLORS.bg }]}>{o}</Text>
                    </Pressable>
                  ))}
                </View>
                <View style={styles.switchRow}>
                  <Text style={{ color: COLORS.text, fontWeight: '700', fontSize: 12.5 }}>
                    Alış tutarını kasaya gider işle
                  </Text>
                  <Switch value={kasayaGider} onValueChange={setKasayaGider} trackColor={{ true: COLORS.accent }} />
                </View>
              </>
            )}
            <TextInput style={[styles.input, { height: 60, paddingTop: 10 }]} value={notlar} onChangeText={setNotlar} placeholder="Notlar" placeholderTextColor={COLORS.dim} multiline />
            <Pressable style={styles.saveBtn} onPress={handleSaveTel}>
              <Text style={{ color: COLORS.bg, fontWeight: '900', fontSize: 15 }}>Kaydet</Text>
            </Pressable>
          </ScrollView>
        </KeyboardAvoidingView>
      </Modal>

      {/* Telefon Satış Modalı */}
      <Modal visible={sellTarget !== null} transparent animationType="fade" onRequestClose={() => setSellTarget(null)}>
        <KeyboardAvoidingView style={styles.modalBackdrop} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            {sellTarget && (
              <ScrollView contentContainerStyle={{ gap: 8 }} keyboardShouldPersistTaps="handled">
                <Text style={styles.modalTitle}>
                  Satış: {sellTarget.marka} {sellTarget.model}
                </Text>
                <TextInput style={styles.input} value={sFiyat} onChangeText={setSFiyat} placeholder="Satış Fiyatı (₺)" keyboardType="decimal-pad" />
                <Text style={{ color: sProfit >= 0 ? COLORS.success : COLORS.danger, fontWeight: '800', fontSize: 12 }}>
                  Net Kâr: {sProfit.toFixed(2)} ₺ (%{sProfitPct.toFixed(1)})
                </Text>
                <TextInput style={styles.input} value={sMusteri} onChangeText={setSMusteri} placeholder="Alıcı Ad Soyad *" placeholderTextColor={COLORS.dim} />
                <TextInput style={styles.input} value={sTel} onChangeText={setSTel} placeholder="Alıcı Telefon" placeholderTextColor={COLORS.dim} keyboardType="phone-pad" />
                <TextInput style={styles.input} value={sTc} onChangeText={setSTc} placeholder="T.C. Kimlik No" placeholderTextColor={COLORS.dim} keyboardType="number-pad" maxLength={11} />
                <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
                  {['Nakit', 'Kredi Kartı', 'Havale / EFT', 'Veresiye'].map((o) => (
                    <Pressable key={o} style={[styles.chip, sOdeme === o && styles.chipActive]} onPress={() => setSOdeme(o)}>
                      <Text style={[styles.chipText, sOdeme === o && { color: COLORS.bg }]}>{o}</Text>
                    </Pressable>
                  ))}
                </View>
                {sOdeme === 'Veresiye' && (
                  <TextInput style={styles.input} value={sVade} onChangeText={setSVade} placeholder="Vade Tarihi (YYYY-AA-GG)" placeholderTextColor={COLORS.dim} />
                )}
                <View style={styles.switchRow}>
                  <Text style={{ color: COLORS.text, fontWeight: '700', fontSize: 12 }}>Kasaya Gelir İşle</Text>
                  <Switch value={sKasayaGelir} onValueChange={setSKasayaGelir} trackColor={{ true: COLORS.accent }} />
                </View>
                <TextInput style={styles.input} value={sNot} onChangeText={setSNot} placeholder="Satış Notları" placeholderTextColor={COLORS.dim} />
                <View style={{ flexDirection: 'row', gap: 8 }}>
                  <Pressable style={styles.cancelMini} onPress={() => setSellTarget(null)}>
                    <Text style={{ color: COLORS.text, fontWeight: '700' }}>İptal</Text>
                  </Pressable>
                  <Pressable
                    style={[styles.saveBtn, { flex: 1.5 }]}
                    onPress={async () => {
                      if (!sMusteri.trim()) {
                        Alert.alert('Uyarı', 'Alıcı ad soyad zorunludur.');
                        return;
                      }
                      const r = await api.sellTelefon({
                        id: sellTarget.id,
                        musteri: sMusteri,
                        telefon: sTel,
                        tcNo: sTc,
                        satisFiyati: sPriceNum,
                        odemeTuru: sOdeme,
                        vadeTarihi: sOdeme === 'Veresiye' && sVade ? `${sVade}T00:00:00` : null,
                        kasayaGelirIsle: sKasayaGelir,
                        notlar: sNot,
                      });
                      if (r.ok) {
                        setSellTarget(null);
                        await onRefresh();
                      } else Alert.alert('Hata', r.error);
                    }}
                  >
                    <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Satışı Tamamla</Text>
                  </Pressable>
                </View>
              </ScrollView>
            )}
          </Pressable>
        </KeyboardAvoidingView>
      </Modal>

      <ServisFotoModal
        visible={fotoTargetId !== null}
        servisId={fotoTargetId || 0}
        title="Telefon Envanter Fotoğrafları"
        onClose={() => setFotoTargetId(null)}
      />
    </View>
  );
}

function KpiMini({ label, value, color }: { label: string; value: string; color: string }) {
  return (
    <View style={styles.kpiBox}>
      <Text style={styles.kpiLbl}>{label}</Text>
      <Text style={[styles.kpiVal, { color }]}>{value}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  tabPill: { flex: 1, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingVertical: 8, alignItems: 'center' },
  tabPillActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tabText: { color: COLORS.muted, fontWeight: '800', fontSize: 11.5 },
  chip: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingHorizontal: 12, paddingVertical: 8 },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontWeight: '700', fontSize: 11.5 },
  input: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, paddingHorizontal: 12, height: 42, color: COLORS.text, fontSize: 13 },
  addBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, paddingHorizontal: 14, height: 42, justifyContent: 'center' },
  cancelMini: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.md, paddingHorizontal: 12, height: 42, justifyContent: 'center', alignItems: 'center' },
  rowCard: { flexDirection: 'row', alignItems: 'center', backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 12, gap: 8 },
  idBadge: { color: COLORS.accent, fontWeight: '900', fontSize: 11.5 },
  rowTitle: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  sub: { color: COLORS.muted, fontSize: 11 },
  kpiRow: { flexDirection: 'row', gap: 6 },
  kpiBox: { flex: 1, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 8, alignItems: 'center' },
  kpiLbl: { color: COLORS.muted, fontSize: 9, fontWeight: '800' },
  kpiVal: { fontSize: 13, fontWeight: '900', marginTop: 2 },
  iconBtn: { width: 34, height: 34, borderRadius: RADIUS.md, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, alignItems: 'center', justifyContent: 'center' },
  telCard: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 12 },
  miniAct: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.sm, paddingHorizontal: 12, paddingVertical: 8 },
  modalHeader: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 18, paddingBottom: 12, borderBottomWidth: 1, borderColor: COLORS.border },
  modalTitle: { color: COLORS.accent, fontSize: 17, fontWeight: '900' },
  switchRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 10 },
  saveBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, height: 48, alignItems: 'center', justifyContent: 'center', marginTop: 6 },
  modalBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.75)', justifyContent: 'center', padding: 18 },
  modalCard: { backgroundColor: COLORS.surface, borderRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 16, maxHeight: '88%' },
});

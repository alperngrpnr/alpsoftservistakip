import React, { useMemo, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  KeyboardAvoidingView,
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
import { BranchSummaryDto, CariListeDto, KayitliCihazDto, StokUrunDto } from '../types/api';
import { BarcodeModal } from './BarcodeModal';
import { openWhatsApp } from '../utils/deviceUtils';

export function SubeYonetimSection({
  subeler,
  transferler,
  onRefresh,
}: {
  subeler: BranchSummaryDto[];
  transferler: Record<string, unknown>[];
  onRefresh: () => Promise<void>;
}) {
  const { session, switchBranch } = useAuth();
  const [selectedBranchId, setSelectedBranchId] = useState<number>(
    subeler[0]?.branchId || session?.activeBranchId || 0
  );
  const [tab, setTab] = useState<'list' | 'servis' | 'stok' | 'transfer'>('list');
  const [branchStocks, setBranchStocks] = useState<Record<string, unknown>[]>([]);
  const [branchServisler, setBranchServisler] = useState<KayitliCihazDto[]>([]);

  const [yeniSubeAdi, setYeniSubeAdi] = useState('');
  const [editBranch, setEditBranch] = useState<BranchSummaryDto | null>(null);
  const [editBranchName, setEditBranchName] = useState('');

  // Şubesiz Aktarım Popup
  const [unassignedOpen, setUnassignedOpen] = useState(false);
  const [unassignedCounts, setUnassignedCounts] = useState({
    servisCount: 0,
    toptanciCount: 0,
    stokCount: 0,
  });
  const [assignFlags, setAssignFlags] = useState({ servis: true, toptanci: true, stok: true });

  // Stok Transfer Modal (StokTransferWindow)
  const [transferOpen, setTransferOpen] = useState(false);
  const [tTargetId, setTTargetId] = useState<number>(0);
  const [tUrunList, setTUrunList] = useState<StokUrunDto[]>([]);
  const [tSearch, setTSearch] = useState('');
  const [tSelectedUrun, setTSelectedUrun] = useState<StokUrunDto | null>(null);
  const [tQty, setTQty] = useState('1');
  const [tNote, setTNote] = useState('');
  const [scannerOpen, setScannerOpen] = useState(false);

  React.useEffect(() => {
    if (subeler.length > 0 && !subeler.some((s) => s.branchId === selectedBranchId)) {
      setSelectedBranchId(subeler[0].branchId);
    }
  }, [subeler, selectedBranchId]);

  const loadBranchDetails = async (branchId: number) => {
    if (!branchId) return;
    const [st, srv] = await Promise.all([api.getBranchStocks(branchId), api.getServisler()]);
    setBranchStocks(st);
    if (srv.ok) {
      setBranchServisler(srv.data.filter((x) => !x.branchId || x.branchId === branchId));
    }
  };

  React.useEffect(() => {
    loadBranchDetails(selectedBranchId);
  }, [selectedBranchId]);

  const selectedBranch = subeler.find((s) => s.branchId === selectedBranchId) || subeler[0];
  const maxBranches = session?.maxBranches || 3;

  const kpis = useMemo(() => {
    const toplamServis = subeler.reduce((s, b) => s + b.activeServicesCount, 0);
    const toplamStok = subeler.reduce((s, b) => s + b.stockCount, 0);
    const toplamKasa = subeler.reduce((s, b) => s + b.dailyCashBalance, 0);
    const yoldaTransfer = transferler.filter((t) =>
      String(t.durum || t.Durum || '').toLowerCase().includes('yol')
    ).length;
    return {
      subeSayisi: subeler.length,
      toplamServis,
      toplamStok,
      toplamKasa,
      yoldaTransfer,
    };
  }, [subeler, transferler]);

  const openUnassigned = async () => {
    const counts = await api.getUnassignedCounts();
    setUnassignedCounts(counts);
    setUnassignedOpen(true);
  };

  const openTransferModal = async () => {
    const uRes = await api.getStokListele();
    if (uRes.ok) setTUrunList(uRes.data);
    const other = subeler.find((b) => b.branchId !== selectedBranchId);
    setTTargetId(other?.branchId || 0);
    setTSelectedUrun(null);
    setTQty('1');
    setTNote('');
    setTransferOpen(true);
  };

  return (
    <View style={{ flex: 1, gap: 8 }}>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
        <View style={styles.badgePill}>
          <Text style={styles.badgePillText}>
            Çoklu Şube Aktif ({subeler.length}/{maxBranches})
          </Text>
        </View>
        <View style={{ flexDirection: 'row', gap: 6 }}>
          <Pressable style={styles.hdrBtn} onPress={openUnassigned}>
            <Text style={styles.hdrBtnText}>⚡ Şubesiz Aktar</Text>
          </Pressable>
          <Pressable style={styles.iconBtn} onPress={onRefresh}>
            <Ionicons name="refresh" size={16} color={COLORS.text} />
          </Pressable>
        </View>
      </View>

      {/* 5 KPI Şeridi */}
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ maxHeight: 56 }} contentContainerStyle={{ gap: 6 }}>
        <KpiMini label="ŞUBE" value={`${kpis.subeSayisi}`} color={COLORS.accent} />
        <KpiMini label="AKTİF SERVİS" value={`${kpis.toplamServis}`} color={COLORS.info} />
        <KpiMini label="TOPLAM STOK" value={`${kpis.toplamStok}`} color={COLORS.text} />
        <KpiMini label="GÜNLÜK KASA" value={`${kpis.toplamKasa.toFixed(0)} ₺`} color={COLORS.success} />
        <KpiMini label="YOLDA TRANSFER" value={`${kpis.yoldaTransfer}`} color={COLORS.warning} />
      </ScrollView>

      <View style={{ flexDirection: 'row', gap: 4 }}>
        {(
          [
            ['list', 'Şubeler'],
            ['servis', '🔧 Servis'],
            ['stok', 'Stoklar'],
            ['transfer', 'Transferler'],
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

      {tab === 'list' && (
        <>
          <View style={{ flexDirection: 'row', gap: 8 }}>
            <TextInput
              style={[styles.input, { flex: 1 }]}
              value={yeniSubeAdi}
              onChangeText={setYeniSubeAdi}
              placeholder="Yeni Şube Adı"
              placeholderTextColor={COLORS.dim}
            />
            <Pressable
              style={styles.addBtn}
              onPress={async () => {
                if (!yeniSubeAdi.trim()) return;
                if (subeler.length >= maxBranches) {
                  Alert.alert('Lisans Limiti', `Paketiniz en fazla ${maxBranches} şubeye izin veriyor.`);
                  return;
                }
                const r = await api.createBranch(yeniSubeAdi);
                if (r.ok) {
                  setYeniSubeAdi('');
                  await onRefresh();
                } else Alert.alert('Hata', r.error);
              }}
            >
              <Text style={{ color: COLORS.bg, fontWeight: '900' }}>+ Ekle</Text>
            </Pressable>
          </View>

          <FlatList
            data={subeler}
            keyExtractor={(s) => String(s.branchId)}
            contentContainerStyle={{ gap: 8, paddingBottom: 24 }}
            renderItem={({ item }) => {
              const selected = item.branchId === selectedBranchId;
              return (
                <Pressable
                  style={[styles.card, selected && { borderColor: COLORS.accent }]}
                  onPress={() => setSelectedBranchId(item.branchId)}
                >
                  <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                    <Text style={styles.rowTitle}>
                      {item.branchName} {item.isMerkez ? '⭐ (Merkez)' : ''}
                    </Text>
                    <Text style={{ color: COLORS.accent, fontWeight: '900' }}>
                      {item.dailyCashBalance.toFixed(0)} ₺
                    </Text>
                  </View>
                  <Text style={styles.sub}>
                    Aktif Servis: {item.activeServicesCount} · Stok: {item.stockCount}
                  </Text>
                  <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6, marginTop: 6 }}>
                    <Pressable
                      style={styles.miniAct}
                      onPress={() => switchBranch(item.branchId, item.branchName)}
                    >
                      <Text style={{ color: COLORS.success, fontWeight: '800', fontSize: 11 }}>
                        Oturumu Çevir
                      </Text>
                    </Pressable>
                    {!item.isMerkez && (
                      <Pressable
                        style={styles.miniAct}
                        onPress={async () => {
                          await api.setMerkezBranch(item.branchId);
                          await onRefresh();
                        }}
                      >
                        <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 11 }}>
                          Merkez Yap
                        </Text>
                      </Pressable>
                    )}
                    <Pressable
                      style={styles.miniAct}
                      onPress={() => {
                        setEditBranch(item);
                        setEditBranchName(item.branchName);
                      }}
                    >
                      <Text style={{ color: COLORS.info, fontWeight: '800', fontSize: 11 }}>Düzenle</Text>
                    </Pressable>
                    {!item.isMerkez && (
                      <Pressable
                        style={styles.miniAct}
                        onPress={() =>
                          Alert.alert('Şube Sil', `${item.branchName} silinsin mi?`, [
                            { text: 'İptal', style: 'cancel' },
                            {
                              text: 'Sil',
                              style: 'destructive',
                              onPress: async () => {
                                await api.deleteBranch(item.branchId);
                                await onRefresh();
                              },
                            },
                          ])
                        }
                      >
                        <Text style={{ color: COLORS.danger, fontWeight: '800', fontSize: 11 }}>Sil</Text>
                      </Pressable>
                    )}
                  </ScrollView>
                </Pressable>
              );
            }}
          />
        </>
      )}

      {tab === 'servis' && (
        <FlatList
          data={branchServisler}
          keyExtractor={(s) => String(s.id)}
          contentContainerStyle={{ gap: 6, paddingBottom: 24 }}
          ListHeaderComponent={
            <Text style={styles.sub}>
              Seçili Şube: {selectedBranch?.branchName || '-'} ({branchServisler.length} kayıt)
            </Text>
          }
          renderItem={({ item }) => (
            <View style={styles.card}>
              <Text style={styles.rowTitle}>
                SRV-{String(item.id).padStart(6, '0')} · {item.isimSoyisim}
              </Text>
              <Text style={styles.sub}>
                {item.marka} {item.model} · {item.servisDurumu}
              </Text>
            </View>
          )}
        />
      )}

      {tab === 'stok' && (
        <>
          <Pressable style={styles.primaryBtn} onPress={openTransferModal}>
            <Text style={styles.primaryText}>🔁 Şubeler Arası Stok Transferi Yap</Text>
          </Pressable>
          <FlatList
            data={branchStocks}
            keyExtractor={(_, i) => String(i)}
            contentContainerStyle={{ gap: 6, paddingBottom: 24 }}
            renderItem={({ item }) => (
              <View style={styles.card}>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                  <Text style={styles.rowTitle}>
                    {String(item.urunAdi ?? item.UrunAdi ?? 'Ürün')}
                  </Text>
                  <Text style={{ color: COLORS.accent, fontWeight: '900' }}>
                    {String(item.miktar ?? item.Miktar ?? item.mevcutStok ?? 0)} adet
                  </Text>
                </View>
                <Text style={styles.sub}>
                  Barkod: {String(item.barkod ?? item.Barkod ?? '-')} · Kategori:{' '}
                  {String(item.kategori ?? item.Kategori ?? '-')} · Satış: $
                  {Number(item.satisFiyati ?? item.SatisFiyati ?? 0).toFixed(2)}
                </Text>
              </View>
            )}
          />
        </>
      )}

      {tab === 'transfer' && (
        <FlatList
          data={transferler}
          keyExtractor={(_, i) => String(i)}
          contentContainerStyle={{ gap: 6, paddingBottom: 24 }}
          renderItem={({ item }) => {
            const transferId = Number(item.transferId ?? item.TransferId ?? item.id ?? item.ID ?? 0);
            const durum = String(item.durum ?? item.Durum ?? 'Yolda');
            const isYolda = durum.toLowerCase().includes('yol');
            return (
              <View style={styles.card}>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
                  <Text style={styles.rowTitle}>{String(item.urunAdi ?? item.UrunAdi ?? 'Transfer')}</Text>
                  <Text style={{ color: isYolda ? COLORS.warning : COLORS.success, fontWeight: '800', fontSize: 11.5 }}>
                    {durum}
                  </Text>
                </View>
                <Text style={styles.sub}>
                  {String(item.kaynakSube ?? item.KaynakSube ?? '')} →{' '}
                  {String(item.hedefSube ?? item.HedefSube ?? '')} · {String(item.miktar ?? item.Miktar ?? 0)} adet
                </Text>
                <Text style={styles.sub}>
                  {String(item.tarih ?? item.Tarih ?? '').slice(0, 10)} · Barkod:{' '}
                  {String(item.barkod ?? item.Barkod ?? '-')}
                </Text>
                {isYolda && transferId > 0 && (
                  <Pressable
                    style={[styles.miniAct, { backgroundColor: COLORS.successSoft, alignSelf: 'flex-start', marginTop: 4 }]}
                    onPress={async () => {
                      const r = await api.receiveTransfer(transferId);
                      if (r.ok) {
                        Alert.alert('Teslim Alındı', 'Transfer stoğa eklendi.');
                        await onRefresh();
                      } else Alert.alert('Hata', r.error);
                    }}
                  >
                    <Text style={{ color: COLORS.success, fontWeight: '900', fontSize: 11.5 }}>
                      📦 Teslim Al
                    </Text>
                  </Pressable>
                )}
              </View>
            );
          }}
        />
      )}

      {/* Şube Düzenle Popup */}
      <Modal visible={editBranch !== null} transparent animationType="fade" onRequestClose={() => setEditBranch(null)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setEditBranch(null)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <Text style={styles.modalTitle}>Şube Düzenle</Text>
            <TextInput style={styles.input} value={editBranchName} onChangeText={setEditBranchName} placeholder="Şube Adı" placeholderTextColor={COLORS.dim} />
            <Pressable
              style={styles.primaryBtn}
              onPress={async () => {
                if (!editBranch || !editBranchName.trim()) return;
                await api.updateBranch(editBranch.branchId, editBranchName);
                setEditBranch(null);
                await onRefresh();
              }}
            >
              <Text style={styles.primaryText}>Kaydet</Text>
            </Pressable>
          </Pressable>
        </Pressable>
      </Modal>

      {/* Şubesiz Kayıtları Şubeye Aktar Popup */}
      <Modal visible={unassignedOpen} transparent animationType="fade" onRequestClose={() => setUnassignedOpen(false)}>
        <Pressable style={styles.modalBackdrop} onPress={() => setUnassignedOpen(false)}>
          <Pressable style={styles.modalCard} onPress={() => {}}>
            <Text style={styles.modalTitle}>⚡ Şubesiz Kayıtları Aktar</Text>
            <Text style={styles.sub}>
              Hedef Şube: {selectedBranch?.branchName || 'Seçili Şube'}
            </Text>
            <View style={styles.switchRow}>
              <Text style={styles.rowTitle}>Servisler ({unassignedCounts.servisCount})</Text>
              <Switch value={assignFlags.servis} onValueChange={(v) => setAssignFlags((p) => ({ ...p, servis: v }))} />
            </View>
            <View style={styles.switchRow}>
              <Text style={styles.rowTitle}>Toptancılar ({unassignedCounts.toptanciCount})</Text>
              <Switch value={assignFlags.toptanci} onValueChange={(v) => setAssignFlags((p) => ({ ...p, toptanci: v }))} />
            </View>
            <View style={styles.switchRow}>
              <Text style={styles.rowTitle}>Stok Ürünleri ({unassignedCounts.stokCount})</Text>
              <Switch value={assignFlags.stok} onValueChange={(v) => setAssignFlags((p) => ({ ...p, stok: v }))} />
            </View>
            <Pressable
              style={styles.primaryBtn}
              onPress={async () => {
                if (!selectedBranchId) return;
                const r = await api.assignUnassignedRecords({
                  targetBranchId: selectedBranchId,
                  assignServis: assignFlags.servis,
                  assignToptanci: assignFlags.toptanci,
                  assignStok: assignFlags.stok,
                });
                if (r.ok) {
                  setUnassignedOpen(false);
                  Alert.alert('Başarılı', 'Şubesiz kayıtlar aktarıldı.');
                  await onRefresh();
                } else Alert.alert('Hata', r.error);
              }}
            >
              <Text style={styles.primaryText}>Aktarımı Başlat</Text>
            </Pressable>
          </Pressable>
        </Pressable>
      </Modal>

      {/* Stok Transfer Window */}
      <Modal visible={transferOpen} animationType="slide" onRequestClose={() => setTransferOpen(false)}>
        <KeyboardAvoidingView style={{ flex: 1, backgroundColor: COLORS.bg, paddingTop: 52 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
          <View style={styles.modalHeader}>
            <Text style={styles.modalTitle}>Stok Transferi ({selectedBranch?.branchName})</Text>
            <Pressable onPress={() => setTransferOpen(false)}>
              <Ionicons name="close" size={24} color={COLORS.muted} />
            </Pressable>
          </View>
          <ScrollView contentContainerStyle={{ padding: 16, gap: 10 }} keyboardShouldPersistTaps="handled">
            <Text style={styles.sub}>Hedef Şube</Text>
            <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
              {subeler
                .filter((b) => b.branchId !== selectedBranchId)
                .map((b) => (
                  <Pressable key={b.branchId} style={[styles.chip, tTargetId === b.branchId && styles.chipActive]} onPress={() => setTTargetId(b.branchId)}>
                    <Text style={[styles.chipText, tTargetId === b.branchId && { color: COLORS.bg }]}>{b.branchName}</Text>
                  </Pressable>
                ))}
            </ScrollView>

            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={tSearch} onChangeText={setTSearch} placeholder="Ürün adı veya barkod ara..." placeholderTextColor={COLORS.dim} />
              <Pressable style={styles.addBtn} onPress={() => setScannerOpen(true)}>
                <Ionicons name="barcode-outline" size={20} color={COLORS.bg} />
              </Pressable>
            </View>

            <ScrollView style={{ maxHeight: 170 }}>
              {tUrunList
                .filter((u) => !tSearch.trim() || `${u.urunAdi} ${u.barkod}`.toLowerCase().includes(tSearch.toLowerCase()))
                .slice(0, 20)
                .map((u) => (
                  <Pressable
                    key={u.urunID}
                    style={[styles.card, { marginBottom: 6 }, tSelectedUrun?.urunID === u.urunID && { borderColor: COLORS.accent }]}
                    onPress={() => setTSelectedUrun(u)}
                  >
                    <Text style={styles.rowTitle}>{u.urunAdi} (Stok: {u.mevcutStok})</Text>
                  </Pressable>
                ))}
            </ScrollView>

            <View style={{ flexDirection: 'row', gap: 8 }}>
              <TextInput style={[styles.input, { flex: 1 }]} value={tQty} onChangeText={setTQty} placeholder="Miktar" keyboardType="numeric" />
              {tSelectedUrun && (
                <Pressable style={styles.addBtn} onPress={() => setTQty(String(Math.max(1, tSelectedUrun.mevcutStok)))}>
                  <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Tümü ({tSelectedUrun.mevcutStok})</Text>
                </Pressable>
              )}
            </View>
            <TextInput style={styles.input} value={tNote} onChangeText={setTNote} placeholder="Transfer Notu" placeholderTextColor={COLORS.dim} />
            <Pressable
              style={styles.primaryBtn}
              onPress={async () => {
                if (!tSelectedUrun || !tTargetId) {
                  Alert.alert('Uyarı', 'Hedef şube ve ürün seçiniz.');
                  return;
                }
                const qty = Math.max(1, parseInt(tQty || '1', 10) || 1);
                const r = await api.transferStock({
                  sourceBranchId: selectedBranchId,
                  targetBranchId: tTargetId,
                  urunId: tSelectedUrun.urunID,
                  quantity: qty,
                  notes: tNote,
                });
                if (r.ok) {
                  setTransferOpen(false);
                  Alert.alert('Başarılı', 'Stok transferi başlatıldı.');
                  await onRefresh();
                } else Alert.alert('Hata', r.error);
              }}
            >
              <Text style={styles.primaryText}>Transferi Başlat</Text>
            </Pressable>
          </ScrollView>
          <BarcodeModal visible={scannerOpen} onClose={() => setScannerOpen(false)} onScanned={(code) => setTSearch(code)} />
        </KeyboardAvoidingView>
      </Modal>
    </View>
  );
}

const CAMPAIGN_TEMPLATES = [
  { label: 'Kampanya', text: 'Merhaba {MusteriAdi}, {FirmaAdi} servisimizde bu haftaya özel %15 bakım indirimi başladı!' },
  { label: 'Servis Hatırlatma', text: 'Sayın {MusteriAdi}, {SonCihaz} cihazınızın genel bakımı için servisimize bekleriz. {FirmaAdi}' },
  { label: 'Yorum İsteme', text: 'Sayın {MusteriAdi}, bizi tercih ettiğiniz için teşekkürler! Google yorumunuz bizim için çok değerli: {GoogleYorumUrl}' },
  { label: 'Bayram', text: 'Sayın {MusteriAdi}, iyi bayramlar dileriz. Saygılarımızla, {FirmaAdi}' },
];

export function TopluSmsSection({ cariler }: { cariler: CariListeDto[] }) {
  const { session } = useAuth();
  const [source, setSource] = useState<'Tümü' | 'Cari' | 'Servis'>('Tümü');
  const [search, setSearch] = useState('');
  const [mesaj, setMesaj] = useState(CAMPAIGN_TEMPLATES[0].text);
  const [selectedPhones, setSelectedPhones] = useState<string[]>([]);
  const [servisMusteriler, setServisMusteriler] = useState<
    { key: string; name: string; phone: string; cihaz: string; source: 'Cari' | 'Servis' }[]
  >([]);

  // Toplu SMS Gönderim İlerleme
  const [sendingSms, setSendingSms] = useState(false);
  const [smsProgress, setSmsProgress] = useState({ cur: 0, total: 0 });
  const stopRef = useRef(false);

  // WhatsApp Asistanı
  const [waOpen, setWaOpen] = useState(false);
  const [waIndex, setWaIndex] = useState(0);

  React.useEffect(() => {
    (async () => {
      const srv = await api.getServisler();
      const map = new Map<string, { key: string; name: string; phone: string; cihaz: string; source: 'Cari' | 'Servis' }>();
      cariler.forEach((c) => {
        if (c.telefon) {
          map.set(c.telefon, {
            key: `c-${c.cariID}`,
            name: c.adSoyadUnvan,
            phone: c.telefon,
            cihaz: c.bayiAdi || 'Cihazınız',
            source: 'Cari',
          });
        }
      });
      if (srv.ok) {
        srv.data.forEach((s) => {
          if (s.cepTelefonu && !map.has(s.cepTelefonu)) {
            map.set(s.cepTelefonu, {
              key: `s-${s.id}`,
              name: s.isimSoyisim,
              phone: s.cepTelefonu,
              cihaz: `${s.marka} ${s.model}`.trim(),
              source: 'Servis',
            });
          }
        });
      }
      setServisMusteriler(Array.from(map.values()));
    })();
  }, [cariler]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return servisMusteriler.filter((m) => {
      if (source !== 'Tümü' && m.source !== source) return false;
      if (!q) return true;
      return `${m.name} ${m.phone} ${m.cihaz}`.toLowerCase().includes(q);
    });
  }, [servisMusteriler, source, search]);

  const formatMsg = (raw: string, item: { name: string; phone: string; cihaz: string }) =>
    raw
      .replace(/\{MusteriAdi\}|\{AD\}/g, item.name)
      .replace(/\{FirmaAdi\}/g, session?.companyName || 'Alpsoft')
      .replace(/\{SonCihaz\}/g, item.cihaz || 'cihazınız')
      .replace(/\{Telefon\}/g, item.phone)
      .replace(/\{GoogleYorumUrl\}/g, 'https://g.page/r/');

  const exportVcf = async () => {
    const vcf = filtered
      .map((m) => `BEGIN:VCARD\nVERSION:3.0\nFN:${m.name}\nTEL;TYPE=CELL:${m.phone}\nEND:VCARD`)
      .join('\n');
    await Share.share({ message: vcf });
  };

  const copyNumbers = async () => {
    await Share.share({ message: filtered.map((m) => m.phone).join(', ') });
  };

  const startBatchSms = async () => {
    const targets = filtered.filter((m) => selectedPhones.includes(m.phone));
    if (targets.length === 0) {
      Alert.alert('Uyarı', 'Lütfen listeden en az bir müşteri seçin.');
      return;
    }
    stopRef.current = false;
    setSendingSms(true);
    setSmsProgress({ cur: 0, total: targets.length });
    for (let i = 0; i < targets.length; i++) {
      if (stopRef.current) break;
      await api.sendSms(targets[i].phone, formatMsg(mesaj, targets[i]));
      setSmsProgress({ cur: i + 1, total: targets.length });
    }
    setSendingSms(false);
    Alert.alert('Tamamlandı', 'Toplu SMS gönderimi tamamlandı.');
  };

  const waTargets = filtered.filter((m) => selectedPhones.includes(m.phone));

  return (
    <View style={{ flex: 1, gap: 8 }}>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
        <Pressable style={styles.hdrBtn} onPress={exportVcf}>
          <Text style={styles.hdrBtnText}>📇 VCF Aktar</Text>
        </Pressable>
        <Pressable style={styles.hdrBtn} onPress={copyNumbers}>
          <Text style={styles.hdrBtnText}>📋 Numaralar</Text>
        </Pressable>
        <Pressable
          style={styles.hdrBtn}
          onPress={() =>
            Share.share({
              message: filtered.map((m) => `${m.name};${m.phone};${m.cihaz}`).join('\n'),
            })
          }
        >
          <Text style={styles.hdrBtnText}>📊 CSV İndir</Text>
        </Pressable>
      </ScrollView>

      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
        {CAMPAIGN_TEMPLATES.map((tpl) => (
          <Pressable key={tpl.label} style={styles.chip} onPress={() => setMesaj(tpl.text)}>
            <Text style={styles.chipText}>📝 {tpl.label}</Text>
          </Pressable>
        ))}
      </ScrollView>

      <TextInput
        style={[styles.input, { height: 74, paddingTop: 8 }]}
        value={mesaj}
        onChangeText={setMesaj}
        multiline
        textAlignVertical="top"
        placeholder="Mesaj şablonu..."
        placeholderTextColor={COLORS.dim}
      />

      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ flexGrow: 0 }} contentContainerStyle={{ gap: 6, paddingVertical: 2 }}>
        {['{MusteriAdi}', '{FirmaAdi}', '{SonCihaz}', '{Telefon}', '{GoogleYorumUrl}'].map((v) => (
          <Pressable key={v} style={styles.varChip} onPress={() => setMesaj((p) => `${p} ${v}`)}>
            <Text style={styles.varText}>{v}</Text>
          </Pressable>
        ))}
      </ScrollView>

      <Text style={styles.sub}>
        {mesaj.length} Karakter | {mesaj.length > 160 ? Math.ceil(mesaj.length / 153) : 1} SMS
      </Text>

      <View style={{ flexDirection: 'row', gap: 6, alignItems: 'center' }}>
        {(['Tümü', 'Cari', 'Servis'] as const).map((s) => (
          <Pressable key={s} style={[styles.chip, source === s && styles.chipActive]} onPress={() => setSource(s)}>
            <Text style={[styles.chipText, source === s && { color: COLORS.bg }]}>{s}</Text>
          </Pressable>
        ))}
        <Pressable
          style={[styles.chip, { marginLeft: 'auto' }]}
          onPress={() =>
            setSelectedPhones(
              selectedPhones.length === filtered.length ? [] : filtered.map((m) => m.phone)
            )
          }
        >
          <Text style={styles.chipText}>
            {selectedPhones.length === filtered.length && filtered.length > 0
              ? 'Seçimi Kaldır'
              : `Tümünü Seç (${filtered.length})`}
          </Text>
        </Pressable>
      </View>

      <TextInput
        style={styles.input}
        value={search}
        onChangeText={setSearch}
        placeholder="Müşteri, telefon veya cihaz ara..."
        placeholderTextColor={COLORS.dim}
      />

      {sendingSms ? (
        <View style={styles.progressCard}>
          <ActivityIndicator color={COLORS.accent} />
          <Text style={styles.rowTitle}>
            Gönderiliyor: {smsProgress.cur} / {smsProgress.total}
          </Text>
          <Pressable
            style={[styles.miniAct, { backgroundColor: COLORS.dangerSoft }]}
            onPress={() => {
              stopRef.current = true;
            }}
          >
            <Text style={{ color: COLORS.danger, fontWeight: '900' }}>Durdur</Text>
          </Pressable>
        </View>
      ) : (
        <View style={{ flexDirection: 'row', gap: 8 }}>
          <Pressable style={[styles.primaryBtn, { flex: 1 }]} onPress={startBatchSms}>
            <Text style={styles.primaryText}>Toplu SMS ({selectedPhones.length})</Text>
          </Pressable>
          <Pressable
            style={[styles.primaryBtn, { flex: 1, backgroundColor: '#16A34A' }]}
            onPress={() => {
              if (waTargets.length === 0) {
                Alert.alert('Uyarı', 'Önce müşteri seçin.');
                return;
              }
              setWaIndex(0);
              setWaOpen(true);
            }}
          >
            <Text style={[styles.primaryText, { color: '#FFF' }]}>
              WA Asistanı ({selectedPhones.length})
            </Text>
          </Pressable>
        </View>
      )}

      <FlatList
        data={filtered}
        keyExtractor={(m) => m.key}
        contentContainerStyle={{ gap: 6, paddingBottom: 24 }}
        renderItem={({ item }) => {
          const checked = selectedPhones.includes(item.phone);
          return (
            <Pressable
              style={styles.rowCard}
              onPress={() =>
                setSelectedPhones((prev) =>
                  checked ? prev.filter((x) => x !== item.phone) : [...prev, item.phone]
                )
              }
            >
              <Ionicons
                name={checked ? 'checkbox' : 'square-outline'}
                size={20}
                color={checked ? COLORS.accent : COLORS.muted}
              />
              <View style={{ flex: 1 }}>
                <Text style={styles.rowTitle}>{item.name}</Text>
                <Text style={styles.sub}>
                  {item.phone} · [{item.source}] {item.cihaz}
                </Text>
              </View>
            </Pressable>
          );
        }}
      />

      {/* WhatsApp Sıralı Asistan Modalı */}
      <Modal visible={waOpen} transparent animationType="fade" onRequestClose={() => setWaOpen(false)}>
        <View style={styles.modalBackdrop}>
          <View style={styles.modalCard}>
            <Text style={styles.modalTitle}>
              WhatsApp Gönderim Asistanı ({waIndex + 1}/{waTargets.length})
            </Text>
            {waTargets[waIndex] && (
              <>
                <Text style={styles.rowTitle}>{waTargets[waIndex].name}</Text>
                <Text style={styles.sub}>{waTargets[waIndex].phone}</Text>
                <Text style={{ color: COLORS.textSecondary, fontSize: 12 }}>
                  {formatMsg(mesaj, waTargets[waIndex])}
                </Text>
                <View style={{ flexDirection: 'row', gap: 8, marginTop: 8 }}>
                  <Pressable
                    style={[styles.primaryBtn, { flex: 1, backgroundColor: '#16A34A' }]}
                    onPress={() => {
                      const t = waTargets[waIndex];
                      openWhatsApp(t.phone, formatMsg(mesaj, t));
                      if (waIndex + 1 < waTargets.length) setWaIndex((i) => i + 1);
                      else setWaOpen(false);
                    }}
                  >
                    <Text style={[styles.primaryText, { color: '#FFF' }]}>Gönder &amp; Sonraki</Text>
                  </Pressable>
                  <Pressable
                    style={[styles.miniAct, { justifyContent: 'center' }]}
                    onPress={() =>
                      waIndex + 1 < waTargets.length ? setWaIndex((i) => i + 1) : setWaOpen(false)
                    }
                  >
                    <Text style={{ color: COLORS.muted, fontWeight: '800' }}>Atla</Text>
                  </Pressable>
                  <Pressable
                    style={[styles.miniAct, { justifyContent: 'center' }]}
                    onPress={() => setWaOpen(false)}
                  >
                    <Text style={{ color: COLORS.danger, fontWeight: '800' }}>Kapat</Text>
                  </Pressable>
                </View>
              </>
            )}
          </View>
        </View>
      </Modal>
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
  badgePill: { backgroundColor: COLORS.successSoft, borderRadius: RADIUS.pill, paddingHorizontal: 10, paddingVertical: 5 },
  badgePillText: { color: COLORS.success, fontWeight: '900', fontSize: 11 },
  hdrBtn: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingHorizontal: 10, paddingVertical: 6 },
  hdrBtnText: { color: COLORS.accent, fontWeight: '800', fontSize: 11 },
  iconBtn: { width: 32, height: 32, borderRadius: RADIUS.pill, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, alignItems: 'center', justifyContent: 'center' },
  kpiBox: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, paddingHorizontal: 12, paddingVertical: 8, alignItems: 'center' },
  kpiLbl: { color: COLORS.muted, fontSize: 9, fontWeight: '800' },
  kpiVal: { fontSize: 13.5, fontWeight: '900', marginTop: 1 },
  tabPill: { flex: 1, backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingVertical: 7, alignItems: 'center' },
  tabPillActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tabText: { color: COLORS.muted, fontWeight: '800', fontSize: 11 },
  input: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, paddingHorizontal: 12, height: 42, color: COLORS.text, fontSize: 13 },
  addBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, paddingHorizontal: 14, height: 42, justifyContent: 'center', alignItems: 'center' },
  card: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 11, gap: 3 },
  rowCard: { flexDirection: 'row', alignItems: 'center', backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.md, padding: 10, gap: 8 },
  rowTitle: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  sub: { color: COLORS.muted, fontSize: 11 },
  miniAct: { backgroundColor: COLORS.surface2, borderRadius: RADIUS.sm, paddingHorizontal: 10, paddingVertical: 6 },
  primaryBtn: { backgroundColor: COLORS.accent, borderRadius: RADIUS.md, height: 44, alignItems: 'center', justifyContent: 'center' },
  primaryText: { color: COLORS.bg, fontWeight: '900', fontSize: 13 },
  chip: { backgroundColor: COLORS.surface, borderWidth: 1, borderColor: COLORS.border, borderRadius: RADIUS.pill, paddingHorizontal: 10, paddingVertical: 6 },
  chipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  chipText: { color: COLORS.muted, fontWeight: '700', fontSize: 11 },
  varChip: { backgroundColor: COLORS.infoSoft, borderRadius: RADIUS.sm, paddingHorizontal: 8, paddingVertical: 4 },
  varText: { color: COLORS.info, fontWeight: '800', fontSize: 10.5 },
  progressCard: { flexDirection: 'row', alignItems: 'center', gap: 10, backgroundColor: COLORS.surface, borderRadius: RADIUS.md, padding: 10 },
  modalBackdrop: { flex: 1, backgroundColor: 'rgba(0,0,0,0.75)', justifyContent: 'center', padding: 18 },
  modalCard: { backgroundColor: COLORS.surface, borderRadius: RADIUS.xl, borderWidth: 1, borderColor: COLORS.border, padding: 16, gap: 8 },
  modalHeader: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 18, paddingBottom: 12, borderBottomWidth: 1, borderColor: COLORS.border },
  modalTitle: { color: COLORS.accent, fontSize: 16, fontWeight: '900' },
  switchRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', backgroundColor: COLORS.surface2, borderRadius: RADIUS.md, padding: 10 },
});

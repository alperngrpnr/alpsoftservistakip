import { useEffect, useState } from 'react';
import {
  Modal,
  Pressable,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { COLORS, RADIUS } from '../theme/obsidian';
import { DisServisSection } from './DisServisSection';
import { KategoriYonetimSection, TelefonEnvanterSection } from './KategoriTelefonSection';
import { AylikMuhasebeSection, DovizHesaplayiciSection } from './MuhasebeDovizSection';
import { RandevularSection } from './RandevularSection';
import { SubeYonetimSection, TopluSmsSection } from './SubeSmsSection';
import { VeresiyeSection } from './VeresiyeSection';
import {
  AylikMuhasebeOzetDto,
  BranchSummaryDto,
  CariListeDto,
  DisServisDto,
  KategoriDto,
  MarkaDto,
  RandevuDto,
  TelefonEnvanterDto,
  VeresiyeDebtDto,
  VeresiyeOzetDto,
} from '../types/api';

export type ModuleKind =
  | 'veresiye'
  | 'muhasebe'
  | 'disServis'
  | 'randevular'
  | 'telefon'
  | 'subeler'
  | 'doviz'
  | 'sms'
  | 'kategoriler';

interface ModulesModalProps {
  module: ModuleKind | null;
  onClose: () => void;
}

export function ModulesModal({ module, onClose }: ModulesModalProps) {
  const { session, branchVersion } = useAuth();
  // Veresiye
  const [verTab, setVerTab] = useState<'veresiye' | 'kismiOdemeler'>('veresiye');
  const [verOzet, setVerOzet] = useState<VeresiyeOzetDto>({ toplamAcikBorc: 0, buAyTahsilat: 0 });
  const [debts, setDebts] = useState<VeresiyeDebtDto[]>([]);
  const [kismiDebts, setKismiDebts] = useState<VeresiyeDebtDto[]>([]);

  // Muhasebe
  const [muhasebe, setMuhasebe] = useState<AylikMuhasebeOzetDto | null>(null);
  const [muhTop, setMuhTop] = useState<Record<string, unknown>[]>([]);
  const [muhGider, setMuhGider] = useState<Record<string, unknown>[]>([]);
  const [muhGunluk, setMuhGunluk] = useState<Record<string, unknown>[]>([]);
  const [muhCari, setMuhCari] = useState<Record<string, unknown>[]>([]);
  const [muhVer, setMuhVer] = useState<Record<string, unknown>[]>([]);
  const [muhYil, setMuhYil] = useState(new Date().getFullYear());
  const [muhAy, setMuhAy] = useState(new Date().getMonth() + 1);

  // Dış Servis & Randevular
  const [disServisler, setDisServisler] = useState<DisServisDto[]>([]);
  const [randevular, setRandevular] = useState<RandevuDto[]>([]);

  // Telefon
  const [telefonlar, setTelefonlar] = useState<TelefonEnvanterDto[]>([]);

  // Şube
  const [subeler, setSubeler] = useState<BranchSummaryDto[]>([]);
  const [subeTransferler, setSubeTransferler] = useState<Record<string, unknown>[]>([]);

  // Döviz
  const [kurlar, setKurlar] = useState<{ usd: number; eur: number; gbp: number } | null>(null);

  // SMS
  const [smsCariler, setSmsCariler] = useState<CariListeDto[]>([]);

  // Kategori/Marka/Model
  const [kategoriler, setKategoriler] = useState<KategoriDto[]>([]);
  const [markalar, setMarkalar] = useState<MarkaDto[]>([]);
  const [modeller, setModeller] = useState<{ id: number; modelAd: string; markaId: number }[]>([]);
  const [seciliMarkaId, setSeciliMarkaId] = useState<number>(0);

  const load = async () => {
    if (!module) return;
    if (module === 'veresiye') {
      const [r, kismi] = await Promise.all([api.getVeresiyeData(), api.getVeresiyeKismi()]);
      if (r.ok) {
        setDebts(r.debts);
        setVerOzet(r.ozet);
      }
      setKismiDebts(kismi);
    } else if (module === 'muhasebe') {
      const r = await api.getAylikMuhasebeDetay(muhYil, muhAy);
      if (r.ok) {
        setMuhasebe(r.ozet);
        setMuhTop(r.toptanciAlimlari);
        setMuhGider(r.digerGiderler);
        setMuhGunluk(r.gunlukKasa);
        setMuhCari(r.cariAlacaklar);
        setMuhVer(r.veresiyeAlacaklar);
      }
    } else if (module === 'disServis') {
      const r = await api.getDisServisler();
      if (r.ok) setDisServisler(r.data);
    } else if (module === 'randevular') {
      const r = await api.getRandevular();
      if (r.ok) setRandevular(r.data);
    } else if (module === 'telefon') {
      const r = await api.getTelefonEnvanter();
      if (r.ok) setTelefonlar(r.data);
    } else if (module === 'subeler') {
      const r = await api.getBranchSummaries();
      if (r.ok) {
        setSubeler(r.data);
        const tr = await api.getBranchTransfers();
        setSubeTransferler(tr);
      }
    } else if (module === 'doviz') {
      const k = await api.getExchangeRates();
      if (k) setKurlar(k);
    } else if (module === 'sms') {
      const r = await api.getCariler();
      if (r.ok) setSmsCariler(r.data);
    } else if (module === 'kategoriler') {
      const [km, mods] = await Promise.all([api.getKategoriler(), api.getModeller()]);
      setKategoriler(km.kategoriler);
      setMarkalar(km.markalar);
      setModeller(mods);
      if (km.markalar.length > 0 && seciliMarkaId === 0) {
        setSeciliMarkaId(km.markalar[0].id);
      }
    }
  };

  useEffect(() => {
    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [module, muhYil, muhAy, session?.activeBranchId, branchVersion]);

  const titles: Record<ModuleKind, string> = {
    veresiye: 'Veresiye Defteri',
    muhasebe: 'Aylık Muhasebe',
    disServis: 'Dış Servis Kayıtları',
    randevular: 'Randevular',
    telefon: 'Telefon Envanteri',
    subeler: 'Şube Yönetimi',
    doviz: 'Döviz Hesaplayıcı',
    sms: 'Toplu SMS & WhatsApp',
    kategoriler: 'Kategori, Marka & Model',
  };

  return (
    <Modal visible={Boolean(module)} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>{module ? titles[module] : ''}</Text>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>

        <View style={styles.body}>
          {/* VERESİYE & KISMİ ÖDEMELER */}
          {module === 'veresiye' && (
            <>
              <View style={{ flexDirection: 'row', gap: 6 }}>
                <Pressable
                  style={[styles.tabPill, verTab === 'veresiye' && styles.tabPillActive]}
                  onPress={() => setVerTab('veresiye')}
                >
                  <Text style={[styles.tabPillText, verTab === 'veresiye' && { color: COLORS.bg }]}>
                    Veresiye Defteri
                  </Text>
                </Pressable>
                <Pressable
                  style={[styles.tabPill, verTab === 'kismiOdemeler' && styles.tabPillActive]}
                  onPress={() => setVerTab('kismiOdemeler')}
                >
                  <Text style={[styles.tabPillText, verTab === 'kismiOdemeler' && { color: COLORS.bg }]}>
                    Kısmi Ödemeler ({kismiDebts.length})
                  </Text>
                </Pressable>
              </View>
              <VeresiyeSection
                mode={verTab}
                ozet={verOzet}
                debts={debts}
                kismiList={kismiDebts}
                onRefresh={load}
              />
            </>
          )}

          {/* AYLIK MUHASEBE */}
          {module === 'muhasebe' && muhasebe && (
            <AylikMuhasebeSection
              yil={muhYil}
              ay={muhAy}
              onChangePeriod={(y, m) => {
                setMuhYil(y);
                setMuhAy(m);
              }}
              ozet={muhasebe}
              toptanciAlimlari={muhTop}
              digerGiderler={muhGider}
              gunlukKasa={muhGunluk}
              cariAlacaklar={muhCari}
              veresiyeAlacaklar={muhVer}
              onRefresh={load}
            />
          )}

          {/* TELEFON ENVANTERİ */}
          {module === 'telefon' && (
            <TelefonEnvanterSection telefonlar={telefonlar} onRefresh={load} />
          )}

          {/* DIŞ SERVİS */}
          {module === 'disServis' && (
            <DisServisSection list={disServisler} onRefresh={load} />
          )}

          {/* RANDEVULAR */}
          {module === 'randevular' && (
            <RandevularSection list={randevular} onRefresh={load} />
          )}

          {/* ŞUBE YÖNETİMİ */}
          {module === 'subeler' && (
            <SubeYonetimSection
              subeler={subeler}
              transferler={subeTransferler}
              onRefresh={load}
            />
          )}

          {/* DÖVİZ HESAPLAYICI */}
          {module === 'doviz' && kurlar && (
            <DovizHesaplayiciSection rates={kurlar} onRefresh={load} />
          )}

          {/* TOPLU SMS */}
          {module === 'sms' && <TopluSmsSection cariler={smsCariler} />}

          {/* KATEGORİ, MARKA, MODEL */}
          {module === 'kategoriler' && (
            <KategoriYonetimSection
              kategoriler={kategoriler}
              markalar={markalar}
              modeller={modeller}
              onRefresh={load}
            />
          )}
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
  title: { color: COLORS.text, fontSize: 19, fontWeight: '900' },
  body: { flex: 1, padding: 16, gap: 10 },
  banner: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.borderStrong,
    borderRadius: RADIUS.lg,
    padding: 14,
    gap: 4,
  },
  bannerLabel: { color: COLORS.accent, fontSize: 11, fontWeight: '800' },
  bannerVal: { color: COLORS.text, fontSize: 24, fontWeight: '900' },
  card: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    padding: 13,
    marginBottom: 8,
  },
  cTitle: { color: COLORS.text, fontWeight: '700', fontSize: 13.5 },
  cSub: { color: COLORS.muted, fontSize: 11.5, marginTop: 2 },
  cVal: { color: COLORS.accent, fontWeight: '800', fontSize: 14 },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 44,
    color: COLORS.text,
  },
  btn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
  btnText: { color: COLORS.bg, fontWeight: '800', fontSize: 13.5 },
  tabPill: {
    flex: 1,
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.sm,
    paddingVertical: 8,
    alignItems: 'center',
  },
  tabPillActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tabPillText: { color: COLORS.muted, fontWeight: '800', fontSize: 12 },
});

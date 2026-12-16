import React, { useEffect, useRef, useState } from 'react';
import { Animated, Image, StyleSheet, Text, TextInput, View } from 'react-native';
import { StatusBar } from 'expo-status-bar';
import { LinearGradient } from 'expo-linear-gradient';
import * as SplashScreen from 'expo-splash-screen';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { checkAppUpdate } from './src/utils/updateCheck';
import { AuthProvider, useAuth } from './src/context/AuthContext';
import { FloatingTabBar, TabKey } from './src/components/FloatingTabBar';
import { LoginScreen } from './src/screens/LoginScreen';
import { DashboardScreen } from './src/screens/DashboardScreen';
import { ServislerScreen } from './src/screens/ServislerScreen';
import { KasaScreen } from './src/screens/KasaScreen';
import { StokScreen } from './src/screens/StokScreen';
import { YonetimScreen } from './src/screens/YonetimScreen';
import { COLORS, RADIUS } from './src/theme/obsidian';

SplashScreen.preventAutoHideAsync().catch(() => {});

// Farklı telefonlarda sistem font büyütmesinin kart/buton hizasını bozmasını önle
const textAny = Text as unknown as { defaultProps?: Record<string, unknown> };
textAny.defaultProps = { ...(textAny.defaultProps ?? {}), maxFontSizeMultiplier: 1.15 };
const inputAny = TextInput as unknown as { defaultProps?: Record<string, unknown> };
inputAny.defaultProps = { ...(inputAny.defaultProps ?? {}), maxFontSizeMultiplier: 1.15 };

function SplashView({ statusText }: { statusText: string }) {
  const progress = useRef(new Animated.Value(0.25)).current;

  useEffect(() => {
    Animated.loop(
      Animated.sequence([
        Animated.timing(progress, {
          toValue: 0.92,
          duration: 900,
          useNativeDriver: false,
        }),
        Animated.timing(progress, {
          toValue: 0.35,
          duration: 900,
          useNativeDriver: false,
        }),
      ])
    ).start();
  }, [progress]);

  const widthInterpolated = progress.interpolate({
    inputRange: [0, 1],
    outputRange: ['0%', '100%'],
  });

  return (
    <LinearGradient
      colors={[COLORS.bgGradTop, COLORS.bgGradBottom]}
      style={styles.loader}
    >
      <View style={styles.splashBadge}>
        <Image
          source={require('./assets/icon.png')}
          style={{ width: 82, height: 82, borderRadius: 24 }}
          resizeMode="cover"
        />
      </View>
      <Text style={styles.splashTitle}>AlpSoft ERP</Text>
      <Text style={styles.splashSub}>Başlatılıyor...</Text>
      <View style={styles.progressTrack}>
        <Animated.View style={[styles.progressFill, { width: widthInterpolated }]} />
      </View>
      <Text style={styles.splashStatus}>{statusText}</Text>
    </LinearGradient>
  );
}

function AppRoot() {
  const { session, initializing, initStatus } = useAuth();
  const [activeTab, setActiveTab] = useState<TabKey>('dashboard');
  const [pendingCount, setPendingCount] = useState(0);
  const [servisFilter, setServisFilter] = useState<string>('Tümü');
  const [stokInitialTab, setStokInitialTab] = useState<'stok' | 'alim' | 'satis'>('stok');
  const [yonetimInitial, setYonetimInitial] = useState<'none' | 'toptanci' | 'personel' | 'ayarlar'>('none');
  const [visitedTabs, setVisitedTabs] = useState<Record<TabKey, boolean>>({
    dashboard: true,
    servisler: false,
    kasa: false,
    stok: false,
    yonetim: false,
  });

  const selectTab = (tab: TabKey) => {
    setVisitedTabs((prev) => (prev[tab] ? prev : { ...prev, [tab]: true }));
    setActiveTab(tab);
  };

  useEffect(() => {
    if (!initializing) {
      SplashScreen.hideAsync().catch(() => {});
      checkAppUpdate(true);
    }
  }, [initializing]);

  if (initializing) {
    return <SplashView statusText={initStatus} />;
  }

  if (!session) {
    return <LoginScreen />;
  }

  return (
    <LinearGradient
      colors={[COLORS.bgGradTop, COLORS.bgGradBottom]}
      style={styles.root}
    >
      <SafeAreaView style={styles.root} edges={['top']}>
        <View style={styles.root}>
          <View style={{ flex: 1, display: activeTab === 'dashboard' ? 'flex' : 'none' }}>
            <DashboardScreen
              onNavigateTab={(tab, opts) => {
                if (opts?.servisFilter) setServisFilter(opts.servisFilter);
                if (opts?.stokTab) setStokInitialTab(opts.stokTab);
                if (opts?.yonetimSection) setYonetimInitial(opts.yonetimSection);
                selectTab(tab);
              }}
              onPendingCountChange={setPendingCount}
            />
          </View>
          {visitedTabs.servisler && (
            <View style={{ flex: 1, display: activeTab === 'servisler' ? 'flex' : 'none' }}>
              <ServislerScreen initialFilter={servisFilter} />
            </View>
          )}
          {visitedTabs.kasa && (
            <View style={{ flex: 1, display: activeTab === 'kasa' ? 'flex' : 'none' }}>
              <KasaScreen />
            </View>
          )}
          {visitedTabs.stok && (
            <View style={{ flex: 1, display: activeTab === 'stok' ? 'flex' : 'none' }}>
              <StokScreen initialSubTab={stokInitialTab} />
            </View>
          )}
          {visitedTabs.yonetim && (
            <View style={{ flex: 1, display: activeTab === 'yonetim' ? 'flex' : 'none' }}>
              <YonetimScreen
                initialSection={yonetimInitial}
                onSectionHandled={() => setYonetimInitial('none')}
              />
            </View>
          )}
        </View>
      </SafeAreaView>
      <FloatingTabBar
        activeTab={activeTab}
        onSelect={selectTab}
        pendingCount={pendingCount}
      />
    </LinearGradient>
  );
}

export default function App() {
  return (
    <SafeAreaProvider>
      <AuthProvider>
        <StatusBar style="light" />
        <AppRoot />
      </AuthProvider>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  loader: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 32,
    gap: 10,
  },
  splashBadge: {
    width: 78,
    height: 78,
    borderRadius: 24,
    backgroundColor: '#FFC700',
    overflow: 'hidden',
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 6,
  },
  splashTitle: {
    color: COLORS.text,
    fontSize: 28,
    fontWeight: '900',
    letterSpacing: 0.5,
  },
  splashSub: {
    color: COLORS.accent,
    fontSize: 13,
    fontWeight: '700',
  },
  progressTrack: {
    width: '72%',
    height: 6,
    borderRadius: RADIUS.pill,
    backgroundColor: COLORS.surface2,
    overflow: 'hidden',
    marginTop: 8,
  },
  progressFill: {
    height: '100%',
    borderRadius: RADIUS.pill,
    backgroundColor: COLORS.accent,
  },
  splashStatus: {
    color: COLORS.muted,
    fontSize: 12,
    marginTop: 4,
    textAlign: 'center',
  },
});

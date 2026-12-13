import { useEffect, useState } from 'react';
import {
  Animated,
  LayoutChangeEvent,
  Pressable,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAuth } from '../context/AuthContext';
import { useI18n } from '../services/i18n';
import { COLORS } from '../theme/obsidian';

export type TabKey = 'dashboard' | 'servisler' | 'kasa' | 'stok' | 'yonetim';

interface TabItem {
  key: TabKey;
  labelKey: string;
  permKey?: string;
  icon: keyof typeof Ionicons.glyphMap;
  activeIcon: keyof typeof Ionicons.glyphMap;
}

const ALL_TABS: TabItem[] = [
  { key: 'dashboard', labelKey: 'panel', icon: 'grid-outline', activeIcon: 'grid' },
  {
    key: 'servisler',
    labelKey: 'servisler',
    permKey: 'Kayitlar',
    icon: 'construct-outline',
    activeIcon: 'construct',
  },
  { key: 'kasa', labelKey: 'kasa', permKey: 'KasaTakibi', icon: 'wallet-outline', activeIcon: 'wallet' },
  { key: 'stok', labelKey: 'stok', permKey: 'StokTakibi', icon: 'cube-outline', activeIcon: 'cube' },
  {
    key: 'yonetim',
    labelKey: 'yonetim',
    icon: 'person-outline',
    activeIcon: 'person',
  },
];

interface FloatingTabBarProps {
  activeTab: TabKey;
  onSelect: (tab: TabKey) => void;
  pendingCount?: number;
}

export function FloatingTabBar({
  activeTab,
  onSelect,
  pendingCount = 0,
}: FloatingTabBarProps) {
  const insets = useSafeAreaInsets();
  const { hasPermission } = useAuth();
  const { t } = useI18n();
  const [gridWidth, setGridWidth] = useState(0);
  const [slideAnim] = useState(() => new Animated.Value(0));

  const visibleTabs = ALL_TABS.filter(
    (tab) => !tab.permKey || hasPermission(tab.permKey)
  );

  const activeIndex = Math.max(
    0,
    visibleTabs.findIndex((tItem) => tItem.key === activeTab)
  );
  const tabWidth = gridWidth > 0 ? gridWidth / Math.max(1, visibleTabs.length) : 0;

  useEffect(() => {
    if (tabWidth <= 0) return;
    Animated.spring(slideAnim, {
      toValue: activeIndex * tabWidth,
      useNativeDriver: true,
      tension: 120,
      friction: 14,
    }).start();
  }, [activeIndex, tabWidth, slideAnim]);

  const onLayout = (e: LayoutChangeEvent) => {
    setGridWidth(e.nativeEvent.layout.width);
  };

  return (
    <View
      pointerEvents="box-none"
      style={[
        styles.wrapper,
        { paddingBottom: Math.max(insets.bottom, 12) },
      ]}
    >
      <LinearGradient
        colors={['#F2131D33', '#FA0A101E']}
        style={styles.pillContainer}
      >
        <View style={styles.tabsRow} onLayout={onLayout}>
          {tabWidth > 0 && (
            <Animated.View
              pointerEvents="none"
              style={[
                styles.indicator,
                {
                  width: tabWidth - 4,
                  transform: [{ translateX: slideAnim }],
                },
              ]}
            >
              <View style={styles.topAccentBar} />
            </Animated.View>
          )}

          {visibleTabs.map((tab) => {
            const active = tab.key === activeTab;
            return (
              <Pressable
                key={tab.key}
                style={styles.tabBtn}
                onPress={() => onSelect(tab.key)}
              >
                <View style={styles.iconWrap}>
                  <Ionicons
                    name={active ? tab.activeIcon : tab.icon}
                    size={19}
                    color={active ? COLORS.accent : COLORS.muted}
                  />
                  {tab.key === 'servisler' && pendingCount > 0 && (
                    <View style={styles.badge}>
                      <Text style={styles.badgeText}>
                        {pendingCount > 99 ? '99+' : pendingCount}
                      </Text>
                    </View>
                  )}
                </View>
                <Text
                  numberOfLines={1}
                  style={[
                    styles.label,
                    { color: active ? COLORS.accent : COLORS.muted },
                  ]}
                >
                  {t(tab.labelKey)}
                </Text>
              </Pressable>
            );
          })}
        </View>
      </LinearGradient>
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: {
    position: 'absolute',
    left: 14,
    right: 14,
    bottom: 0,
  },
  pillContainer: {
    borderRadius: 28,
    borderWidth: 1,
    borderColor: 'rgba(255,255,255,0.18)',
    paddingHorizontal: 6,
    paddingVertical: 6,
    backgroundColor: '#0D1424',
    shadowColor: '#000',
    shadowOffset: { width: 0, height: 10 },
    shadowOpacity: 0.55,
    shadowRadius: 20,
    elevation: 16,
  },
  tabsRow: {
    flexDirection: 'row',
    alignItems: 'center',
    position: 'relative',
  },
  indicator: {
    position: 'absolute',
    top: 0,
    bottom: 0,
    left: 2,
    borderRadius: 21,
    backgroundColor: 'rgba(255, 208, 38, 0.16)',
    borderWidth: 1,
    borderColor: 'rgba(255, 208, 38, 0.35)',
    alignItems: 'center',
  },
  topAccentBar: {
    width: 22,
    height: 2.5,
    borderRadius: 2,
    backgroundColor: COLORS.accent,
    marginTop: 2,
  },
  tabBtn: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    paddingVertical: 7,
    gap: 3,
  },
  iconWrap: {
    position: 'relative',
    width: 28,
    height: 20,
    alignItems: 'center',
    justifyContent: 'center',
  },
  badge: {
    position: 'absolute',
    top: -4,
    right: -6,
    minWidth: 16,
    height: 16,
    borderRadius: 8,
    backgroundColor: COLORS.danger,
    borderWidth: 1.5,
    borderColor: '#0D1424',
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 3,
  },
  badgeText: {
    color: '#FFF',
    fontSize: 8.5,
    fontWeight: '700',
  },
  label: {
    fontSize: 10,
    fontWeight: '700',
  },
});

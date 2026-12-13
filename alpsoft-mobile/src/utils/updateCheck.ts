import { Alert, Linking, Platform } from 'react-native';
import appConfig from '../../app.json';

const MANIFEST_URL = 'https://alpsoftservistakip.com/updates/android-version.json';
const PLAY_STORE_URL =
  'https://play.google.com/store/apps/details?id=com.alpsoft.alpsofterpservisyonetim';

let checkedThisSession = false;

interface UpdateManifest {
  versionCode?: number;
  versionName?: string;
  playStoreVersionCode?: number;
  playStoreVersionName?: string;
  apkUrl?: string;
  notes?: string;
  forceUpdate?: boolean;
}

export const CURRENT_VERSION_NAME: string = appConfig.expo?.version || '2.14.0';
export const CURRENT_VERSION_CODE: number = Number(
  appConfig.expo?.android?.versionCode ?? 40
);

export async function checkAppUpdate(silentIfLatest = true): Promise<void> {
  if (silentIfLatest && checkedThisSession) return;
  checkedThisSession = true;

  try {
    const res = await fetch(`${MANIFEST_URL}?t=${Date.now()}`, {
      headers: { Accept: 'application/json' },
    });
    if (!res.ok) {
      if (!silentIfLatest) {
        Alert.alert('Güncelleme', 'Güncelleme sunucusuna ulaşılamadı.');
      }
      return;
    }
    const manifest = (await res.json()) as UpdateManifest;
    const targetCode =
      Platform.OS === 'android' && manifest.playStoreVersionCode && manifest.playStoreVersionCode > 0
        ? manifest.playStoreVersionCode
        : Number(manifest.versionCode || 0);
    const targetName =
      (Platform.OS === 'android' && manifest.playStoreVersionName) ||
      manifest.versionName ||
      '';

    if (!targetCode || targetCode <= CURRENT_VERSION_CODE) {
      if (!silentIfLatest) {
        Alert.alert(
          'Güncelsiniz',
          `Zaten en güncel sürümü (v${CURRENT_VERSION_NAME}) kullanıyorsunuz.`
        );
      }
      return;
    }

    const notesText = manifest.notes ? `\n\nYenilikler:\n${manifest.notes}` : '';
    const msg = `Yeni sürüm mevcut: v${targetName || targetCode}\nMevcut sürüm: v${CURRENT_VERSION_NAME}${notesText}`;
    const targetUrl =
      Platform.OS === 'android'
        ? manifest.apkUrl || PLAY_STORE_URL
        : PLAY_STORE_URL;

    const buttons = manifest.forceUpdate
      ? [
          {
            text: 'Güncelle',
            onPress: () => Linking.openURL(targetUrl).catch(() => {}),
          },
        ]
      : [
          { text: 'Daha Sonra', style: 'cancel' as const },
          {
            text: 'Güncelle',
            onPress: () => Linking.openURL(targetUrl).catch(() => {}),
          },
        ];

    Alert.alert('Yeni Güncelleme Mevcut', msg, buttons, {
      cancelable: !manifest.forceUpdate,
    });
  } catch {
    if (!silentIfLatest) {
      Alert.alert('Güncelleme', 'Güncelleme kontrolü sırasında bağlantı hatası oluştu.');
    }
  }
}

import { Alert, Linking, Share } from 'react-native';
import * as Print from 'expo-print';
import * as Sharing from 'expo-sharing';

/**
 * Formats Turkish/international phone numbers into 905xxxxxxxxx for wa.me links.
 * Returns empty string if fewer than 10 digits.
 */
export function formatWhatsAppPhone(raw: string): string {
  let digits = (raw || '').replace(/\D/g, '');
  if (digits.startsWith('00')) digits = digits.slice(2);
  if (digits.length === 10 && digits.startsWith('5')) {
    return `90${digits}`;
  }
  if (digits.length === 11 && digits.startsWith('0')) {
    return `9${digits}`;
  }
  if (digits.length >= 12 && digits.startsWith('90')) {
    return digits;
  }
  return digits.length >= 10 ? (digits.startsWith('90') ? digits : `90${digits.slice(-10)}`) : '';
}

export function openWhatsApp(rawPhone: string, message: string): void {
  const phone = formatWhatsAppPhone(rawPhone);
  if (!phone) {
    Alert.alert('Eksik Bilgi', 'Geçerli bir telefon numarası bulunamadı.');
    return;
  }
  Linking.openURL(`https://wa.me/${phone}?text=${encodeURIComponent(message)}`).catch(() =>
    Alert.alert('Hata', 'WhatsApp uygulaması açılamadı.')
  );
}

export function openPhoneDialer(rawPhone: string): void {
  const digits = (rawPhone || '').replace(/[^\d+]/g, '');
  if (!digits) {
    Alert.alert('Eksik Bilgi', 'Telefon numarası bulunamadı.');
    return;
  }
  Linking.openURL(`tel:${digits}`).catch(() =>
    Alert.alert('Hata', 'Arama ekranı açılamadı.')
  );
}

export async function sharePdfFromHtml(html: string, fallbackText: string): Promise<void> {
  try {
    const { uri } = await Print.printToFileAsync({ html });
    const canShare = await Sharing.isAvailableAsync();
    if (canShare) {
      await Sharing.shareAsync(uri, {
        mimeType: 'application/pdf',
        dialogTitle: 'PDF Belgesini Paylaş / Yazdır',
        UTI: 'com.adobe.pdf',
      });
      return;
    }
  } catch {
    // Fallback to plain text share if PDF engine unavailable
  }
  await Share.share({ message: fallbackText });
}

export function escapeHtml(str: string): string {
  return (str || '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

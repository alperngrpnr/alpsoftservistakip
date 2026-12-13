import React, { useEffect, useState } from 'react';
import {
  Alert,
  Modal,
  Pressable,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { CameraView, useCameraPermissions } from 'expo-camera';
import { Ionicons } from '@expo/vector-icons';
import { COLORS, RADIUS } from '../theme/obsidian';

interface BarcodeModalProps {
  visible: boolean;
  onClose: () => void;
  onScanned: (code: string) => void;
}

export function BarcodeModal({
  visible,
  onClose,
  onScanned,
}: BarcodeModalProps) {
  const [permission, requestPermission] = useCameraPermissions();
  const [torchOn, setTorchOn] = useState(false);
  const [scanned, setScanned] = useState(false);
  const [manualMode, setManualMode] = useState(false);
  const [manualCode, setManualCode] = useState('');

  useEffect(() => {
    if (visible) {
      setScanned(false);
      setTorchOn(false);
      setManualMode(false);
      setManualCode('');
      if (!permission?.granted) {
        requestPermission();
      }
    }
  }, [visible, permission?.granted, requestPermission]);

  const handleBarcode = ({ data }: { data: string }) => {
    if (scanned || !data) return;
    setScanned(true);
    setTorchOn(false);
    onScanned(data.trim());
    onClose();
  };

  const submitManual = () => {
    if (!manualCode.trim()) {
      Alert.alert('Uyarı', 'Lütfen bir barkod veya seri no girin.');
      return;
    }
    onScanned(manualCode.trim());
    onClose();
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.container}>
        {permission?.granted && !manualMode ? (
          <CameraView
            style={StyleSheet.absoluteFill}
            facing="back"
            enableTorch={torchOn}
            onBarcodeScanned={scanned ? undefined : handleBarcode}
            barcodeScannerSettings={{
              barcodeTypes: [
                'ean13',
                'ean8',
                'upc_a',
                'upc_e',
                'code128',
                'code39',
                'qr',
              ],
            }}
          />
        ) : (
          <View style={styles.centerFallback}>
            <Ionicons name="barcode-outline" size={48} color={COLORS.accent} />
            <Text style={styles.fallbackTitle}>
              {manualMode ? 'Elle Barkod Girişi' : 'Kamera İzni Gerekli'}
            </Text>
            {!manualMode && (
              <Pressable style={styles.primaryBtn} onPress={requestPermission}>
                <Text style={styles.primaryBtnText}>Kamera İzni Ver</Text>
              </Pressable>
            )}
            {manualMode && (
              <View style={styles.manualBox}>
                <TextInput
                  style={styles.input}
                  value={manualCode}
                  onChangeText={setManualCode}
                  placeholder="Barkod veya seri no yazın..."
                  placeholderTextColor={COLORS.dim}
                  autoFocus
                />
                <Pressable style={styles.primaryBtn} onPress={submitManual}>
                  <Text style={styles.primaryBtnText}>Uygula</Text>
                </Pressable>
              </View>
            )}
          </View>
        )}

        <View style={styles.topBar}>
          <View style={styles.dot} />
          <Text style={styles.statusText}>
            {permission?.granted && !manualMode
              ? 'Kamera Aktif · Barkod Taranıyor'
              : 'Barkod Okuyucu'}
          </Text>
        </View>

        {!manualMode && permission?.granted && <View style={styles.targetBox} />}

        <View style={styles.bottomCard}>
          <Text style={styles.hint}>
            Barkod veya QR kodu sarı çerçevenin içine hizalayın
          </Text>
          <View style={styles.actionsRow}>
            <Pressable
              style={[styles.ctrlBtn, torchOn && styles.ctrlBtnActive]}
              onPress={() => setTorchOn((prev) => !prev)}
            >
              <Ionicons
                name={torchOn ? 'flash' : 'flash-outline'}
                size={18}
                color={torchOn ? COLORS.bg : '#FFF'}
              />
              <Text
                style={[styles.ctrlText, torchOn && { color: COLORS.bg }]}
              >
                {torchOn ? 'Flaş Açık' : 'Flaş'}
              </Text>
            </Pressable>

            <Pressable
              style={[styles.ctrlBtn, { backgroundColor: COLORS.accent }]}
              onPress={() => setManualMode((prev) => !prev)}
            >
              <Text style={[styles.ctrlText, { color: COLORS.bg }]}>
                {manualMode ? 'Kamera' : 'Elle Gir'}
              </Text>
            </Pressable>

            <Pressable
              style={[styles.ctrlBtn, { backgroundColor: COLORS.danger }]}
              onPress={() => {
                setTorchOn(false);
                onClose();
              }}
            >
              <Text style={styles.ctrlText}>Kapat</Text>
            </Pressable>
          </View>
        </View>
      </View>
    </Modal>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#060913',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingTop: 56,
    paddingBottom: 34,
    paddingHorizontal: 18,
  },
  topBar: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    backgroundColor: 'rgba(13,20,36,0.88)',
    borderWidth: 1,
    borderColor: 'rgba(255,255,255,0.18)',
    borderRadius: 16,
    paddingHorizontal: 14,
    paddingVertical: 10,
  },
  dot: {
    width: 8,
    height: 8,
    borderRadius: 4,
    backgroundColor: COLORS.accent,
  },
  statusText: {
    color: '#FFF',
    fontSize: 13,
    fontWeight: '700',
  },
  targetBox: {
    width: 268,
    height: 168,
    borderRadius: 20,
    borderWidth: 2.5,
    borderColor: COLORS.accent,
    backgroundColor: 'transparent',
  },
  centerFallback: {
    alignItems: 'center',
    justifyContent: 'center',
    gap: 12,
    width: '100%',
  },
  fallbackTitle: {
    color: COLORS.text,
    fontSize: 16,
    fontWeight: '700',
  },
  manualBox: {
    width: '100%',
    gap: 10,
  },
  input: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 14,
    paddingVertical: 12,
    color: COLORS.text,
    fontSize: 15,
  },
  primaryBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    paddingHorizontal: 20,
    paddingVertical: 12,
    alignItems: 'center',
  },
  primaryBtnText: {
    color: COLORS.bg,
    fontWeight: '800',
    fontSize: 14,
  },
  bottomCard: {
    width: '100%',
    backgroundColor: 'rgba(13,20,36,0.92)',
    borderWidth: 1,
    borderColor: 'rgba(255,255,255,0.18)',
    borderRadius: 20,
    padding: 16,
    gap: 12,
  },
  hint: {
    color: '#E2E8F0',
    fontSize: 12.5,
    fontWeight: '600',
    textAlign: 'center',
  },
  actionsRow: {
    flexDirection: 'row',
    gap: 8,
  },
  ctrlBtn: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 6,
    backgroundColor: 'rgba(255,255,255,0.12)',
    borderRadius: 12,
    paddingVertical: 12,
  },
  ctrlBtnActive: {
    backgroundColor: COLORS.accent,
  },
  ctrlText: {
    color: '#FFF',
    fontWeight: '800',
    fontSize: 13,
  },
});

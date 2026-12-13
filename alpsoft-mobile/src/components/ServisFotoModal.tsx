import React, { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Image,
  Modal,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import AsyncStorage from '@react-native-async-storage/async-storage';
import { CameraView, useCameraPermissions } from 'expo-camera';
import { Ionicons } from '@expo/vector-icons';
import { COLORS, RADIUS } from '../theme/obsidian';

export interface ServisFotoItem {
  id: string;
  etiket: string;
  base64: string;
  tarih: string;
}

const PHOTO_TAGS = ['Ön Yüz', 'Arka Yüz', 'Hasar Detayı', 'IMEI / Etiket', 'Fatura / Belge'];

interface ServisFotoModalProps {
  visible: boolean;
  servisId: number;
  title?: string;
  onClose: () => void;
}

export function ServisFotoModal({
  visible,
  servisId,
  title,
  onClose,
}: ServisFotoModalProps) {
  const [permission, requestPermission] = useCameraPermissions();
  const [photos, setPhotos] = useState<ServisFotoItem[]>([]);
  const [cameraOpen, setCameraOpen] = useState(false);
  const [etiket, setEtiket] = useState(PHOTO_TAGS[0]);
  const [taking, setTaking] = useState(false);
  const [zoomPhoto, setZoomPhoto] = useState<ServisFotoItem | null>(null);
  const camRef = useRef<React.ComponentRef<typeof CameraView>>(null);

  const storageKey = `alpsoft_servis_photos_${servisId}`;

  useEffect(() => {
    if (!visible || !servisId) return;
    (async () => {
      try {
        const raw = await AsyncStorage.getItem(storageKey);
        if (raw) setPhotos(JSON.parse(raw));
        else setPhotos([]);
      } catch {
        setPhotos([]);
      }
    })();
  }, [visible, servisId, storageKey]);

  const persistPhotos = async (next: ServisFotoItem[]) => {
    setPhotos(next);
    try {
      await AsyncStorage.setItem(storageKey, JSON.stringify(next));
    } catch {}
  };

  const openCamera = async () => {
    if (!permission?.granted) {
      const res = await requestPermission();
      if (!res.granted) {
        Alert.alert('Kamera İzni', 'Fotoğraf çekebilmek için kamera izni gereklidir.');
        return;
      }
    }
    setCameraOpen(true);
  };

  const capturePhoto = async () => {
    if (!camRef.current || taking) return;
    setTaking(true);
    try {
      const pic = await camRef.current.takePictureAsync({
        base64: true,
        quality: 0.55,
      });
      if (pic?.base64) {
        const item: ServisFotoItem = {
          id: `${Date.now()}`,
          etiket,
          base64: pic.base64,
          tarih: new Date().toLocaleString('tr-TR'),
        };
        await persistPhotos([item, ...photos]);
        setCameraOpen(false);
      }
    } catch (e: unknown) {
      Alert.alert('Hata', e instanceof Error ? e.message : 'Fotoğraf çekilemedi.');
    }
    setTaking(false);
  };

  const removePhoto = (id: string) => {
    Alert.alert('Fotoğrafı Sil', 'Bu fotoğraf silinsin mi?', [
      { text: 'İptal', style: 'cancel' },
      {
        text: 'Sil',
        style: 'destructive',
        onPress: () => persistPhotos(photos.filter((p) => p.id !== id)),
      },
    ]);
  };

  return (
    <Modal visible={visible} animationType="slide" onRequestClose={onClose}>
      <View style={styles.root}>
        <View style={styles.header}>
          <Text style={styles.title}>{title || `SRV-${String(servisId).padStart(6, '0')} Fotoğrafları`}</Text>
          <Pressable onPress={onClose}>
            <Ionicons name="close" size={24} color={COLORS.muted} />
          </Pressable>
        </View>

        {cameraOpen ? (
          <View style={{ flex: 1 }}>
            <CameraView ref={camRef} style={{ flex: 1 }} facing="back" />
            <View style={styles.camControls}>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
                {PHOTO_TAGS.map((tag) => (
                  <Pressable
                    key={tag}
                    style={[styles.tagChip, etiket === tag && styles.tagChipActive]}
                    onPress={() => setEtiket(tag)}
                  >
                    <Text style={[styles.tagText, etiket === tag && { color: COLORS.bg }]}>
                      {tag}
                    </Text>
                  </Pressable>
                ))}
              </ScrollView>
              <View style={styles.camBtnRow}>
                <Pressable style={styles.cancelCamBtn} onPress={() => setCameraOpen(false)}>
                  <Text style={{ color: COLORS.text, fontWeight: '800' }}>İptal</Text>
                </Pressable>
                <Pressable style={styles.shutterBtn} onPress={capturePhoto} disabled={taking}>
                  {taking ? (
                    <ActivityIndicator color={COLORS.bg} />
                  ) : (
                    <>
                      <Ionicons name="camera" size={20} color={COLORS.bg} />
                      <Text style={{ color: COLORS.bg, fontWeight: '900' }}>Fotoğraf Çek</Text>
                    </>
                  )}
                </Pressable>
              </View>
            </View>
          </View>
        ) : (
          <ScrollView contentContainerStyle={styles.body}>
            <Pressable style={styles.addPhotoBtn} onPress={openCamera}>
              <Ionicons name="camera-outline" size={22} color={COLORS.bg} />
              <Text style={styles.addPhotoText}>Kameradan Cihaz / Belge Fotoğrafı Çek</Text>
            </Pressable>

            {photos.length === 0 ? (
              <View style={styles.emptyBox}>
                <Ionicons name="images-outline" size={40} color={COLORS.dim} />
                <Text style={styles.emptyText}>Henüz kayıtlı cihaz fotoğrafı yok.</Text>
              </View>
            ) : (
              <View style={styles.grid}>
                {photos.map((p) => (
                  <Pressable
                    key={p.id}
                    style={styles.photoCard}
                    onPress={() => setZoomPhoto(p)}
                  >
                    <Image
                      source={{ uri: `data:image/jpeg;base64,${p.base64}` }}
                      style={styles.thumb}
                      resizeMode="cover"
                    />
                    <View style={styles.photoFooter}>
                      <View style={{ flex: 1 }}>
                        <Text style={styles.photoTag}>{p.etiket}</Text>
                        <Text style={styles.photoDate}>{p.tarih}</Text>
                      </View>
                      <Pressable onPress={() => removePhoto(p.id)} style={{ padding: 4 }}>
                        <Ionicons name="trash-outline" size={18} color={COLORS.danger} />
                      </Pressable>
                    </View>
                  </Pressable>
                ))}
              </View>
            )}
          </ScrollView>
        )}

        <Modal
          visible={Boolean(zoomPhoto)}
          transparent
          animationType="fade"
          onRequestClose={() => setZoomPhoto(null)}
        >
          <View style={styles.zoomBackdrop}>
            <View style={styles.zoomHeader}>
              <Text style={styles.zoomTitle}>
                {zoomPhoto?.etiket} · {zoomPhoto?.tarih}
              </Text>
              <Pressable onPress={() => setZoomPhoto(null)}>
                <Ionicons name="close-circle" size={30} color="#FFFFFF" />
              </Pressable>
            </View>
            {zoomPhoto && (
              <Image
                source={{ uri: `data:image/jpeg;base64,${zoomPhoto.base64}` }}
                style={styles.zoomImage}
                resizeMode="contain"
              />
            )}
          </View>
        </Modal>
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
  body: { padding: 16, gap: 14, paddingBottom: 36 },
  addPhotoBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 50,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  addPhotoText: { color: COLORS.bg, fontWeight: '900', fontSize: 13.5 },
  emptyBox: { alignItems: 'center', paddingVertical: 50, gap: 8 },
  emptyText: { color: COLORS.muted, fontSize: 13 },
  grid: { gap: 12 },
  photoCard: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.lg,
    overflow: 'hidden',
  },
  thumb: { width: '100%', height: 210, backgroundColor: '#000' },
  photoFooter: {
    flexDirection: 'row',
    alignItems: 'center',
    padding: 12,
    gap: 8,
  },
  photoTag: { color: COLORS.text, fontWeight: '800', fontSize: 13.5 },
  photoDate: { color: COLORS.muted, fontSize: 11 },
  camControls: {
    backgroundColor: COLORS.bg,
    padding: 14,
    gap: 12,
    borderTopWidth: 1,
    borderColor: COLORS.border,
  },
  tagChip: {
    backgroundColor: COLORS.surface,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.pill,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  tagChipActive: { backgroundColor: COLORS.accent, borderColor: COLORS.accent },
  tagText: { color: COLORS.text, fontWeight: '700', fontSize: 12 },
  camBtnRow: { flexDirection: 'row', gap: 10 },
  cancelCamBtn: {
    flex: 1,
    height: 48,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.surface,
    alignItems: 'center',
    justifyContent: 'center',
  },
  shutterBtn: {
    flex: 2,
    height: 48,
    borderRadius: RADIUS.md,
    backgroundColor: COLORS.accent,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  zoomBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.94)',
    paddingTop: 52,
    paddingHorizontal: 16,
    paddingBottom: 24,
  },
  zoomHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 12,
  },
  zoomTitle: { color: '#FFFFFF', fontWeight: '800', fontSize: 14 },
  zoomImage: { flex: 1, width: '100%' },
});

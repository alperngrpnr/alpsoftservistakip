import React, { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Image,
  KeyboardAvoidingView,
  Modal,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';
import * as LocalAuthentication from 'expo-local-authentication';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '../context/AuthContext';
import * as api from '../services/api';
import { LANG_LABELS, useI18n } from '../services/i18n';
import { COLORS, RADIUS } from '../theme/obsidian';

export function LoginScreen() {
  const {
    signIn,
    signInWithSavedAccount,
    signInDemo,
    savedAccounts,
    deleteSavedAccount,
    pendingBranches,
    confirmLoginBranch,
    cancelLoginBranch,
  } = useAuth();

  const [activeTopTab, setActiveTopTab] = useState<'saved' | 'add'>(
    savedAccounts.length > 0 ? 'saved' : 'add'
  );
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [rememberMe, setRememberMe] = useState(true);
  const [hidePass, setHidePass] = useState(true);
  const [loading, setLoading] = useState(false);
  const [loadingText, setLoadingText] = useState('Hesap ve şube bilgileri doğrulanıyor...');
  const { lang, setLang, t } = useI18n();
  const passwordRef = useRef<React.ComponentRef<typeof TextInput>>(null);

  // Demo
  const [demoOpen, setDemoOpen] = useState(false);
  const [demoName, setDemoName] = useState('');
  const [demoPhone, setDemoPhone] = useState('');
  const demoPhoneRef = useRef<React.ComponentRef<typeof TextInput>>(null);

  // Kayıt Ol
  const [regOpen, setRegOpen] = useState(false);
  const [regName, setRegName] = useState('');
  const [regEmail, setRegEmail] = useState('');
  const [regPass, setRegPass] = useState('');
  const [regPass2, setRegPass2] = useState('');
  const [hideRegPass1, setHideRegPass1] = useState(true);
  const [hideRegPass2, setHideRegPass2] = useState(true);
  const [regComp, setRegComp] = useState('');
  const [regBranch, setRegBranch] = useState('Merkez');
  const [regAddress, setRegAddress] = useState('');
  const [regCode, setRegCode] = useState('');

  // Şifremi Unuttum (3 Adım)
  const [forgotOpen, setForgotOpen] = useState(false);
  const [forgotStep, setForgotStep] = useState<1 | 2 | 3>(1);
  const [forgotEmail, setForgotEmail] = useState('');
  const [forgotCode, setForgotCode] = useState('');
  const [forgotPass1, setForgotPass1] = useState('');
  const [forgotPass2, setForgotPass2] = useState('');
  const [countdown, setCountdown] = useState(0);

  useEffect(() => {
    if (savedAccounts.length === 0) setActiveTopTab('add');
  }, [savedAccounts.length]);

  useEffect(() => {
    if (countdown <= 0) return;
    const timer = setInterval(() => {
      setCountdown((prev) => (prev <= 1 ? 0 : prev - 1));
    }, 1000);
    return () => clearInterval(timer);
  }, [countdown]);

  const handleLogin = async (forceLogin = false) => {
    if (!email.trim() || !password) {
      Alert.alert('Uyarı', 'Lütfen e-posta/kullanıcı adı ve şifre girin.');
      return;
    }
    setLoadingText('Hesap ve şube bilgileri doğrulanıyor...');
    setLoading(true);
    const res = await signIn(email, password, forceLogin, rememberMe);
    setLoading(false);

    if (!res.ok) {
      if (
        res.error.toLowerCase().includes('oturum') &&
        res.error.toLowerCase().includes('açık')
      ) {
        Alert.alert('Aktif Oturum', res.error, [
          { text: 'İptal', style: 'cancel' },
          {
            text: 'Diğer Oturumu Kapat & Gir',
            onPress: () => handleLogin(true),
          },
        ]);
      } else {
        Alert.alert('Giriş Başarısız', res.error);
      }
    }
  };

  const handleSavedTap = async (accEmail: string, forceLogin = false) => {
    if (!forceLogin) {
      const hasHw = await LocalAuthentication.hasHardwareAsync();
      const enrolled = await LocalAuthentication.isEnrolledAsync();
      if (hasHw && enrolled) {
        const bio = await LocalAuthentication.authenticateAsync({
          promptMessage: 'AlpSoft ERP Hızlı Giriş',
          cancelLabel: 'İptal',
        });
        if (!bio.success) return;
      }
    }

    setLoadingText('Hesap ve şube bilgileri doğrulanıyor...');
    setLoading(true);
    const res = await signInWithSavedAccount(accEmail, forceLogin);
    setLoading(false);

    if (!res.ok) {
      if (
        res.error.toLowerCase().includes('oturum') &&
        res.error.toLowerCase().includes('açık')
      ) {
        Alert.alert('Aktif Oturum', res.error, [
          { text: 'İptal', style: 'cancel' },
          {
            text: 'Diğer Oturumu Kapat & Gir',
            onPress: () => handleSavedTap(accEmail, true),
          },
        ]);
      } else {
        Alert.alert('Giriş Hatası', res.error);
        setActiveTopTab('add');
        setEmail(accEmail);
      }
    }
  };

  const confirmRemoveAccount = (accEmail: string, fullName: string) => {
    Alert.alert(
      'Hesabı Kaldır',
      `${fullName || accEmail} kaydı bu cihazdan kaldırılsın mı?`,
      [
        { text: 'Hayır', style: 'cancel' },
        {
          text: 'Evet, Kaldır',
          style: 'destructive',
          onPress: () => deleteSavedAccount(accEmail),
        },
      ]
    );
  };

  const handleDemoStart = async () => {
    if (!demoName.trim()) {
      Alert.alert('Ad Soyad Zorunlu', 'Lütfen adınızı ve soyadınızı girin.');
      return;
    }
    const digits = demoPhone.replace(/\D/g, '');
    if (digits.length < 10) {
      Alert.alert(
        'Geçersiz Telefon Numarası',
        'Lütfen geçerli bir telefon numarası girin (en az 10 hane olmalıdır).\nÖrn: 05xx xxx xx xx'
      );
      return;
    }
    setLoadingText('Demo oturumu hazırlanıyor...');
    setLoading(true);
    const res = await signInDemo(demoName, demoPhone);
    setLoading(false);
    if (res.ok) {
      setDemoOpen(false);
      setDemoName('');
      setDemoPhone('');
    } else {
      Alert.alert('Demo Hatası', res.error);
    }
  };

  const handleRegister = async () => {
    if (!regName.trim() || !regEmail.trim() || !regPass || !regComp.trim()) {
      Alert.alert('Uyarı', 'Lütfen zorunlu alanları eksiksiz doldurun!');
      return;
    }
    if (regPass.length < 6) {
      Alert.alert('Uyarı', 'Şifre en az 6 karakter olmalıdır.');
      return;
    }
    if (regPass !== regPass2) {
      Alert.alert('Hata', 'Şifreler uyuşmuyor!');
      return;
    }
    setLoading(true);
    const res = await api.registerAccount({
      fullName: regName,
      email: regEmail,
      password: regPass,
      companyName: regComp,
      branchName: regBranch,
      address: regAddress,
      activationCode: regCode,
    });
    setLoading(false);
    if (res.ok) {
      setRegOpen(false);
      setEmail(regEmail.trim());
      setPassword(regPass);
      setActiveTopTab('add');
      Alert.alert('Başarılı', 'Şirket kaydı başarıyla oluşturuldu! Giriş yapabilirsiniz.');
    } else {
      Alert.alert('Kayıt Hatası', res.error);
    }
  };

  const handleSendReset = async () => {
    const clean = forgotEmail.trim();
    if (!clean || !clean.includes('@') || !clean.includes('.')) {
      Alert.alert('Uyarı', 'Geçerli bir e-posta adresi girin.');
      return;
    }
    setLoading(true);
    const res = await api.sendResetCode(clean);
    setLoading(false);
    if (res.ok) {
      setForgotStep(2);
      setCountdown(60);
    } else {
      Alert.alert('Hata', res.error || 'Doğrulama kodu gönderilemedi.');
    }
  };

  const handleVerifyResetCode = async () => {
    if (forgotCode.trim().length < 6) {
      Alert.alert('Uyarı', '6 haneli doğrulama kodunu girin.');
      return;
    }
    setLoading(true);
    const res = await api.verifyResetCode(forgotEmail, forgotCode);
    setLoading(false);
    if (res.ok) {
      setForgotStep(3);
    } else {
      Alert.alert('Kod Hatası', res.error);
    }
  };

  const handleResetPass = async () => {
    if (forgotPass1.length < 6 || forgotPass1 !== forgotPass2) {
      Alert.alert('Uyarı', 'Şifreler eşleşmiyor veya 6 karakterden kısa.');
      return;
    }
    setLoading(true);
    const res = await api.resetPasswordWithCode(forgotEmail, forgotCode, forgotPass1);
    setLoading(false);
    if (res.ok) {
      setForgotOpen(false);
      setForgotStep(1);
      setForgotCode('');
      setForgotPass1('');
      setForgotPass2('');
      setEmail(forgotEmail.trim());
      setPassword('');
      setActiveTopTab('add');
      Alert.alert('Başarılı', 'Şifreniz güncellendi! Yeni şifrenizle giriş yapabilirsiniz.');
    } else {
      Alert.alert('Hata', res.error);
    }
  };

  return (
    <LinearGradient
      colors={[COLORS.bgGradTop, COLORS.bgGradBottom]}
      style={styles.root}
    >
      <KeyboardAvoidingView
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        style={{ flex: 1 }}
      >
        <ScrollView
          contentContainerStyle={styles.scroll}
          keyboardShouldPersistTaps="handled"
        >
          <View style={styles.brandBox}>
            <View style={styles.logoBadge}>
              <Image
                source={require('../../assets/icon.png')}
                style={{ width: 68, height: 68, borderRadius: 20 }}
                resizeMode="cover"
              />
            </View>
            <Text style={styles.brandTitle}>AlpSoft ERP</Text>
            <Text style={styles.brandSub}>
              Teknik Servis, Stok &amp; Muhasebe Yönetimi
            </Text>
          </View>

          {/* Steam Tarzı Üst Sekme Çubuğu */}
          {savedAccounts.length > 0 && (
            <View style={styles.topTabs}>
              <Pressable
                style={[styles.topTab, activeTopTab === 'saved' && styles.topTabActive]}
                onPress={() => setActiveTopTab('saved')}
              >
                <Text
                  style={[
                    styles.topTabText,
                    activeTopTab === 'saved' && { color: COLORS.bg },
                  ]}
                >
                  {t('kayitliKullanicilar')} ({savedAccounts.length})
                </Text>
              </Pressable>
              <Pressable
                style={[styles.topTab, activeTopTab === 'add' && styles.topTabActive]}
                onPress={() => setActiveTopTab('add')}
              >
                <Text
                  style={[
                    styles.topTabText,
                    activeTopTab === 'add' && { color: COLORS.bg },
                  ]}
                >
                  {t('kullaniciEkle')}
                </Text>
              </Pressable>
            </View>
          )}

          {activeTopTab === 'saved' && savedAccounts.length > 0 ? (
            <View style={styles.card}>
              <Text style={styles.cardTitle}>{t('kayitliHesaplar')}</Text>
              {savedAccounts.map((acc) => (
                <View key={acc.email} style={styles.savedRow}>
                  <Pressable
                    style={styles.savedMainPress}
                    onPress={() => handleSavedTap(acc.email)}
                  >
                    <View style={styles.avatar}>
                      <Text style={styles.avatarText}>
                        {(acc.fullName || acc.email).slice(0, 1).toUpperCase()}
                      </Text>
                    </View>
                    <View style={{ flex: 1, gap: 2 }}>
                      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
                        <Text style={styles.savedName} numberOfLines={1}>
                          {acc.fullName}
                        </Text>
                        <View style={styles.roleBadge}>
                          <Text style={styles.roleBadgeText}>{acc.role || 'Üye'}</Text>
                        </View>
                      </View>
                      <Text style={styles.savedMeta} numberOfLines={1}>
                        {acc.companyName} · {acc.email}
                      </Text>
                    </View>
                    <Ionicons name="finger-print" size={22} color={COLORS.accent} />
                  </Pressable>
                  <Pressable
                    hitSlop={10}
                    style={styles.deleteBtn}
                    onPress={() => confirmRemoveAccount(acc.email, acc.fullName)}
                  >
                    <Ionicons name="trash-outline" size={18} color={COLORS.danger} />
                  </Pressable>
                </View>
              ))}
            </View>
          ) : (
            <View style={styles.card}>
              <Text style={styles.cardTitle}>{t('oturumAc')}</Text>

              <View style={styles.inputWrap}>
                <Ionicons name="mail-outline" size={18} color={COLORS.muted} />
                <TextInput
                  style={styles.input}
                  value={email}
                  onChangeText={setEmail}
                  placeholder={t('epostaPlaceholder')}
                  placeholderTextColor={COLORS.dim}
                  autoCapitalize="none"
                  keyboardType="email-address"
                  returnKeyType="next"
                  onSubmitEditing={() => passwordRef.current?.focus()}
                />
              </View>

              <View style={styles.inputWrap}>
                <Ionicons name="lock-closed-outline" size={18} color={COLORS.muted} />
                <TextInput
                  ref={passwordRef}
                  style={styles.input}
                  value={password}
                  onChangeText={setPassword}
                  placeholder={t('sifrePlaceholder')}
                  placeholderTextColor={COLORS.dim}
                  secureTextEntry={hidePass}
                  returnKeyType="done"
                  onSubmitEditing={() => handleLogin(false)}
                />
                <Pressable onPress={() => setHidePass((p) => !p)}>
                  <Ionicons
                    name={hidePass ? 'eye-outline' : 'eye-off-outline'}
                    size={18}
                    color={COLORS.muted}
                  />
                </Pressable>
              </View>

              <Pressable
                style={styles.rememberRow}
                onPress={() => setRememberMe((p) => !p)}
              >
                <Ionicons
                  name={rememberMe ? 'checkbox' : 'square-outline'}
                  size={20}
                  color={rememberMe ? COLORS.accent : COLORS.muted}
                />
                <Text style={styles.rememberText}>{t('beniHatirla')}</Text>
              </Pressable>

              <Pressable
                style={[styles.primaryBtn, loading && { opacity: 0.7 }]}
                disabled={loading}
                onPress={() => handleLogin(false)}
              >
                <Text style={styles.primaryBtnText}>{t('girisYap')}</Text>
              </Pressable>

              <View style={{ flexDirection: 'row', justifyContent: 'space-between', marginTop: 4 }}>
                <Pressable
                  onPress={() => {
                    setForgotEmail(email);
                    setForgotStep(1);
                    setForgotOpen(true);
                  }}
                >
                  <Text style={{ color: COLORS.info, fontWeight: '700', fontSize: 13 }}>
                    {t('sifremiUnuttum')}
                  </Text>
                </Pressable>
                <Pressable onPress={() => setRegOpen(true)}>
                  <Text style={{ color: COLORS.accent, fontWeight: '800', fontSize: 13 }}>
                    {t('kayitOl')}
                  </Text>
                </Pressable>
              </View>
            </View>
          )}

          {/* Demo Sürümü Dene */}
          <Pressable
            style={styles.demoBtn}
            onPress={() => setDemoOpen(true)}
          >
            <Ionicons name="flash-outline" size={18} color={COLORS.accent} />
            <Text style={styles.demoBtnText}>{t('demoDene')}</Text>
          </Pressable>

          {/* Dil Seçici */}
          <View style={{ flexDirection: 'row', justifyContent: 'center', gap: 8 }}>
            {LANG_LABELS.map((l) => (
              <Pressable
                key={l.key}
                onPress={() => setLang(l.key)}
                style={{
                  paddingHorizontal: 12,
                  paddingVertical: 6,
                  borderRadius: 999,
                  backgroundColor: lang === l.key ? COLORS.accent : COLORS.surface,
                  borderWidth: 1,
                  borderColor: lang === l.key ? COLORS.accent : COLORS.border,
                }}
              >
                <Text
                  style={{
                    color: lang === l.key ? COLORS.bg : COLORS.muted,
                    fontWeight: '800',
                    fontSize: 12,
                  }}
                >
                  {l.label}
                </Text>
              </Pressable>
            ))}
          </View>
        </ScrollView>
      </KeyboardAvoidingView>

      {/* Tam Ekran Giriş Yükleniyor Overlay */}
      {loading && (
        <View style={styles.loadingOverlay}>
          <View style={styles.loadingBox}>
            <ActivityIndicator size="large" color={COLORS.accent} />
            <Text style={styles.loadingText}>{loadingText}</Text>
          </View>
        </View>
      )}

      {/* Çoklu Şube Seçim Modalı (Giriş Modu) */}
      <Modal
        visible={Boolean(pendingBranches && pendingBranches.length > 1)}
        transparent
        animationType="fade"
        onRequestClose={cancelLoginBranch}
      >
        <View style={styles.modalBackdrop}>
          <View style={styles.modalCard}>
            <Text style={styles.cardTitle}>ÇALIŞMA ŞUBESİ SEÇİN</Text>
            <Text style={{ color: COLORS.muted, fontSize: 12.5 }}>
              Devam etmek için işlem yapacağınız şubeyi seçin:
            </Text>
            <ScrollView style={{ maxHeight: 280 }}>
              {(pendingBranches ?? []).map((b) => (
                <Pressable
                  key={b.branchId}
                  style={[styles.branchItem, { marginTop: 8 }]}
                  onPress={() => confirmLoginBranch(b.branchId, b.branchName)}
                >
                  <Ionicons
                    name={b.isMerkez ? 'business' : 'storefront-outline'}
                    size={18}
                    color={COLORS.accent}
                  />
                  <View style={{ flex: 1 }}>
                    <Text style={{ color: COLORS.text, fontWeight: '800' }}>
                      {b.branchName} {b.isMerkez ? '(Ana Merkez)' : ''}
                    </Text>
                    <Text style={{ color: COLORS.muted, fontSize: 11.5 }}>
                      {b.isMerkez ? 'Ana Merkez Şube' : `${b.branchName} birimi`}
                    </Text>
                  </View>
                </Pressable>
              ))}
            </ScrollView>
            <Pressable style={styles.secondaryBtn} onPress={cancelLoginBranch}>
              <Text style={styles.secondaryBtnText}>İptal &amp; Çıkış Yap</Text>
            </Pressable>
          </View>
        </View>
      </Modal>

      {/* Demo Sürümü Modalı */}
      <Modal
        visible={demoOpen}
        transparent
        animationType="fade"
        onRequestClose={() => setDemoOpen(false)}
      >
        <KeyboardAvoidingView
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
          style={styles.modalBackdrop}
        >
          <View style={styles.modalCard}>
            <View style={styles.modalHeader}>
              <Text style={styles.cardTitle}>DEMO SÜRÜMÜ DENE</Text>
              <Pressable onPress={() => setDemoOpen(false)}>
                <Ionicons name="close" size={22} color={COLORS.muted} />
              </Pressable>
            </View>
            <TextInput
              style={styles.modalInput}
              value={demoName}
              onChangeText={setDemoName}
              placeholder="Ad Soyad *"
              placeholderTextColor={COLORS.dim}
              returnKeyType="next"
              onSubmitEditing={() => demoPhoneRef.current?.focus()}
            />
            <TextInput
              ref={demoPhoneRef}
              style={styles.modalInput}
              value={demoPhone}
              onChangeText={setDemoPhone}
              placeholder="Telefon (05xx xxx xx xx) *"
              placeholderTextColor={COLORS.dim}
              keyboardType="phone-pad"
              returnKeyType="done"
              onSubmitEditing={handleDemoStart}
            />
            <Pressable style={styles.primaryBtn} onPress={handleDemoStart}>
              <Text style={styles.primaryBtnText}>Demo Oturumunu Başlat</Text>
            </Pressable>
          </View>
        </KeyboardAvoidingView>
      </Modal>

      {/* Kayıt Ol Modalı */}
      <Modal
        visible={regOpen}
        transparent
        animationType="slide"
        onRequestClose={() => setRegOpen(false)}
      >
        <KeyboardAvoidingView
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
          style={styles.modalBackdrop}
        >
          <View style={[styles.modalCard, { maxHeight: '88%' }]}>
            <View style={styles.modalHeader}>
              <Text style={styles.cardTitle}>YENİ FİRMA / KAYIT OL</Text>
              <Pressable onPress={() => setRegOpen(false)}>
                <Ionicons name="close" size={22} color={COLORS.muted} />
              </Pressable>
            </View>
            <ScrollView
              contentContainerStyle={{ gap: 10 }}
              keyboardShouldPersistTaps="handled"
            >
              <TextInput style={styles.modalInput} value={regName} onChangeText={setRegName} placeholder="Ad Soyad *" placeholderTextColor={COLORS.dim} />
              <TextInput style={styles.modalInput} value={regEmail} onChangeText={setRegEmail} placeholder="E-posta *" placeholderTextColor={COLORS.dim} autoCapitalize="none" keyboardType="email-address" />

              <View style={styles.inputWrap}>
                <TextInput style={styles.input} value={regPass} onChangeText={setRegPass} placeholder="Şifre (en az 6 hane) *" placeholderTextColor={COLORS.dim} secureTextEntry={hideRegPass1} />
                <Pressable onPress={() => setHideRegPass1((p) => !p)}>
                  <Ionicons name={hideRegPass1 ? 'eye-outline' : 'eye-off-outline'} size={18} color={COLORS.muted} />
                </Pressable>
              </View>

              <View style={styles.inputWrap}>
                <TextInput style={styles.input} value={regPass2} onChangeText={setRegPass2} placeholder="Şifre Tekrar *" placeholderTextColor={COLORS.dim} secureTextEntry={hideRegPass2} />
                <Pressable onPress={() => setHideRegPass2((p) => !p)}>
                  <Ionicons name={hideRegPass2 ? 'eye-outline' : 'eye-off-outline'} size={18} color={COLORS.muted} />
                </Pressable>
              </View>

              <TextInput style={styles.modalInput} value={regComp} onChangeText={setRegComp} placeholder="Firma Adı *" placeholderTextColor={COLORS.dim} />
              <TextInput style={styles.modalInput} value={regBranch} onChangeText={setRegBranch} placeholder="Şube Adı (Merkez)" placeholderTextColor={COLORS.dim} />
              <TextInput style={[styles.modalInput, { height: 68, textAlignVertical: 'top', paddingTop: 10 }]} value={regAddress} onChangeText={setRegAddress} placeholder="İşletme / Servis Adresi (Opsiyonel)" placeholderTextColor={COLORS.dim} multiline />
              <TextInput style={styles.modalInput} value={regCode} onChangeText={setRegCode} placeholder="Aktivasyon Kodu (Maks 17 Karakter)" placeholderTextColor={COLORS.dim} maxLength={17} autoCapitalize="characters" />

              <Pressable
                style={[styles.primaryBtn, loading && { opacity: 0.7 }]}
                disabled={loading}
                onPress={handleRegister}
              >
                {loading ? (
                  <ActivityIndicator color={COLORS.bg} />
                ) : (
                  <Text style={styles.primaryBtnText}>Kayıt Ol</Text>
                )}
              </Pressable>
            </ScrollView>
          </View>
        </KeyboardAvoidingView>
      </Modal>

      {/* Şifremi Unuttum 3 Adımlı Modal */}
      <Modal
        visible={forgotOpen}
        transparent
        animationType="slide"
        onRequestClose={() => setForgotOpen(false)}
      >
        <KeyboardAvoidingView
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
          style={styles.modalBackdrop}
        >
          <View style={styles.modalCard}>
            <View style={styles.modalHeader}>
              <Text style={styles.cardTitle}>ŞİFRE SIFIRLAMA ({forgotStep}/3)</Text>
              <Pressable onPress={() => setForgotOpen(false)}>
                <Ionicons name="close" size={22} color={COLORS.muted} />
              </Pressable>
            </View>

            {/* 3 Adımlı Görsel İlerleme */}
            <View style={styles.stepRow}>
              {[1, 2, 3].map((s) => {
                const done = forgotStep > s;
                const active = forgotStep === s;
                return (
                  <View
                    key={s}
                    style={[
                      styles.stepCircle,
                      done && { backgroundColor: COLORS.success },
                      active && { backgroundColor: COLORS.accent },
                    ]}
                  >
                    <Text
                      style={{
                        color: active ? COLORS.bg : '#FFF',
                        fontWeight: '900',
                        fontSize: 13,
                      }}
                    >
                      {done ? '✓' : s}
                    </Text>
                  </View>
                );
              })}
            </View>

            {forgotStep === 1 && (
              <>
                <TextInput
                  style={styles.modalInput}
                  value={forgotEmail}
                  onChangeText={setForgotEmail}
                  placeholder="Kayıtlı E-posta Adresi"
                  placeholderTextColor={COLORS.dim}
                  autoCapitalize="none"
                  keyboardType="email-address"
                />
                <Pressable style={styles.primaryBtn} onPress={handleSendReset}>
                  <Text style={styles.primaryBtnText}>Doğrulama Kodu Gönder</Text>
                </Pressable>
              </>
            )}

            {forgotStep === 2 && (
              <>
                <TextInput
                  style={[
                    styles.modalInput,
                    { textAlign: 'center', fontSize: 18, fontWeight: '900', letterSpacing: 4 },
                  ]}
                  value={forgotCode}
                  onChangeText={(txt) => setForgotCode(txt.toUpperCase())}
                  placeholder="6 Haneli Kod"
                  placeholderTextColor={COLORS.dim}
                  maxLength={6}
                  autoCapitalize="characters"
                />
                <Pressable style={styles.primaryBtn} onPress={handleVerifyResetCode}>
                  <Text style={styles.primaryBtnText}>Kodu Doğrula</Text>
                </Pressable>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between', marginTop: 4 }}>
                  <Pressable onPress={() => setForgotStep(1)}>
                    <Text style={{ color: COLORS.muted, fontWeight: '700', fontSize: 12.5 }}>
                      ← E-postayı Değiştir
                    </Text>
                  </Pressable>
                  <Pressable disabled={countdown > 0} onPress={handleSendReset}>
                    <Text
                      style={{
                        color: countdown > 0 ? COLORS.dim : COLORS.accent,
                        fontWeight: '800',
                        fontSize: 12.5,
                      }}
                    >
                      {countdown > 0 ? `Tekrar Gönder (${countdown}s)` : 'Kodu Tekrar Gönder'}
                    </Text>
                  </Pressable>
                </View>
              </>
            )}

            {forgotStep === 3 && (
              <>
                <TextInput
                  style={styles.modalInput}
                  value={forgotPass1}
                  onChangeText={setForgotPass1}
                  placeholder="Yeni Şifre (en az 6 hane)"
                  placeholderTextColor={COLORS.dim}
                  secureTextEntry
                />
                <TextInput
                  style={styles.modalInput}
                  value={forgotPass2}
                  onChangeText={setForgotPass2}
                  placeholder="Yeni Şifre (Tekrar)"
                  placeholderTextColor={COLORS.dim}
                  secureTextEntry
                />
                <Pressable style={styles.primaryBtn} onPress={handleResetPass}>
                  <Text style={styles.primaryBtnText}>Şifreyi Güncelle</Text>
                </Pressable>
              </>
            )}
          </View>
        </KeyboardAvoidingView>
      </Modal>
    </LinearGradient>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  scroll: {
    flexGrow: 1,
    justifyContent: 'center',
    padding: 20,
    gap: 18,
  },
  brandBox: { alignItems: 'center', gap: 6 },
  logoBadge: {
    width: 68,
    height: 68,
    borderRadius: 20,
    backgroundColor: '#FFC700',
    overflow: 'hidden',
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 4,
  },
  brandTitle: { color: COLORS.text, fontSize: 28, fontWeight: '900', letterSpacing: 0.5 },
  brandSub: { color: COLORS.muted, fontSize: 13, textAlign: 'center' },
  topTabs: {
    flexDirection: 'row',
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.lg,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 4,
    gap: 4,
  },
  topTab: {
    flex: 1,
    borderRadius: RADIUS.md,
    paddingVertical: 10,
    alignItems: 'center',
  },
  topTabActive: { backgroundColor: COLORS.accent },
  topTabText: { color: COLORS.muted, fontWeight: '800', fontSize: 12.5 },
  card: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.xl,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 18,
    gap: 12,
  },
  cardTitle: {
    color: COLORS.accent,
    fontSize: 11,
    fontWeight: '800',
    letterSpacing: 1.2,
  },
  savedRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    paddingVertical: 10,
  },
  savedMainPress: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  deleteBtn: {
    padding: 6,
    borderRadius: 8,
    backgroundColor: COLORS.dangerSoft,
  },
  avatar: {
    width: 40,
    height: 40,
    borderRadius: 12,
    backgroundColor: COLORS.accentSoft,
    borderWidth: 1,
    borderColor: COLORS.borderStrong,
    alignItems: 'center',
    justifyContent: 'center',
  },
  avatarText: { color: COLORS.accent, fontWeight: '900', fontSize: 16 },
  savedName: { color: COLORS.text, fontWeight: '700', fontSize: 14, flexShrink: 1 },
  roleBadge: {
    backgroundColor: COLORS.accentSoft,
    borderRadius: 6,
    paddingHorizontal: 6,
    paddingVertical: 2,
  },
  roleBadgeText: { color: COLORS.accent, fontSize: 10, fontWeight: '800' },
  savedMeta: { color: COLORS.muted, fontSize: 11.5 },
  inputWrap: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 14,
    height: 50,
  },
  input: { flex: 1, color: COLORS.text, fontSize: 14.5 },
  rememberRow: { flexDirection: 'row', alignItems: 'center', gap: 8 },
  rememberText: { color: COLORS.textSecondary, fontSize: 13, fontWeight: '600' },
  primaryBtn: {
    backgroundColor: COLORS.accent,
    borderRadius: RADIUS.md,
    height: 50,
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 4,
  },
  primaryBtnText: { color: COLORS.bg, fontSize: 15, fontWeight: '800' },
  secondaryBtn: {
    borderRadius: RADIUS.md,
    borderWidth: 1,
    borderColor: COLORS.border,
    height: 44,
    alignItems: 'center',
    justifyContent: 'center',
  },
  secondaryBtnText: { color: COLORS.textSecondary, fontSize: 13, fontWeight: '700' },
  demoBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    borderRadius: RADIUS.lg,
    borderWidth: 1,
    borderColor: COLORS.borderStrong,
    backgroundColor: COLORS.accentSoft,
    height: 46,
  },
  demoBtnText: { color: COLORS.accent, fontWeight: '800', fontSize: 13.5 },
  loadingOverlay: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    backgroundColor: 'rgba(6, 10, 20, 0.85)',
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
  },
  loadingBox: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.xl,
    borderWidth: 1,
    borderColor: COLORS.borderStrong,
    padding: 24,
    alignItems: 'center',
    gap: 12,
  },
  loadingText: { color: COLORS.text, fontWeight: '700', fontSize: 13.5 },
  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0,0,0,0.75)',
    justifyContent: 'center',
    padding: 18,
  },
  modalCard: {
    backgroundColor: COLORS.surface,
    borderRadius: RADIUS.xl,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 18,
    gap: 10,
  },
  modalHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  modalInput: {
    backgroundColor: COLORS.surface2,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: RADIUS.md,
    paddingHorizontal: 12,
    height: 46,
    color: COLORS.text,
  },
  branchItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    backgroundColor: COLORS.surface2,
    borderRadius: RADIUS.md,
    padding: 13,
  },
  stepRow: {
    flexDirection: 'row',
    justifyContent: 'center',
    gap: 16,
    marginVertical: 4,
  },
  stepCircle: {
    width: 32,
    height: 32,
    borderRadius: 16,
    backgroundColor: COLORS.surface3,
    alignItems: 'center',
    justifyContent: 'center',
  },
});

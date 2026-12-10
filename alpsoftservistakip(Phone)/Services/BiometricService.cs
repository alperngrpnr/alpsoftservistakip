using Plugin.Fingerprint;
using Plugin.Fingerprint.Abstractions;

namespace alpsoftservistakip_Phone_.Services
{
    /// <summary>
    /// Android parmak izi ve yüz tanıma için biyometrik kimlik doğrulama servisi.
    /// Plugin.Fingerprint kütüphanesi kullanılır — Android BiometricPrompt destekli.
    /// </summary>
    public class BiometricService
    {
        private static AuthenticationRequestConfiguration BuildConfig() =>
            new AuthenticationRequestConfiguration(
                "AlpSoft ERP",
                LocalizationService.T("Kimliğinizi doğrulamak için parmak izinizi kullanın veya yüzünüzü gösterin."))
            {
                ConfirmationRequired = false,
                AllowAlternativeAuthentication = true  // PIN yedek olarak
            };

        /// <summary>
        /// Cihazın biyometrik kimlik doğrulamayı destekleyip desteklemediğini kontrol eder.
        /// </summary>
        public async Task<bool> IsBiometricAvailableAsync()
        {
            try
            {
                var availability = await CrossFingerprint.Current.GetAvailabilityAsync();
                return availability == FingerprintAvailability.Available;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Biyometrik kimlik doğrulama diyaloğunu açar.
        /// </summary>
        /// <returns>Başarılı ise true, iptal/hata ise false</returns>
        public async Task<(bool success, string message)> AuthenticateAsync()
        {
            try
            {
                var availability = await CrossFingerprint.Current.GetAvailabilityAsync();

                if (availability != FingerprintAvailability.Available)
                {
                    var reason = availability switch
                    {
                        FingerprintAvailability.NoFingerprint => "Bu cihazda kayıtlı parmak izi bulunamadı.",
                        FingerprintAvailability.NoImplementation => "Bu cihaz biyometrik doğrulamayı desteklemiyor.",
                        FingerprintAvailability.NoPermission => "Biyometrik izni verilmedi.",
                        FingerprintAvailability.Denied => "Biyometrik erişim engellendi.",
                        _ => "Biyometrik doğrulama kullanılamıyor."
                    };
                    return (false, LocalizationService.T(reason));
                }

                var result = await CrossFingerprint.Current.AuthenticateAsync(BuildConfig());

                return result.Authenticated
                    ? (true, LocalizationService.T("Kimlik doğrulama başarılı."))
                    : (false, result.ErrorMessage ?? LocalizationService.T("Kimlik doğrulama başarısız."));
            }
            catch (Exception ex)
            {
                return (false, $"{LocalizationService.T("Hata")}: {ex.Message}");
            }
        }
    }
}

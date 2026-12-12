using System;

namespace alpsoftservistakip.Models
{
    public class CreateKayitliCihazDto
    {
        public string BayiAdi { get; set; }
        public string IsimSoyisim { get; set; }
        public string CepTelefonu { get; set; }
        public string Adres { get; set; }
        public string EPosta { get; set; }

        public string ServisTeknisyen { get; set; }
        public string ServisDurumu { get; set; }

        /// <summary>Kayıt "Teslim Edildi" yapıldığındaki tarih — kasaya bu tarihle yazılır.</summary>
        public DateTime? TeslimTarihi { get; set; }

        /// <summary>Kayıt Tarihi ve Saati — Düzenlenebilir.</summary>
        public DateTime? KayitTarihi { get; set; }

        public string CihazTuru { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }

        public string IMEI { get; set; }
        public string EkBilgiler { get; set; }

        public string Ariza { get; set; }
        public string YapilanIslem { get; set; }
        public string FiyatBilgisi { get; set; }
        public string OdemeTuru { get; set; }
        public DateTime? SonOdemeTarihi { get; set; }

        public bool Yeni { get; set; }
        public bool Eski { get; set; }
        public bool TamirGormus { get; set; }

        public bool Garantili { get; set; }
        public bool Garantisiz { get; set; }
        public bool ServisGarantili { get; set; }

        public bool YedeklemeYapilsin { get; set; }

        // ── Toptancı & Parça Alımı ──────────────────────────────────────────────
        /// <summary>Servis sırasında alınan parçanın toptancısı. 0 veya null = seçilmedi.</summary>
        public int ToptanciID { get; set; }

        /// <summary>Alınan parçanın adı (örn. "Ekran", "Batarya")</summary>
        public string ParcaAdi { get; set; }

        /// <summary>Kaç adet alındı</summary>
        public int ParcaAdet { get; set; }

        /// <summary>Birim alış fiyatı (TL)</summary>
        public decimal ParcaBirimFiyati { get; set; }

        public System.Collections.Generic.List<ServisParcaItemDto> Parcalar { get; set; } = new System.Collections.Generic.List<ServisParcaItemDto>();
        public int? BranchId { get; set; }
    }
}

using System;

namespace alpsoftservistakip.Models
{
    public class KayitliCihazDto
    {
        public int ID { get; set; }

        public string IsimSoyisim { get; set; }
        public string BayiAdi { get; set; }
        public string CepTelefonu { get; set; }

        public DateTime KayitTarihi { get; set; }
        public DateTime? TeslimTarihi { get; set; }

        public string Adres { get; set; }
        public string EPosta { get; set; }
        public string CihazTuru { get; set; }

        public string Marka { get; set; }
        public string Model { get; set; }
        public string IMEI { get; set; }

        public string ServisDurumu { get; set; }
        public string ServisTeknisyen { get; set; }

        public string Ariza { get; set; }
        public string YapilanIslem { get; set; }
        public string EkBilgiler { get; set; }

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

        public int KullaniciID { get; set; }
        public int? CompanyId { get; set; }
        public int? BranchId { get; set; }
        public string BranchName { get; set; }

        public int? ToptanciID { get; set; }
        public string ParcaAdi { get; set; }
        public int? ParcaAdet { get; set; }
        public decimal? ParcaBirimFiyati { get; set; }
        public decimal? ParcaToplamTutarUsd { get; set; }
        public System.Collections.Generic.List<ServisParcaItemDto> Parcalar { get; set; } = new System.Collections.Generic.List<ServisParcaItemDto>();
    }
}

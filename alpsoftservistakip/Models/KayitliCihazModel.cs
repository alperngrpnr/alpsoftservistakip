using System;

namespace alpsoftservistakip.Models
{
    public class KayitliCihazModel
    {
        public int Id { get; set; }
        public string IsimSoyisim { get; set; }
        public string BayiAdi { get; set; }
        public string CepTelefonu { get; set; }
        public DateTime KayitTarihi { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public string ServisDurumu { get; set; }
        public string ServisTeknisyen { get; set; }
        public string Imei { get; set; }
        public string Ariza { get; set; }
        public string YapilanIslem { get; set; }
        public string EkBilgiler { get; set; }
    }
}

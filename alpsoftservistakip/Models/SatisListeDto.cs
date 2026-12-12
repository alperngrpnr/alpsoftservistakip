namespace alpsoftservistakip.Models
{
    using System;

    public class SatisListeDto
    {
        public int Id { get; set; }
        public int SatisId { get; set; }
        public int UrunId { get; set; }
        public int? BranchId { get; set; }
        public DateTime Tarih { get; set; }
        public string Saat { get; set; }
        public string CariAdi { get; set; }
        public string UrunAdi { get; set; }
        public decimal Miktar { get; set; }
        public decimal BirimSatisFiyati { get; set; }
        public decimal Toplam { get; set; }
        public string OdemeSekli { get; set; }
        public string Not { get; set; }
        public bool IadeEdildi { get; set; }
        public DateTime? IadeTarihi { get; set; }
        public string IadeNedeni { get; set; }
    }
}

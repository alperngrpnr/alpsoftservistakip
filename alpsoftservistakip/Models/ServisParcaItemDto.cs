namespace alpsoftservistakip.Models
{
    public class ServisParcaItemDto
    {
        public int ID { get; set; }
        public int ToptanciID { get; set; }
        public string ToptanciAdi { get; set; }
        public string ParcaAdi { get; set; }
        public int Adet { get; set; } = 1;
        public decimal BirimFiyati { get; set; }
        public decimal ToplamTutar => Adet * BirimFiyati;
        public string FiyatOzet => $"{Adet}x ${BirimFiyati:N2} = ${ToplamTutar:N2}";
    }
}

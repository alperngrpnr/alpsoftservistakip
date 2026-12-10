namespace alpsoftservistakip_Phone_.Models
{
    /// <summary>
    /// Dashboard'da gösterilecek özet veriler
    /// </summary>
    public class DashboardOzetDto
    {
        public int BekleyenServisler { get; set; }
        public int IslemdekiServisler { get; set; }
        public int BugunTamamlanan { get; set; }
        public int ToplamKayit { get; set; }
        public int DusukStokSayisi { get; set; }
    }
}

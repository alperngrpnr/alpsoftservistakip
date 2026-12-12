namespace alpsoftservistakip.Models
{
    using System.Collections.Generic;

    public class FiltreVerileriDto
    {
        public List<MarkaDto> Markalar { get; set; }
        public List<KategoriDto> Kategoriler { get; set; }
        public List<ModelDto> Modeller { get; set; }
    }

}

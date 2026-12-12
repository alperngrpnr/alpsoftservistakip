namespace alpsoftservistakip.Models
{
    public class KullaniciModelDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public int CompanyId { get; set; }
        public bool IsActive { get; set; }
    }
}

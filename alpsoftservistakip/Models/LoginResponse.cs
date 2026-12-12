namespace alpsoftservistakip.Models
{
    public class LoginResponse
    {
        public string Token { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }

        public int UserId { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string Email { get; set; }
        public bool HasStokTakibi { get; set; }
        public int MaxUsers { get; set; }
        public int MaxBranches { get; set; } = 1;
        
        public string CompanyPhone { get; set; }
        public string CompanyAddress { get; set; }
        public string TaxOffice { get; set; }
        public string TaxNumber { get; set; }
        public string LogoUrl { get; set; }
        public string Permissions { get; set; }
    }

}

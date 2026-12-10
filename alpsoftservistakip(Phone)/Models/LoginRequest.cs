namespace alpsoftservistakip_Phone_.Models
{
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public bool ForceLogin { get; set; } = false;
        public string DeviceType { get; set; } = "Mobile";
    }
}

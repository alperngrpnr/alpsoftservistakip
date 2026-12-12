namespace alpsoftservistakip.Models
{
    public class LoginRequest
    {
        public string Email { get; set; }
        public string Password { get; set; }
        public string Username { get; set; }
        public bool ForceLogin { get; set; } = false;
        public string DeviceType { get; set; } = "Desktop";
    }


}

namespace alpsoftservistakip.Models
{
    public static class AppSession
    {
        public static string Token { get; set; }
        public static int UserId { get; set; }
        public static string Role { get; set; }
        public static bool IsLoggedIn => !string.IsNullOrWhiteSpace(Token);
    }
}

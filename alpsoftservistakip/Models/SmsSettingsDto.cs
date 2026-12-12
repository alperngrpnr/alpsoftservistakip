namespace alpsoftservistakip.Models
{
    public class SmsSettingsDto
    {
        public string SmsProvider { get; set; } = "Netgsm";
        public string SmsUser { get; set; } = "";
        public string SmsPassword { get; set; } = "";
        public string SmsHeader { get; set; } = "";
        public string SmsApiUrlTemplate { get; set; } = "";
        public bool AutoSmsOnCompleted { get; set; } = false;
        public bool AutoSmsOnKabul { get; set; } = false;
    }

    public class SendSmsRequestDto
    {
        public string Phone { get; set; } = "";
        public string Message { get; set; } = "";
        public string Header { get; set; } = "";
    }
}

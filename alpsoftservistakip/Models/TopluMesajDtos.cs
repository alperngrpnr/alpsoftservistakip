using System;
using System.Collections.Generic;

namespace alpsoftservistakip.Models
{
    public class TopluMesajMusteriModel
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = "";
        public string Telefon { get; set; } = "";
        public string TelefonGoster { get; set; } = "";
        public string TelefonInt { get; set; } = "";
        public int CihazSayisi { get; set; } = 1;
        public string SonCihaz { get; set; } = "";
        public string SonTarih { get; set; } = "";
        public string SonDurum { get; set; } = "";
        public string Kaynak { get; set; } = "Servis Kaydı";
        public bool IsSelected { get; set; } = true;
        public bool IsSent { get; set; } = false;

        public string DurumRengi
        {
            get
            {
                string s = (SonDurum ?? "").ToLower();
                if (s.Contains("teslim")) return "#10B981";
                if (s.Contains("tamam") || s.Contains("hazır") || s.Contains("hazir")) return "#38BDF8";
                if (s.Contains("onay")) return "#F59E0B";
                if (s.Contains("iptal") || s.Contains("iade")) return "#EF4444";
                return "#94A3B8";
            }
        }

        public string DurumArkaPlan
        {
            get
            {
                string s = (SonDurum ?? "").ToLower();
                if (s.Contains("teslim")) return "#064E3B";
                if (s.Contains("tamam") || s.Contains("hazır") || s.Contains("hazir")) return "#0C4A6E";
                if (s.Contains("onay")) return "#451A03";
                if (s.Contains("iptal") || s.Contains("iade")) return "#450A0A";
                return "#1E293B";
            }
        }
    }

    public class TopluMesajApiResponse
    {
        public bool Success { get; set; }
        public string CompanyName { get; set; }
        public string GoogleYorumUrl { get; set; }
        public int Total { get; set; }
        public int TotalKayitSayisi { get; set; }
        public List<TopluMesajMusteriModel> Musteriler { get; set; }
    }
}

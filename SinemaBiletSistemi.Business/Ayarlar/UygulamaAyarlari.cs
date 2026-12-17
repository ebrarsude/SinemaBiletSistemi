using System.Text.Json;

namespace SinemaBiletSistemi.Business.Ayarlar
{
    /// <summary>
    /// appsettings.json dosyasındaki ayarlar.
    /// Dosya yoksa ya da okunamazsa varsayılan ayarlarla devam edilir.
    /// Bu dosya API anahtarı içerdiği için .gitignore ile GitHub'a yüklenmez.
    /// </summary>
    public class UygulamaAyarlari
    {
        public BaglantiAyarlari ConnectionStrings { get; set; } = new();
        public YapayZekaAyarlari YapayZeka { get; set; } = new();

        /// <summary>Okuma sırasında bir sorun olduysa açıklaması (yoksa boş).</summary>
        public string? OkumaHatasi { get; private set; }

        public static UygulamaAyarlari Yukle(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
                return new UygulamaAyarlari();

            try
            {
                var secenekler = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                };
                return JsonSerializer.Deserialize<UygulamaAyarlari>(File.ReadAllText(dosyaYolu), secenekler)
                       ?? new UygulamaAyarlari();
            }
            catch (Exception ex)
            {
                return new UygulamaAyarlari { OkumaHatasi = $"appsettings.json okunamadı: {ex.Message}" };
            }
        }
    }

    public class BaglantiAyarlari
    {
        public string? SinemaDb { get; set; }
    }

    public class YapayZekaAyarlari
    {
        public string Servis { get; set; } = "Gemini";
        public string? ApiKey { get; set; }
        public string? Model { get; set; }

        /// <summary>Gerçek bir API anahtarı girilmiş mi? (Örnek dosyadaki yer tutucu sayılmaz.)</summary>
        public bool AnahtarGirilmis =>
            !string.IsNullOrWhiteSpace(ApiKey)
            && !ApiKey.StartsWith("BURAYA", StringComparison.OrdinalIgnoreCase);

        public string ModelAdi =>
            string.IsNullOrWhiteSpace(Model) || Model == "MODEL_ADI" ? "gemini-flash-latest" : Model.Trim();
    }
}

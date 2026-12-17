using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SinemaBiletSistemi.Business.YapayZeka
{
    /// <summary>
    /// Google Gemini API ile çalışan öneri motoru.
    /// Vizyondaki filmler ve seanslar modele bağlam olarak gönderilir; model yalnızca bu listeden öneri yapar.
    /// API anahtarı appsettings.json dosyasından okunur ve hiçbir zaman koda yazılmaz.
    /// </summary>
    public class GeminiOneriServisi : IOneriServisi
    {
        private const string ApiAdresi = "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

        private const string SistemTalimati =
            "Sen bir sinemanın bilet gişesinde çalışan, güler yüzlü bir film danışmanısın. " +
            "Yalnızca sana verilen listedeki, seansı olan filmlerden öneri yap; listede olmayan film uydurma. " +
            "Türkçe, samimi ve kısa yaz. En fazla 3 film öner; her biri için neden uygun olduğunu 1-2 cümleyle açıkla " +
            "ve listedeki seanslardan uygun bir gün/saat/salon öner. " +
            "Yaş sınırına dikkat et: çocuklar için 13+ ve 18+ filmleri önerme. " +
            "Müşteri sinemayla ilgisi olmayan bir şey sorarsa kibarca film önerisine yönlendir. " +
            "Markdown başlıkları ya da tablo kullanma; numaralı düz liste yeterli.";

        private readonly string apiAnahtari;
        private readonly string model;

        public GeminiOneriServisi(string apiAnahtari, string model)
        {
            this.apiAnahtari = apiAnahtari;
            this.model = model;
        }

        public string Ad => $"Google Gemini ({model})";
        public bool CevrimiciMi => true;

        public async Task<string> OneriAlAsync(string istek, CancellationToken iptal = default)
        {
            var katalog = FilmKatalogu.Olustur();
            if (katalog.Filmler.Count == 0)
                return "Önümüzdeki günlerde bileti satışta olan bir seans bulamadım. Seanslar ekranından yeni seans ekleyebilirsiniz.";

            string kullaniciMesaji = katalog.MetinOlarak() + "\n\nMüşterinin isteği: " + istek;

            var govde = new
            {
                system_instruction = new { parts = new[] { new { text = SistemTalimati } } },
                contents = new[]
                {
                    new { role = "user", parts = new[] { new { text = kullaniciMesaji } } }
                },
                generationConfig = new { temperature = 0.7 }
            };

            using var istekMesaji = new HttpRequestMessage(HttpMethod.Post, string.Format(ApiAdresi, Uri.EscapeDataString(model)))
            {
                Content = new StringContent(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json")
            };
            istekMesaji.Headers.Add("x-goog-api-key", apiAnahtari);
            istekMesaji.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage yanit;
            try
            {
                yanit = await Http.SendAsync(istekMesaji, iptal).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
            {
                throw new OneriHatasi("Gemini zamanında yanıt vermedi (zaman aşımı).", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new OneriHatasi("Gemini'ye bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
            }

            using (yanit)
            {
                string icerik = await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(false);

                if (!yanit.IsSuccessStatusCode)
                    throw new OneriHatasi($"Gemini isteği başarısız oldu ({(int)yanit.StatusCode}): {HataMesajiniAl(icerik)}");

                return CevabiAyikla(icerik);
            }
        }

        private static string CevabiAyikla(string json)
        {
            using var belge = JsonDocument.Parse(json);
            var kok = belge.RootElement;

            if (!kok.TryGetProperty("candidates", out var adaylar) || adaylar.GetArrayLength() == 0)
                throw new OneriHatasi("Gemini bir yanıt üretmedi. İsteğinizi farklı şekilde yazmayı deneyin.");

            var sb = new StringBuilder();
            var ilkAday = adaylar[0];
            if (ilkAday.TryGetProperty("content", out var icerik) && icerik.TryGetProperty("parts", out var parcalar))
            {
                foreach (var parca in parcalar.EnumerateArray())
                {
                    bool dusunce = parca.TryGetProperty("thought", out var d) && d.ValueKind == JsonValueKind.True;
                    if (!dusunce && parca.TryGetProperty("text", out var metin))
                        sb.Append(metin.GetString());
                }
            }

            string sonuc = sb.ToString().Trim();
            if (sonuc.Length == 0)
                throw new OneriHatasi("Gemini boş bir yanıt döndürdü.");

            // Model yine de markdown kalın yazı kullanırsa yıldızları temizle
            return sonuc.Replace("**", "");
        }

        private static string HataMesajiniAl(string json)
        {
            try
            {
                using var belge = JsonDocument.Parse(json);
                if (belge.RootElement.TryGetProperty("error", out var hata) && hata.TryGetProperty("message", out var mesaj))
                    return mesaj.GetString() ?? json;
            }
            catch (JsonException)
            {
                // JSON değilse ham metni döndür
            }
            return json.Length > 300 ? json[..300] : json;
        }
    }
}

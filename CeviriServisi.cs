using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace YMH219_Translator
{
    // Çeviri işini yapan servis sınıfı: MyMemory API'sine istek atar ve JSON cevabını çözer.
    // Arayüz bu sınıfın içini bilmez; sadece TranslateAsync metodunu çağırır.
    public class CeviriServisi : IDisposable
    {
        private const string ApiUrl = "https://api.mymemory.translated.net/get";
        public const int MaxBytes = 500; // Servis tek istekte en fazla 500 bayt (UTF-8) kabul ediyor

        // HttpClient bir kez oluşturulup tekrar tekrar kullanılır (her istekte yenisini açmak kaynak israfıdır)
        private readonly HttpClient httpClient;
        private readonly string email;

        public CeviriServisi(string email = "")
        {
            this.email = email.Trim();
            httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
        }

        // Metnin servise gönderilebilir uzunlukta olup olmadığı
        public static int GetByteCount(string text) => Encoding.UTF8.GetByteCount(text);

        // Metni çevirir. Hata olursa kullanıcıya gösterilecek mesajla TranslationException fırlatır.
        public async Task<TranslationResult> TranslateAsync(string text, Language from, Language to, CancellationToken cancellationToken = default)
        {
            text = text.Trim();

            if (text.Length == 0)
                throw new TranslationException("Lütfen çevrilecek bir metin yazın.");

            if (from.Code == to.Code)
                throw new TranslationException("Kaynak ve hedef dil aynı. Lütfen farklı bir hedef dil seçin.");

            if (GetByteCount(text) > MaxBytes)
                throw new TranslationException($"Metin çok uzun. Servis tek seferde en fazla {MaxBytes} bayt kabul ediyor; metni kısaltın.");

            string url = BuildUrl(text, from, to);
            string json;

            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(url, cancellationToken);

                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    throw new TranslationException("Çok fazla istek gönderildi. Biraz bekleyip tekrar deneyin.");

                if (!response.IsSuccessStatusCode)
                    throw new TranslationException($"Çeviri servisi hata döndürdü ({(int)response.StatusCode}). Daha sonra tekrar deneyin.");

                json = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TranslationException("Çeviri servisi 15 saniye içinde yanıt vermedi (zaman aşımı). İnternet bağlantınızı kontrol edin.", ex);
            }
            catch (HttpRequestException ex) when (ex.InnerException is SocketException)
            {
                throw new TranslationException("İnternet bağlantısı yok veya çeviri servisine ulaşılamıyor. Bağlantınızı kontrol edip tekrar deneyin.", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new TranslationException("Çeviri servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
            }

            return ParseResponse(json, text, from, to);
        }

        // İstek adresini oluşturur: ?q=metin&langpair=tr|en[&de=email]
        private string BuildUrl(string text, Language from, Language to)
        {
            string url = $"{ApiUrl}?q={Uri.EscapeDataString(text)}&langpair={Uri.EscapeDataString($"{from.Code}|{to.Code}")}";

            if (email.Length > 0)
                url += $"&de={Uri.EscapeDataString(email)}";

            return url;
        }

        // Servisin JSON cevabını çözer. Örnek cevap:
        // { "responseData": { "translatedText": "Hello world", "match": 0.98 }, "responseStatus": 200, "responseDetails": "" }
        private static TranslationResult ParseResponse(string json, string sourceText, Language from, Language to)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;

                int status = ReadStatus(root);
                string details = root.TryGetProperty("responseDetails", out JsonElement d) && d.ValueKind == JsonValueKind.String
                    ? d.GetString() ?? ""
                    : "";

                JsonElement data = root.GetProperty("responseData");
                string translated = data.GetProperty("translatedText").GetString() ?? "";
                double match = data.TryGetProperty("match", out JsonElement m) && m.ValueKind == JsonValueKind.Number ? m.GetDouble() : 0;

                // Günlük ücretsiz sınır dolduğunda servis uyarıyı çeviri metninin yerine yazar
                if (status == 429 || translated.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
                    throw new TranslationException("Çeviri servisinin günlük ücretsiz kullanım sınırı doldu. Yarın tekrar deneyin.");

                if (status != 200)
                    throw new TranslationException("Çeviri servisi isteği kabul etmedi: " + (details.Length > 0 ? details : $"durum kodu {status}"));

                if (string.IsNullOrWhiteSpace(translated))
                    throw new TranslationException("Servis boş bir çeviri döndürdü. Metni değiştirip tekrar deneyin.");

                return new TranslationResult(sourceText, WebUtility.HtmlDecode(translated), from, to, match);
            }
            catch (Exception ex) when (ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                throw new TranslationException("Çeviri servisinden beklenmeyen bir cevap geldi. Daha sonra tekrar deneyin.", ex);
            }
        }

        // responseStatus bazen sayı (200), bazen yazı ("403") olarak gelebiliyor; ikisini de oku
        private static int ReadStatus(JsonElement root)
        {
            if (!root.TryGetProperty("responseStatus", out JsonElement status))
                return 200;

            if (status.ValueKind == JsonValueKind.Number && status.TryGetInt32(out int number))
                return number;

            if (status.ValueKind == JsonValueKind.String && int.TryParse(status.GetString(), out int parsed))
                return parsed;

            return 200;
        }

        public void Dispose()
        {
            httpClient.Dispose();
        }
    }
}

using System.Text.Json;

namespace YMH219_Translator
{
    // Kişisel ayarlar. Kaynak koda YAZILMAZ; Belgeler\YMH219-Translator\ayarlar.json dosyasından okunur.
    // Bu dosya repoda yoktur (.gitignore), böylece e-posta / anahtar gibi bilgiler GitHub'a gitmez.
    //
    // Örnek ayarlar.json:
    // { "Email": "ornek@mail.com" }
    public class AppSettings
    {
        // MyMemory'e "de" parametresiyle gönderilirse günlük ücretsiz sınır 5.000'den 50.000 karaktere çıkar (isteğe bağlı)
        public string Email { get; set; } = "";

        public static string FilePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YMH219-Translator", "ayarlar.json");

        // Dosya yoksa veya bozuksa boş ayarlarla devam edilir; uygulama yine çalışır
        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is IOException || ex is JsonException || ex is UnauthorizedAccessException)
            {
                // Ayar dosyası okunamadı: varsayılan ayarlar kullanılır
            }

            return new AppSettings();
        }
    }
}

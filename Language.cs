namespace YMH219_Translator
{
    // Bir dil: ekranda görünen adı ve API'nin beklediği kodu (ör. "Türkçe", "tr")
    public record Language(string Name, string Code)
    {
        // ComboBox'ta görünen hali
        public override string ToString() => Name;

        // Uygulamadaki hazır dil listesi
        public static readonly IReadOnlyList<Language> All = new List<Language>
        {
            new Language("Türkçe", "tr"),
            new Language("İngilizce", "en"),
            new Language("Almanca", "de"),
            new Language("Fransızca", "fr"),
            new Language("İspanyolca", "es"),
            new Language("İtalyanca", "it"),
            new Language("Portekizce", "pt"),
            new Language("Rusça", "ru"),
            new Language("Arapça", "ar"),
            new Language("Japonca", "ja"),
            new Language("Korece", "ko"),
            new Language("Çince", "zh-CN")
        };

        public static Language FindByCode(string code)
        {
            return All.FirstOrDefault(l => l.Code == code) ?? All[0];
        }
    }
}

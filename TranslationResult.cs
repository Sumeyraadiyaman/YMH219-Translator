namespace YMH219_Translator
{
    // Tamamlanmış tek bir çeviri
    public class TranslationResult
    {
        public string SourceText { get; }
        public string TranslatedText { get; }
        public Language From { get; }
        public Language To { get; }
        public double Match { get; }        // Servisin çeviriden ne kadar emin olduğu (0 - 1)
        public DateTime Time { get; }

        public TranslationResult(string sourceText, string translatedText, Language from, Language to, double match)
        {
            SourceText = sourceText;
            TranslatedText = translatedText;
            From = from;
            To = to;
            Match = match;
            Time = DateTime.Now;
        }

        // Geçmiş listesinde görünen kısa hali
        public override string ToString()
        {
            string shortText = SourceText.Length > 40 ? SourceText[..40] + "..." : SourceText;
            return $"[{Time:HH:mm}] {From.Code} → {To.Code}: {shortText.Replace(Environment.NewLine, " ")}";
        }

        // Dosyaya kaydedilecek tam hali
        public string ToFileText()
        {
            return $"[{Time:dd.MM.yyyy HH:mm:ss}] {From.Name} → {To.Name}{Environment.NewLine}" +
                   $"  {SourceText}{Environment.NewLine}" +
                   $"  → {TranslatedText}{Environment.NewLine}";
        }
    }

    // Kullanıcıya gösterilecek anlaşılır mesajı taşıyan çeviri hatası
    public class TranslationException : Exception
    {
        public TranslationException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}

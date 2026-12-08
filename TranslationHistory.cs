using System.Text;

namespace YMH219_Translator
{
    // Yapılan çevirilerin geçmişi (en yeni en üstte)
    public class TranslationHistory
    {
        private readonly List<TranslationResult> items = new List<TranslationResult>();

        public IReadOnlyList<TranslationResult> Items => items;

        public void Add(TranslationResult result)
        {
            items.Insert(0, result); // En yeni başa eklenir
        }

        public void Clear()
        {
            items.Clear();
        }

        // Geçmişi okunabilir bir .txt dosyasına yazar
        public void SaveToFile(string path)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine($"Çeviri Geçmişi — {DateTime.Now:dd.MM.yyyy HH:mm}");
            text.AppendLine(new string('=', 40));

            // Dosyada eskiden yeniye sıralı olsun
            foreach (TranslationResult item in items.AsEnumerable().Reverse())
            {
                text.AppendLine(item.ToFileText());
            }

            File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
        }
    }
}

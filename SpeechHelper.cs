using System.Speech.Synthesis;

namespace YMH219_Translator
{
    // Çevrilen metni Windows'un konuşma motoruyla sesli okutur
    public class SpeechHelper : IDisposable
    {
        private readonly SpeechSynthesizer synthesizer = new SpeechSynthesizer();

        public bool IsSpeaking => synthesizer.State == SynthesizerState.Speaking;

        // Okuma bitince haber verir (arka plan iş parçacığından gelebilir)
        public event Action? SpeakCompleted;

        public SpeechHelper()
        {
            synthesizer.SpeakCompleted += (s, e) => SpeakCompleted?.Invoke();
        }

        // Metni verilen dilin sesiyle okur. O dilde ses yoksa false döner (okuma yapılmaz).
        public bool Speak(string text, Language language)
        {
            Stop();

            VoiceInfo? voice = FindVoice(language);
            if (voice == null)
                return false;

            synthesizer.SelectVoice(voice.Name);
            synthesizer.SetOutputToDefaultAudioDevice();
            synthesizer.SpeakAsync(text); // Arka planda okur, arayüz donmaz
            return true;
        }

        public void Stop()
        {
            synthesizer.SpeakAsyncCancelAll();
        }

        // Dil koduna uyan yüklü sesi bulur (ör. "tr" → Microsoft Tolga, "en" → Microsoft Zira)
        private VoiceInfo? FindVoice(Language language)
        {
            string prefix = language.Code.Split('-')[0];

            return synthesizer.GetInstalledVoices()
                .Where(v => v.Enabled)
                .Select(v => v.VoiceInfo)
                .FirstOrDefault(v => v.Culture.TwoLetterISOLanguageName.Equals(prefix, StringComparison.OrdinalIgnoreCase));
        }

        public void Dispose()
        {
            Stop();
            synthesizer.Dispose();
        }
    }
}

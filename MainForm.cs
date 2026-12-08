namespace YMH219_Translator
{
    // Ana pencere: dil seçimi, metin girişi, çeviri, sesli okuma ve çeviri geçmişi.
    // Arayüz kodla oluşturulmuştur (BuildUi metodu).
    public class MainForm : Form
    {
        // Pembe - mint renk paleti
        private static readonly Color PinkColor = Color.FromArgb(236, 64, 122);
        private static readonly Color MintColor = Color.FromArgb(38, 166, 154);
        private static readonly Color LightMintColor = Color.FromArgb(77, 182, 172);
        private static readonly Color LavenderColor = Color.FromArgb(171, 130, 220);
        private static readonly Color GrayColor = Color.FromArgb(176, 176, 176);
        private static readonly Color DisabledColor = Color.FromArgb(215, 215, 215);
        private static readonly Color TextColor = Color.FromArgb(55, 45, 50);

        private readonly AppSettings settings = AppSettings.Load();
        private readonly CeviriServisi service;
        private readonly TranslationHistory history = new TranslationHistory();
        private readonly SpeechHelper speech = new SpeechHelper();

        private CancellationTokenSource? requestCancellation; // Pencere kapanırken süren isteği iptal etmek için
        private bool isTranslating = false;

        private ComboBox cmbFrom = null!;
        private ComboBox cmbTo = null!;
        private Button btnSwap = null!;
        private TextBox txtSource = null!;
        private TextBox txtResult = null!;
        private Label lblCount = null!;
        private Label lblMatch = null!;
        private Button btnTranslate = null!;
        private ProgressBar pbLoading = null!;
        private Button btnSpeak = null!;
        private Button btnCopy = null!;
        private Button btnClear = null!;
        private ListBox lstHistory = null!;
        private Button btnSaveHistory = null!;
        private Button btnClearHistory = null!;
        private Label lblStatus = null!;

        public MainForm()
        {
            service = new CeviriServisi(settings.Email);
            BuildUi();

            btnTranslate.Click += async (s, e) => await TranslateAsync();
            btnSwap.Click += (s, e) => SwapLanguages();
            btnSpeak.Click += (s, e) => ToggleSpeak();
            btnCopy.Click += (s, e) => CopyResult();
            btnClear.Click += (s, e) => ClearTexts();
            btnSaveHistory.Click += (s, e) => SaveHistory();
            btnClearHistory.Click += (s, e) => ClearHistory();
            lstHistory.SelectedIndexChanged += (s, e) => ShowHistoryItem();
            txtSource.TextChanged += (s, e) => UpdateCounter();
            txtResult.TextChanged += (s, e) => UpdateControls();
            txtSource.KeyDown += TxtSource_KeyDown;
            speech.SpeakCompleted += () => TryRunOnUi(UpdateControls);
            FormClosing += MainForm_FormClosing;

            UpdateCounter();
            UpdateControls();

            string limit = settings.Email.Length > 0 ? "50.000 karakter/gün (e-posta tanımlı)" : "5.000 karakter/gün";
            SetStatus($"Hazır. Servis: MyMemory · Ücretsiz sınır: {limit} · Ctrl+Enter ile çevirebilirsiniz.", TextColor);
        }

        #region Çeviri

        // Metni çevirir. async/await sayesinde istek sürerken arayüz donmaz.
        private async Task TranslateAsync()
        {
            if (isTranslating)
                return;

            Language from = (Language)cmbFrom.SelectedItem!;
            Language to = (Language)cmbTo.SelectedItem!;

            requestCancellation = new CancellationTokenSource();
            SetTranslating(true);
            SetStatus($"Çevriliyor ({from.Name} → {to.Name})...", Color.DimGray);

            try
            {
                // await: istek gidip gelene kadar bu metot "bekler" ama pencere çalışmaya devam eder
                TranslationResult result = await service.TranslateAsync(txtSource.Text, from, to, requestCancellation.Token);

                txtResult.Text = result.TranslatedText;
                lblMatch.Text = $"Eşleşme: %{Math.Clamp(result.Match, 0, 1) * 100:F0}";

                history.Add(result);
                RefreshHistory();
                SetStatus($"Çeviri tamamlandı ({from.Name} → {to.Name}).", MintColor);
            }
            catch (TranslationException ex)
            {
                // Servis sınıfı hatayı zaten anlaşılır bir mesaja çevirdi
                SetStatus(ex.Message, Color.Red);
                MessageBox.Show(ex.Message, "Çeviri yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (OperationCanceledException)
            {
                // Pencere kapanırken istek iptal edildi; bir şey göstermeye gerek yok
            }
            catch (Exception ex)
            {
                SetStatus("Beklenmeyen bir hata oluştu.", Color.Red);
                MessageBox.Show("Beklenmeyen bir hata oluştu, ancak uygulama çalışmaya devam ediyor.\n\nAyrıntı: " + ex.Message,
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                requestCancellation?.Dispose();
                requestCancellation = null;
                SetTranslating(false);
            }
        }

        // Ctrl+Enter ile çevir
        private async void TxtSource_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await TranslateAsync();
            }
        }

        // Kaynak ve hedef dili (ve metinleri) yer değiştirir
        private void SwapLanguages()
        {
            object? from = cmbFrom.SelectedItem;
            cmbFrom.SelectedItem = cmbTo.SelectedItem;
            cmbTo.SelectedItem = from;

            if (txtResult.Text.Length > 0)
            {
                (txtSource.Text, txtResult.Text) = (txtResult.Text, txtSource.Text);
                lblMatch.Text = "";
            }
        }

        private void SetTranslating(bool translating)
        {
            isTranslating = translating;
            pbLoading.Visible = translating;
            btnTranslate.Text = translating ? "Çevriliyor..." : "Çevir";
            UseWaitCursor = translating;
            UpdateControls();
        }

        #endregion

        #region Sesli okuma, kopyalama, temizleme

        private void ToggleSpeak()
        {
            if (speech.IsSpeaking)
            {
                speech.Stop();
                UpdateControls();
                return;
            }

            Language to = (Language)cmbTo.SelectedItem!;
            try
            {
                if (!speech.Speak(txtResult.Text, to))
                {
                    MessageBox.Show(
                        $"Bilgisayarınızda {to.Name} bir konuşma sesi yüklü değil.\n\n" +
                        "Windows Ayarlar → Zaman ve dil → Konuşma bölümünden ses ekleyebilirsiniz.",
                        "Ses bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SetStatus($"Çeviri {to.Name} sesle okunuyor...", LavenderColor);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Metin okunamadı. Hoparlörünüzü kontrol edin.\n\nAyrıntı: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            UpdateControls();
        }

        private void CopyResult()
        {
            if (txtResult.Text.Length == 0)
                return;

            try
            {
                Clipboard.SetText(txtResult.Text);
                SetStatus("Çeviri panoya kopyalandı.", MintColor);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                SetStatus("Pano şu anda kullanılamıyor, tekrar deneyin.", Color.Red);
            }
        }

        private void ClearTexts()
        {
            speech.Stop();
            txtSource.Clear();
            txtResult.Clear();
            lblMatch.Text = "";
            txtSource.Focus();
            UpdateControls();
        }

        #endregion

        #region Geçmiş

        private void RefreshHistory()
        {
            lstHistory.BeginUpdate();
            lstHistory.Items.Clear();
            foreach (TranslationResult item in history.Items)
                lstHistory.Items.Add(item);
            lstHistory.EndUpdate();
            UpdateControls();
        }

        // Geçmişten bir satıra tıklanınca o çeviriyi geri getir
        private void ShowHistoryItem()
        {
            if (lstHistory.SelectedItem is not TranslationResult item)
                return;

            cmbFrom.SelectedItem = item.From;
            cmbTo.SelectedItem = item.To;
            txtSource.Text = item.SourceText;
            txtResult.Text = item.TranslatedText;
            lblMatch.Text = $"Eşleşme: %{Math.Clamp(item.Match, 0, 1) * 100:F0}";
        }

        private void SaveHistory()
        {
            if (history.Items.Count == 0)
                return;

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Çeviri geçmişini kaydet",
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"ceviri_gecmisi_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                history.SaveToFile(dialog.FileName);
                SetStatus($"{history.Items.Count} çeviri kaydedildi: {dialog.FileName}", MintColor);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya kaydedilemedi.\n\nAyrıntı: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearHistory()
        {
            if (history.Items.Count == 0)
                return;

            if (MessageBox.Show("Çeviri geçmişi silinecek. Emin misiniz?", "Geçmişi temizle",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            history.Clear();
            RefreshHistory();
            SetStatus("Geçmiş temizlendi.", TextColor);
        }

        #endregion

        #region Yardımcı metotlar

        // Girilen metnin bayt sayısını gösterir (servis en fazla 500 bayt kabul ediyor)
        private void UpdateCounter()
        {
            int bytes = CeviriServisi.GetByteCount(txtSource.Text);
            lblCount.Text = $"{bytes} / {CeviriServisi.MaxBytes} bayt";
            lblCount.ForeColor = bytes > CeviriServisi.MaxBytes ? Color.Red : Color.DimGray;
            UpdateControls();
        }

        private void UpdateControls()
        {
            bool hasSource = txtSource.Text.Trim().Length > 0;
            bool hasResult = txtResult.Text.Length > 0;

            btnTranslate.Enabled = !isTranslating && hasSource;
            btnSwap.Enabled = !isTranslating;
            cmbFrom.Enabled = !isTranslating;
            cmbTo.Enabled = !isTranslating;
            btnSpeak.Enabled = hasResult && !isTranslating;
            btnSpeak.Text = speech.IsSpeaking ? "■ Durdur" : "Sesli Oku";
            btnCopy.Enabled = hasResult;
            btnSaveHistory.Enabled = history.Items.Count > 0;
            btnClearHistory.Enabled = history.Items.Count > 0;
        }

        private void SetStatus(string text, Color color)
        {
            lblStatus.Text = "Durum: " + text;
            lblStatus.ForeColor = color;
        }

        private void TryRunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            try
            {
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
                // Pencere kapanıyor
            }
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            requestCancellation?.Cancel(); // Süren isteği iptal et
            speech.Dispose();
            service.Dispose();
        }

        #endregion

        #region Arayüz

        private void BuildUi()
        {
            Text = "Çok Dilli Çeviri";
            ClientSize = new Size(1000, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F);
            DoubleBuffered = true;
            BackgroundImage = PinkBackground.Create(ClientSize);
            BackgroundImageLayout = ImageLayout.None;

            // Üst satır: dil seçimi
            Label lblFrom = CreateTitle("Kaynak dil:", PinkColor, new Point(15, 22));
            cmbFrom = CreateLanguageBox(new Point(115, 18), "tr");
            btnSwap = new Button
            {
                Text = "⇄",
                Location = new Point(472, 14),
                Size = new Size(56, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = PinkColor,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSwap.FlatAppearance.BorderColor = Color.FromArgb(240, 180, 200);
            Label lblTo = CreateTitle("Hedef dil:", MintColor, new Point(545, 22));
            cmbTo = CreateLanguageBox(new Point(640, 18), "en");

            // Metin kutuları
            txtSource = CreateTextBox(new Point(15, 60), readOnly: false);
            txtSource.PlaceholderText = "Çevrilecek metni yazın...";
            txtSource.MaxLength = 2000;
            txtResult = CreateTextBox(new Point(515, 60), readOnly: true);
            txtResult.PlaceholderText = "Çeviri burada görünecek";

            lblCount = new Label { Location = new Point(15, 296), AutoSize = true, ForeColor = Color.DimGray };
            lblMatch = new Label { Location = new Point(515, 296), AutoSize = true, ForeColor = Color.DimGray };

            // Butonlar
            btnTranslate = CreateButton("Çevir", PinkColor, new Point(15, 325), 200);
            btnTranslate.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            pbLoading = new ProgressBar
            {
                Location = new Point(225, 336),
                Size = new Size(150, 16),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 25,
                Visible = false
            };
            btnSpeak = CreateButton("Sesli Oku", LavenderColor, new Point(515, 325), 150);
            btnCopy = CreateButton("Kopyala", LightMintColor, new Point(675, 325), 150);
            btnClear = CreateButton("Temizle", GrayColor, new Point(835, 325), 150);

            // Geçmiş
            Label lblHistory = CreateTitle("Çeviri geçmişi (tıklayınca geri gelir)", PinkColor, new Point(15, 380));
            lstHistory = new ListBox
            {
                Location = new Point(15, 405),
                Size = new Size(810, 150),
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = TextColor,
                IntegralHeight = false
            };
            btnSaveHistory = CreateButton("Geçmişi Kaydet", MintColor, new Point(835, 405), 150);
            btnClearHistory = CreateButton("Geçmişi Temizle", GrayColor, new Point(835, 452), 150);

            lblStatus = new Label
            {
                Location = new Point(15, 565),
                Size = new Size(970, 28),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TextColor
            };

            Controls.AddRange(new Control[]
            {
                lblFrom, cmbFrom, btnSwap, lblTo, cmbTo,
                txtSource, txtResult, lblCount, lblMatch,
                btnTranslate, pbLoading, btnSpeak, btnCopy, btnClear,
                lblHistory, lstHistory, btnSaveHistory, btnClearHistory, lblStatus
            });

            // Yazıların arkasında düz renk kutu kalmasın, desen görünsün
            foreach (Control control in Controls)
            {
                if (control is Label)
                    control.BackColor = Color.Transparent;
            }

            ActiveControl = txtSource;
        }

        private static ComboBox CreateLanguageBox(Point location, string defaultCode)
        {
            ComboBox box = new ComboBox
            {
                Location = location,
                Width = 345,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F)
            };

            foreach (Language language in Language.All)
                box.Items.Add(language);

            box.SelectedItem = Language.FindByCode(defaultCode);
            return box;
        }

        private static TextBox CreateTextBox(Point location, bool readOnly)
        {
            return new TextBox
            {
                Location = location,
                Size = new Size(470, 230),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = readOnly,
                BackColor = Color.White, // Salt okunur kutu da beyaz kalsın
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 12F)
            };
        }

        private static Label CreateTitle(string text, Color color, Point location)
        {
            return new Label
            {
                Text = text,
                Location = location,
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = color
            };
        }

        // Düz, renkli bir buton oluşturur; pasifken otomatik griye döner
        private static Button CreateButton(string text, Color color, Point location, int width)
        {
            Button button = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(width, 40),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = color,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.EnabledChanged += (s, e) => button.BackColor = button.Enabled ? color : DisabledColor;
            return button;
        }

        #endregion
    }
}

using System.Diagnostics;
using FaceRecognition.Models;
using FaceRecognition.Services;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace FaceRecognition;

/// <summary>
/// Ana form: görüntü kaynağı (kamera / dosya), yüz algılama, örnek ekleme, eğitim ve tanıma sonucu.
/// Kapsam: yalnızca ders kapsamında, yerel ve gönüllü örneklerle kullanım içindir.
/// </summary>
public class MainForm : Form
{
    private readonly string _appDataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YMH219-FaceRecognition");

    private readonly CameraService _camera = new CameraService();
    private readonly FaceRecognizerService _recognizer = new FaceRecognizerService();
    private readonly System.Windows.Forms.Timer _frameTimer = new System.Windows.Forms.Timer { Interval = 40 };

    private FaceDetector _detector;
    private FaceDataset _dataset;
    private string _detectedFacesFolder;

    private Mat _currentFrame;                 // Son işlenen orijinal görüntü (örnek eklemek için)
    private List<RecognitionResult> _lastResults = new List<RecognitionResult>();
    private DateTime _lastSavedDetection = DateTime.MinValue;
    private string _lastLoggedLabel;

    // Kontroller
    private PictureBox _pictureBox;
    private Button _startCameraButton;
    private Button _stopCameraButton;
    private Button _openImageButton;
    private TextBox _labelBox;
    private Button _addSampleButton;
    private Button _trainButton;
    private Button _openFolderButton;
    private ListBox _labelList;
    private NumericUpDown _thresholdInput;
    private CheckBox _saveDetectedCheck;
    private Label _resultLabel;
    private ListBox _logList;
    private ToolStripStatusLabel _statusLabel;

    public MainForm()
    {
        Text = "YMH219 - OpenCV ile Yüz Algılama ve Tanıma";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new System.Drawing.Size(1150, 720);
        MinimumSize = new System.Drawing.Size(1000, 640);
        Font = new Font("Segoe UI", 9.5f);

        BuildUi();
        _frameTimer.Tick += FrameTimer_Tick;
        Load += (s, e) => InitializeServices();
    }

    #region Arayüz

    private void BuildUi()
    {
        var status = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel();
        status.Items.Add(_statusLabel);

        _pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(30, 30, 30)
        };

        var right = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 330,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(6)
        };

        // Kaynak
        var sourceGroup = MakeGroup("Görüntü Kaynağı", 95);
        _startCameraButton = MakeButton("Kamera Başlat", 6, 24, 100);
        _stopCameraButton = MakeButton("Kamera Durdur", 110, 24, 100);
        _openImageButton = MakeButton("Görüntü Seç", 214, 24, 92);
        _startCameraButton.Click += StartCameraButton_Click;
        _stopCameraButton.Click += (s, e) => StopCamera();
        _openImageButton.Click += OpenImageButton_Click;
        var sourceInfo = new Label { Text = "Kamerayı başlatın veya bir resim dosyası seçin.", Location = new System.Drawing.Point(6, 62), AutoSize = true, ForeColor = Color.DimGray };
        sourceGroup.Controls.AddRange(new Control[] { _startCameraButton, _stopCameraButton, _openImageButton, sourceInfo });

        // Örnek ekleme ve eğitim
        var trainGroup = MakeGroup("Örnek Ekleme ve Eğitim", 300);
        var labelTitle = new Label { Text = "Etiket (gönüllü kişinin adı):", Location = new System.Drawing.Point(6, 24), AutoSize = true };
        _labelBox = new TextBox { Location = new System.Drawing.Point(6, 46), Width = 300 };
        _addSampleButton = MakeButton("Görüntüdeki Yüzü Örnek Olarak Ekle", 6, 76, 300);
        _labelList = new ListBox { Location = new System.Drawing.Point(6, 112), Size = new System.Drawing.Size(300, 90), IntegralHeight = false };
        _trainButton = MakeButton("Modeli Eğit", 6, 208, 148);
        _openFolderButton = MakeButton("Örnek Klasörünü Aç", 158, 208, 148);
        var thresholdTitle = new Label { Text = "Bilinmiyor eşiği (mesafe):", Location = new System.Drawing.Point(6, 248), AutoSize = true };
        _thresholdInput = new NumericUpDown { Location = new System.Drawing.Point(180, 245), Width = 70, Minimum = 20, Maximum = 200, Value = 80 };
        _saveDetectedCheck = new CheckBox { Text = "Algılanan yüzleri klasöre kaydet", Location = new System.Drawing.Point(6, 274), AutoSize = true };
        _addSampleButton.Click += AddSampleButton_Click;
        _trainButton.Click += (s, e) => TrainModel(showMessage: true);
        _openFolderButton.Click += OpenFolderButton_Click;
        _thresholdInput.ValueChanged += (s, e) => _recognizer.UnknownThreshold = (double)_thresholdInput.Value;
        trainGroup.Controls.AddRange(new Control[]
        {
            labelTitle, _labelBox, _addSampleButton, _labelList, _trainButton, _openFolderButton,
            thresholdTitle, _thresholdInput, _saveDetectedCheck
        });

        // Sonuç
        var resultGroup = MakeGroup("Tanıma Sonucu", 230);
        _resultLabel = new Label
        {
            Location = new System.Drawing.Point(6, 24),
            Size = new System.Drawing.Size(300, 50),
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Text = "-"
        };
        _logList = new ListBox { Location = new System.Drawing.Point(6, 78), Size = new System.Drawing.Size(300, 140), IntegralHeight = false, HorizontalScrollbar = true };
        resultGroup.Controls.AddRange(new Control[] { _resultLabel, _logList });

        right.Controls.AddRange(new Control[] { sourceGroup, trainGroup, resultGroup });

        Controls.Add(_pictureBox);
        Controls.Add(right);
        Controls.Add(status);
    }

    private static GroupBox MakeGroup(string text, int height) =>
        new GroupBox { Text = text, Width = 314, Height = height };

    private static Button MakeButton(string text, int x, int y, int width) =>
        new Button { Text = text, Location = new System.Drawing.Point(x, y), Size = new System.Drawing.Size(width, 30) };

    #endregion

    #region Başlatma

    private void InitializeServices()
    {
        _dataset = new FaceDataset(Path.Combine(_appDataFolder, "Dataset"));
        _detectedFacesFolder = Path.Combine(_appDataFolder, "DetectedFaces");

        string cascadePath = Path.Combine(AppContext.BaseDirectory, "Data", "haarcascade_frontalface_default.xml");
        try
        {
            _detector = new FaceDetector(cascadePath);
        }
        catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidOperationException || ex is IOException ||
                                   ex is TypeInitializationException || ex is DllNotFoundException)
        {
            // TypeInitialization/DllNotFound: OpenCV yerel kütüphanesi yüklenemedi (NuGet geri yüklemesi eksik olabilir)
            _detector = null;
            ShowError("Yüz algılama modeli yüklenemedi. Görüntüler gösterilir ancak yüz algılama yapılamaz.\n\n" +
                      $"Beklenen dosya: {cascadePath}\nAyrıntı: {ex.Message}");
        }

        RefreshLabelList();

        // Daha önce eklenmiş örnekler varsa modeli sessizce eğit
        if (_dataset.GetLabels().Count >= FaceRecognizerService.MinimumLabelCount)
            TrainModel(showMessage: false);

        UpdateControls();
    }

    #endregion

    #region Kamera ve görüntü

    private void StartCameraButton_Click(object sender, EventArgs e)
    {
        try
        {
            _camera.Start(0);
            _lastLoggedLabel = null;
            _frameTimer.Start();
            Log("Kamera başlatıldı.");
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is OpenCVException)
        {
            ShowError(ex.Message);
        }
        UpdateControls();
    }

    private void StopCamera()
    {
        if (!_camera.IsRunning) return;

        _frameTimer.Stop();
        _camera.Stop();
        Log("Kamera durduruldu.");
        UpdateControls();
    }

    private void FrameTimer_Tick(object sender, EventArgs e)
    {
        Mat frame = _camera.ReadFrame();
        if (frame == null)
        {
            StopCamera();
            ShowError("Kameradan görüntü alınamadı. Kamera bağlantısı kesilmiş olabilir.");
            return;
        }

        Cv2.Flip(frame, frame, FlipMode.Y); // Ayna görüntüsü: kullanıcı için daha doğal
        ProcessFrame(frame, logEveryResult: false);
    }

    private void OpenImageButton_Click(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Görüntü dosyaları (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
            Title = "Görüntü seç"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        StopCamera();
        try
        {
            Mat image = ImageFileHelper.Read(dialog.FileName);
            Log("Görüntü açıldı: " + Path.GetFileName(dialog.FileName));
            ProcessFrame(image, logEveryResult: true);
        }
        catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is OpenCVException)
        {
            ShowError("Görüntü açılamadı: " + ex.Message);
        }
        UpdateControls();
    }

    /// <summary>
    /// Görüntüdeki yüzleri bulur, tanır, işaretler ve PictureBox'ta gösterir.
    /// Bu metot frame nesnesinin sahipliğini alır (eski kareyi kendisi Dispose eder).
    /// </summary>
    private void ProcessFrame(Mat frame, bool logEveryResult)
    {
        var results = new List<RecognitionResult>();

        if (_detector != null)
        {
            foreach (Rect rect in _detector.DetectFaces(frame))
            {
                using Mat face = FaceDetector.ExtractFace(frame, rect);
                results.Add(_recognizer.Predict(face, rect));
                SaveDetectedFaceIfEnabled(face);
            }
        }

        // Orijinal kareyi sakla (örnek ekleme için), üzerine çizim yapılacak kopyayı ayrı tut
        _currentFrame?.Dispose();
        _currentFrame = frame;
        _lastResults = results;

        using (Mat display = frame.Clone())
        {
            foreach (RecognitionResult result in results)
                DrawResult(display, result);
            ShowImage(display);
        }

        UpdateResultPanel(results, logEveryResult);
        UpdateControls();
    }

    private static void DrawResult(Mat image, RecognitionResult result)
    {
        Scalar color = result.Distance < 0 ? Scalar.Orange : (result.IsKnown ? Scalar.LimeGreen : Scalar.Red);
        Cv2.Rectangle(image, result.FaceRect, color, 2);

        string text = result.Distance < 0
            ? "Yuz"
            : $"{ImageFileHelper.ToAscii(result.Label)} ({result.SimilarityScore:0})";

        int y = Math.Max(result.FaceRect.Y - 10, 20);
        var origin = new OpenCvSharp.Point(result.FaceRect.X, y);
        Cv2.PutText(image, text, origin, HersheyFonts.HersheySimplex, 0.7, Scalar.Black, 4);
        Cv2.PutText(image, text, origin, HersheyFonts.HersheySimplex, 0.7, color, 2);
    }

    private void ShowImage(Mat image)
    {
        Bitmap bitmap = BitmapConverter.ToBitmap(image);
        Image old = _pictureBox.Image;
        _pictureBox.Image = bitmap;
        old?.Dispose(); // Bellek sızıntısını önlemek için eski resim serbest bırakılır
    }

    private void SaveDetectedFaceIfEnabled(Mat face)
    {
        // Kamera akışında saniyede en fazla bir yüz kaydedilir
        if (!_saveDetectedCheck.Checked || (DateTime.Now - _lastSavedDetection).TotalSeconds < 1)
            return;

        try
        {
            Directory.CreateDirectory(_detectedFacesFolder);
            ImageFileHelper.Write(Path.Combine(_detectedFacesFolder, $"yuz_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png"), face);
            _lastSavedDetection = DateTime.Now;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            _saveDetectedCheck.Checked = false;
            ShowError("Algılanan yüz kaydedilemedi: " + ex.Message);
        }
    }

    #endregion

    #region Örnek ekleme ve eğitim

    private void AddSampleButton_Click(object sender, EventArgs e)
    {
        string label;
        try
        {
            label = FaceDataset.ValidateLabel(_labelBox.Text);
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
            _labelBox.Focus();
            return;
        }

        if (_currentFrame == null || _lastResults.Count == 0)
        {
            ShowError("Görüntüde yüz bulunamadı. Önce kamerayı başlatın veya yüz içeren bir resim seçin.");
            return;
        }

        // Birden fazla yüz varsa en büyüğü (kameraya en yakın olan) örnek olarak alınır
        RecognitionResult largest = _lastResults.OrderByDescending(r => r.FaceRect.Width * r.FaceRect.Height).First();
        try
        {
            using Mat face = FaceDetector.ExtractFace(_currentFrame, largest.FaceRect);
            _dataset.AddSample(label, face);
            Log($"Örnek eklendi: {label} (toplam {_dataset.GetSampleCount(label)})");
            RefreshLabelList();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException)
        {
            ShowError("Örnek kaydedilemedi: " + ex.Message);
        }
    }

    private void TrainModel(bool showMessage)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            _recognizer.UnknownThreshold = (double)_thresholdInput.Value;
            _recognizer.Train(_dataset);
            Log($"Model eğitildi: {_recognizer.TrainedLabelCount} etiket, {_recognizer.TrainedSampleCount} örnek.");
            if (showMessage)
                MessageBox.Show(this, $"Model eğitildi.\n{_recognizer.TrainedLabelCount} etiket, {_recognizer.TrainedSampleCount} örnek kullanıldı.",
                    "Eğitim tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (InvalidOperationException ex)
        {
            if (showMessage) ShowError(ex.Message);
        }
        catch (OpenCVException ex)
        {
            if (showMessage) ShowError("OpenCV eğitim hatası: " + ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
            UpdateControls();
        }
    }

    private void OpenFolderButton_Click(object sender, EventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_dataset.RootFolder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_dataset.RootFolder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is IOException)
        {
            ShowError("Klasör açılamadı: " + ex.Message);
        }
    }

    private void RefreshLabelList()
    {
        _labelList.Items.Clear();
        List<string> labels = _dataset.GetLabels();
        foreach (string label in labels)
            _labelList.Items.Add($"{label}  -  {_dataset.GetSampleCount(label)} örnek");

        if (labels.Count == 0)
            _labelList.Items.Add("(henüz örnek yok)");
    }

    #endregion

    #region Sonuç ve durum

    private void UpdateResultPanel(List<RecognitionResult> results, bool logEveryResult)
    {
        if (results.Count == 0)
        {
            _resultLabel.Text = _detector == null ? "Yüz algılama devre dışı" : "Yüz algılanmadı";
            _resultLabel.ForeColor = Color.DimGray;
            if (logEveryResult) Log("Görüntüde yüz bulunamadı.");
            return;
        }

        RecognitionResult main = results.OrderByDescending(r => r.FaceRect.Width * r.FaceRect.Height).First();
        _resultLabel.Text = (results.Count > 1 ? $"{results.Count} yüz algılandı\n" : string.Empty) + main;
        _resultLabel.ForeColor = main.Distance < 0 ? Color.DarkOrange : (main.IsKnown ? Color.ForestGreen : Color.Firebrick);

        if (logEveryResult)
        {
            foreach (RecognitionResult r in results)
                Log(r.ToString());
        }
        else if (main.Label != _lastLoggedLabel)
        {
            // Kamera akışında yalnızca sonuç değiştiğinde günlüğe yaz
            _lastLoggedLabel = main.Label;
            Log(main.ToString());
        }
    }

    private void UpdateControls()
    {
        bool cameraRunning = _camera.IsRunning;
        _startCameraButton.Enabled = !cameraRunning;
        _stopCameraButton.Enabled = cameraRunning;
        _addSampleButton.Enabled = _detector != null && _lastResults.Count > 0;
        _trainButton.Enabled = _dataset != null;

        string model = _recognizer.IsTrained
            ? $"Model: eğitildi ({_recognizer.TrainedLabelCount} etiket)"
            : "Model: eğitilmedi (en az 2 etiket gerekir)";
        string source = cameraRunning ? "Kaynak: kamera" : (_currentFrame != null ? "Kaynak: görüntü dosyası" : "Kaynak: yok");
        string detector = _detector != null ? "Algılayıcı: hazır" : "Algılayıcı: YÜKLENEMEDİ";
        _statusLabel.Text = $"{source}   |   {detector}   |   {model}   |   Örnek klasörü: {_dataset?.RootFolder}";
    }

    private void Log(string text)
    {
        _logList.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
        _logList.TopIndex = _logList.Items.Count - 1;
    }

    private void ShowError(string message)
    {
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _frameTimer.Stop();
        _camera.Dispose();
        _recognizer.Dispose();
        _detector?.Dispose();
        _currentFrame?.Dispose();
        base.OnFormClosing(e);
    }

    #endregion
}

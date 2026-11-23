using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace YMH219_FaceRecognition;

public partial class Form1 : Form
{
    private readonly FaceSampleStore _samples;
    private readonly FaceAnalyzer _analyzer;
    private readonly System.Windows.Forms.Timer _cameraTimer = new() { Interval = 70 };
    private VideoCapture? _camera;
    private Mat? _currentFrame;
    private IReadOnlyList<FaceMatch> _lastMatches = [];
    private PictureBox _preview = null!;
    private TextBox _label = null!;
    private ListBox _classList = null!;
    private Label _status = null!, _result = null!, _requirements = null!;
    private Button _cameraButton = null!;

    public Form1() : this(new FaceSampleStore()) { }

    public Form1(FaceSampleStore sampleStore)
    {
        InitializeComponent();
        _samples = sampleStore;
        var cascadePath = Path.Combine(AppContext.BaseDirectory, "Assets", "haarcascade_frontalface_default.xml");
        _analyzer = new FaceAnalyzer(cascadePath);
        BuildInterface(); RefreshClasses();
        _cameraTimer.Tick += (_, _) => ReadCameraFrame();
        FormClosing += (_, _) => StopCamera();
        FormClosed += (_, _) => { _cameraTimer.Dispose(); _currentFrame?.Dispose(); _analyzer.Dispose(); _preview.Image?.Dispose(); };
    }

    private void BuildInterface()
    {
        Text = "Yerel Yüz Atölyesi — YMH219"; StartPosition = FormStartPosition.CenterScreen; MinimumSize = new System.Drawing.Size(900, 620); ClientSize = new System.Drawing.Size(1180, 790); BackColor = Color.FromArgb(243, 245, 242);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2, RowCount = 2 }; root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); Controls.Add(root);
        var header = new Panel { Dock = DockStyle.Fill };
        header.Controls.Add(new Label { Text = "YEREL YÜZ ATÖLYESİ", Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Color.FromArgb(46, 68, 56), AutoSize = true, Location = new System.Drawing.Point(0, 0) });
        header.Controls.Add(new Label { Text = "ALGILAMA  /  GÖNÜLLÜ ÖRNEKLER  /  YEREL EĞİTİM", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.FromArgb(128, 151, 127), AutoSize = true, Location = new System.Drawing.Point(3, 45) }); root.Controls.Add(header); root.SetColumnSpan(header, 2);

        var side = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18), RowCount = 9, ColumnCount = 1, Margin = new Padding(0, 0, 14, 0) };
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 46)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); side.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 62)); root.Controls.Add(side, 0, 1);
        side.Controls.Add(Caption("KİŞİ ETİKETİ"), 0, 0);
        _label = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), PlaceholderText = "Örn. Gönüllü A" }; side.Controls.Add(_label, 0, 1);
        var choose = ActionButton("GÖRÜNTÜ SEÇ  ·  TEST ET", Color.FromArgb(50, 121, 94)); choose.Click += (_, _) => ChooseImage(); side.Controls.Add(choose, 0, 2);
        var add = ActionButton("BU YÜZÜ ETİKETE EKLE", Color.FromArgb(231, 239, 230), Color.FromArgb(54, 86, 65)); add.Click += (_, _) => AddCurrentSample(); side.Controls.Add(add, 0, 3);
        var train = ActionButton("MODELİ EĞİT", Color.FromArgb(232, 225, 204), Color.FromArgb(106, 83, 52)); train.Click += (_, _) => TrainModel(); side.Controls.Add(train, 0, 4);
        side.Controls.Add(Caption("YEREL ÖRNEKLER · HER ETİKETTE EN AZ 2"), 0, 5);
        _classList = new ListBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(248, 250, 247), Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(54, 77, 61) }; side.Controls.Add(_classList, 0, 6);
        _requirements = new Label { Text = "En az 2 etiket ve her etikette 2 yüz örneği gerekir.", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(119, 134, 118), TextAlign = ContentAlignment.MiddleLeft }; side.Controls.Add(_requirements, 0, 7);
        var privacy = new Label { Text = "Yüz örnekleri bu cihazdaki AppData'da tutulur. Test fotoğrafı otomatik eklenmez.", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(102, 122, 106) }; side.Controls.Add(privacy, 0, 8);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, BackColor = Color.White, Padding = new Padding(18) }; main.RowStyles.Add(new RowStyle(SizeType.Absolute, 45)); main.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); main.RowStyles.Add(new RowStyle(SizeType.Absolute, 88)); root.Controls.Add(main, 1, 1);
        var toolbar = new Panel { Dock = DockStyle.Fill };
        _cameraButton = ActionButton("KAMERAYI BAŞLAT", Color.FromArgb(44, 83, 73)); _cameraButton.Dock = DockStyle.Left; _cameraButton.Width = 180; _cameraButton.Click += (_, _) => ToggleCamera(); toolbar.Controls.Add(_cameraButton);
        var select = ActionButton("GÖRÜNTÜ SEÇ", Color.FromArgb(236, 240, 233), Color.FromArgb(62, 84, 69)); select.Dock = DockStyle.Right; select.Width = 140; select.Click += (_, _) => ChooseImage(); toolbar.Controls.Add(select);
        main.Controls.Add(toolbar, 0, 0);
        _preview = new PictureBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(232, 237, 231), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.None }; main.Controls.Add(_preview, 0, 1);
        var foot = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        _result = new Label { Text = "Bekliyor · Bir görüntü seçin veya kamerayı açın.", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.FromArgb(46, 91, 68), Dock = DockStyle.Top, Height = 28 };
        _status = new Label { Text = "OpenCV Haar yüz algılama · LBPH etiketleme", Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(119, 134, 118), Dock = DockStyle.Bottom, Height = 25 };
        foot.Controls.Add(_result); foot.Controls.Add(_status); main.Controls.Add(foot, 0, 2);
    }

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(113, 136, 114), Font = new Font("Segoe UI", 8, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
    private static Button ActionButton(string text, Color back, Color? fore = null) => new() { Text = text, Height = 42, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = fore ?? Color.White, Font = new Font("Segoe UI", 8, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 2, 0, 2) };

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Görüntüler|*.jpg;*.jpeg;*.png;*.bmp", Title = "Bir yüz görüntüsü seçin" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var source = Cv2.ImRead(dialog.FileName, ImreadModes.Color);
            if (source.Empty()) { ShowError("Bu dosyadan görüntü okunamadı. Farklı bir JPG veya PNG seçin."); return; }
            SetCurrentFrame(source);
            _status.Text = $"Test görüntüsü · {Path.GetFileName(dialog.FileName)} · Eğitim kümesine eklenmedi";
        }
        catch (Exception ex) { ShowError($"Görüntü açılamadı: {ex.Message}"); }
    }

    private void SetCurrentFrame(Mat source)
    {
        _currentFrame?.Dispose(); _currentFrame = source.Clone();
        using var annotated = source.Clone();
        _lastMatches = _analyzer.Analyze(annotated);
        ReplacePreview(BitmapConverter.ToBitmap(annotated));
        if (_lastMatches.Count == 0) _result.Text = "Yüz bulunamadı · Daha aydınlık ve önden çekilmiş bir görüntü deneyin.";
        else
        {
            var first = _lastMatches[0];
            _result.Text = $"{_lastMatches.Count} yüz algılandı · {first.Label}" + (_analyzer.IsTrained ? $" · LBPH uzaklığı {first.Confidence:0.0} (düşük daha yakın)" : "");
        }
    }

    private void AddCurrentSample()
    {
        if (string.IsNullOrWhiteSpace(_label.Text)) { ShowError("Örneği eklemeden önce kişi etiketini yazın."); return; }
        if (_currentFrame is null || _lastMatches.Count == 0) { ShowError("Önce yüz içeren bir görüntü seçin veya kamerayı açın."); return; }
        try
        {
            var face = _lastMatches.OrderByDescending(f => f.Bounds.Width * f.Bounds.Height).First();
            using var gray = new Mat();
            if (_currentFrame.Channels() == 1) _currentFrame.CopyTo(gray); else Cv2.CvtColor(_currentFrame, gray, ColorConversionCodes.BGR2GRAY);
            using var crop = new Mat(gray, face.Bounds);
            using var normalized = FaceAnalyzer.Normalize(crop);
            _samples.Add(_label.Text, normalized);
            RefreshClasses(); _status.Text = $"Örnek yerel cihaza eklendi · {_samples.Root}";
        }
        catch (Exception ex) { ShowError($"Yüz örneği eklenemedi: {ex.Message}"); }
    }

    private void TrainModel()
    {
        var (success, message) = _analyzer.Train(_samples);
        _status.Text = message;
        if (success && _currentFrame is not null) SetCurrentFrame(_currentFrame);
        else if (!success) MessageBox.Show(this, message, "Eğitim için eksik örnek", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void RefreshClasses()
    {
        _classList.Items.Clear();
        foreach (var item in _samples.GetClasses()) _classList.Items.Add($"{item.Name}     {item.Count}/2 örnek");
        if (_classList.Items.Count < 2) _requirements.Text = $"{_classList.Items.Count}/2 etiket hazır · En az 2 gerekir.";
        else
        {
            var low = _samples.GetClasses().Where(c => c.Count < 2).Select(c => c.Name).ToArray();
            _requirements.Text = low.Length == 0 ? "Eğitime hazır · Fotoğraf seçmek yalnızca test eder." : "Eksik örnek: " + string.Join(", ", low);
        }
    }

    private void ToggleCamera()
    {
        if (_camera is not null) { StopCamera(); return; }
        try
        {
            _camera = new VideoCapture(0);
            if (!_camera.IsOpened()) { _camera.Dispose(); _camera = null; ShowError("Kamera açılamadı. Başka bir uygulamanın kamerayı kullanmadığını ve aygıtın bağlı olduğunu kontrol edin."); return; }
            _cameraButton.Text = "KAMERAYI DURDUR"; _cameraTimer.Start(); _status.Text = "Kamera canlı · Görüntü bu cihazda işleniyor.";
        }
        catch (Exception ex) { StopCamera(); ShowError($"Kamera başlatılamadı: {ex.Message}"); }
    }
    private void ReadCameraFrame()
    {
        if (_camera is null) return;
        try
        {
            using var frame = new Mat();
            if (!_camera.Read(frame) || frame.Empty()) { _status.Text = "Kameradan görüntü alınamadı."; return; }
            SetCurrentFrame(frame);
        }
        catch (Exception ex) { StopCamera(); ShowError($"Kamera akışı durdu: {ex.Message}"); }
    }
    private void StopCamera()
    {
        _cameraTimer.Stop(); _camera?.Release(); _camera?.Dispose(); _camera = null;
        if (_cameraButton is not null) _cameraButton.Text = "KAMERAYI BAŞLAT";
    }
    private void ReplacePreview(Image next) { var old = _preview.Image; _preview.Image = next; old?.Dispose(); }
    private void ShowError(string text) => MessageBox.Show(this, text, "Yüz atölyesi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}

using OpenCvSharp;
using OpenCvSharp.Face;

namespace YMH219_FaceRecognition;

public sealed class FaceAnalyzer : IDisposable
{
    public const int FaceWidth = 160;
    public const int FaceHeight = 160;
    private readonly CascadeClassifier _cascade;
    private LBPHFaceRecognizer? _recognizer;
    private Dictionary<int, string> _labels = [];
    public bool IsTrained => _recognizer is not null;

    public FaceAnalyzer(string cascadePath)
    {
        if (!File.Exists(cascadePath)) throw new FileNotFoundException("OpenCV yüz algılama modeli bulunamadı.", cascadePath);
        _cascade = new CascadeClassifier(cascadePath);
        if (_cascade.Empty()) throw new InvalidDataException("Yüz algılama modeli açılamadı.");
    }

    public IReadOnlyList<FaceMatch> Analyze(Mat image, bool annotate = true)
    {
        if (image.Empty()) return [];
        using var gray = new Mat();
        if (image.Channels() == 1) image.CopyTo(gray); else Cv2.CvtColor(image, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);
        var regions = _cascade.DetectMultiScale(gray, 1.12, 8, HaarDetectionTypes.ScaleImage, new OpenCvSharp.Size(64, 64));
        var matches = new List<FaceMatch>(regions.Length);
        foreach (var region in regions.OrderByDescending(r => r.Width * r.Height))
        {
            using var crop = new Mat(gray, region);
            using var normalized = Normalize(crop);
            var label = "EĞİTİM BEKLİYOR";
            var confidence = 0d;
            if (_recognizer is not null)
            {
                _recognizer.Predict(normalized, out var id, out confidence);
                label = confidence <= 82 && _labels.TryGetValue(id, out var known) ? known : "BİLİNMEYEN";
            }
            matches.Add(new(region, label, confidence));
            if (annotate)
            {
                Cv2.Rectangle(image, region, label == "BİLİNMEYEN" ? Scalar.OrangeRed : Scalar.MediumSeaGreen, 2);
                var stamp = label == "EĞİTİM BEKLİYOR" ? "YUZ BULUNDU" : label == "BİLİNMEYEN" ? "BILINMEYEN" : $"{label} · {confidence:0}";
                Cv2.PutText(image, stamp, new OpenCvSharp.Point(region.X, Math.Max(18, region.Y - 8)), HersheyFonts.HersheySimplex, .5, Scalar.DarkGreen, 2);
            }
        }
        return matches;
    }

    public (bool Success, string Message) Train(FaceSampleStore store)
    {
        var classes = store.GetClasses();
        var missing = classes.Where(c => c.Count < 2).Select(c => $"{c.Name}: {c.Count}/2").ToArray();
        if (classes.Count < 2) return (false, "Eğitim için en az iki ayrı etiket ekleyin.");
        if (missing.Length > 0) return (false, "Her etiket için en az 2 örnek gerekir. Eksik: " + string.Join(", ", missing));
        var samples = store.LoadTrainingSamples();
        try
        {
            var names = classes.Select(c => c.Name).ToArray();
            var indices = names.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i);
            var model = LBPHFaceRecognizer.Create(1, 8, 8, 8, 82);
            model.Train(samples.Select(s => s.Image).ToArray(), samples.Select(s => indices[s.Label]).ToArray());
            _recognizer?.Dispose(); _recognizer = model;
            _labels = names.Select((name, i) => (name, i)).ToDictionary(x => x.i, x => x.name);
            return (true, $"Model eğitildi · {classes.Count} etiket, {samples.Count} yerel örnek.");
        }
        catch (Exception ex) { return (false, $"Model eğitilemedi: {ex.Message}"); }
        finally { foreach (var sample in samples) sample.Image.Dispose(); }
    }

    public static Mat Normalize(Mat face)
    {
        var normalized = new Mat();
        Cv2.Resize(face, normalized, new OpenCvSharp.Size(FaceWidth, FaceHeight));
        Cv2.EqualizeHist(normalized, normalized);
        return normalized;
    }

    public void Dispose() { _recognizer?.Dispose(); _cascade.Dispose(); }
}

using OpenCvSharp;

namespace YMH219_FaceRecognition;

public sealed class FaceSampleStore
{
    private readonly string _root;
    public FaceSampleStore(string? root = null) => _root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YMH219", "FaceRecognition", "samples");
    public string Root => _root;

    public void Add(string personName, Mat normalizedFace)
    {
        var label = NormalizeLabel(personName);
        if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException("Örnek için bir kişi etiketi yazın.");
        var folder = Path.Combine(_root, label);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.png");
        if (!Cv2.ImWrite(path, normalizedFace)) throw new IOException("Yüz örneği yerel klasöre kaydedilemedi.");
    }

    public IReadOnlyList<FaceClassSamples> GetClasses()
    {
        if (!Directory.Exists(_root)) return [];
        return Directory.GetDirectories(_root)
            .Select(dir => new FaceClassSamples(Path.GetFileName(dir), Directory.GetFiles(dir, "*.png").Length))
            .Where(c => c.Count > 0).OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public IReadOnlyList<FaceTrainingSample> LoadTrainingSamples()
    {
        var samples = new List<FaceTrainingSample>();
        foreach (var faceClass in GetClasses())
        foreach (var path in Directory.GetFiles(Path.Combine(_root, faceClass.Name), "*.png"))
        {
            var face = Cv2.ImRead(path, ImreadModes.Grayscale);
            if (!face.Empty()) samples.Add(new(faceClass.Name, path, face)); else face.Dispose();
        }
        return samples;
    }

    private static string NormalizeLabel(string input)
    {
        var name = input.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
        return name.Length > 40 ? name[..40] : name;
    }
}

public sealed record FaceClassSamples(string Name, int Count);
public sealed record FaceTrainingSample(string Label, string Path, Mat Image);
public sealed record FaceMatch(Rect Bounds, string Label, double Confidence);

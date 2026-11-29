using OpenCvSharp;

namespace FaceRecognition.Services;

/// <summary>
/// Yerel örnek kümesini yönetir. Klasör yapısı:
///   Dataset/
///     Melih/   001.png, 002.png ...
///     Ahmet/   001.png ...
/// Her alt klasör bir etiket (sınıf), içindeki her dosya 100x100 gri bir yüz örneğidir.
/// </summary>
public class FaceDataset
{
    private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".bmp" };

    public FaceDataset(string rootFolder)
    {
        RootFolder = rootFolder;
        Directory.CreateDirectory(RootFolder);
    }

    public string RootFolder { get; }

    public List<string> GetLabels()
    {
        return Directory.GetDirectories(RootFolder)
            .Select(Path.GetFileName)
            .Where(name => GetSampleCount(name) > 0)
            .OrderBy(name => name)
            .ToList();
    }

    public int GetSampleCount(string label)
    {
        string folder = Path.Combine(RootFolder, label);
        if (!Directory.Exists(folder))
            return 0;

        return Directory.EnumerateFiles(folder).Count(IsImageFile);
    }

    /// <summary>Hazırlanmış (100x100 gri) yüz görüntüsünü ilgili etiketin klasörüne kaydeder.</summary>
    public string AddSample(string label, Mat face)
    {
        label = ValidateLabel(label);
        string folder = Path.Combine(RootFolder, label);
        Directory.CreateDirectory(folder);

        string path = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        ImageFileHelper.Write(path, face);
        return path;
    }

    /// <summary>
    /// Eğitim verisini yükler. Etiket adları sayısal kimliklere (0, 1, 2...) çevrilir,
    /// çünkü OpenCV yüz tanıyıcıları sayısal etiketle çalışır.
    /// </summary>
    public TrainingData LoadTrainingData()
    {
        var data = new TrainingData();
        List<string> labels = GetLabels();

        for (int id = 0; id < labels.Count; id++)
        {
            data.LabelNames[id] = labels[id];
            string folder = Path.Combine(RootFolder, labels[id]);

            foreach (string file in Directory.EnumerateFiles(folder).Where(IsImageFile))
            {
                Mat image;
                try
                {
                    image = ImageFileHelper.Read(file, ImreadModes.Grayscale);
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException)
                {
                    continue; // Bozuk dosyayı atla
                }

                if (image.Size() != FaceDetector.FaceSize)
                {
                    var resized = new Mat();
                    Cv2.Resize(image, resized, FaceDetector.FaceSize);
                    image.Dispose();
                    image = resized;
                }

                data.Images.Add(image);
                data.Labels.Add(id);
            }
        }

        return data;
    }

    public static string ValidateLabel(string label)
    {
        label = (label ?? string.Empty).Trim();
        if (label.Length == 0)
            throw new ArgumentException("Etiket (kişi adı) boş olamaz.");
        if (label.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Etiket dosya adında kullanılamayan karakterler içeriyor.");
        if (label.Length > 40)
            throw new ArgumentException("Etiket en fazla 40 karakter olabilir.");
        return label;
    }

    private static bool IsImageFile(string path) =>
        ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());
}

/// <summary>Eğitim için yüklenen görüntüler ve etiketler. Kullanım sonrası Dispose edilmelidir.</summary>
public sealed class TrainingData : IDisposable
{
    public List<Mat> Images { get; } = new List<Mat>();
    public List<int> Labels { get; } = new List<int>();
    public Dictionary<int, string> LabelNames { get; } = new Dictionary<int, string>();

    public void Dispose()
    {
        foreach (Mat image in Images)
            image.Dispose();
        Images.Clear();
    }
}

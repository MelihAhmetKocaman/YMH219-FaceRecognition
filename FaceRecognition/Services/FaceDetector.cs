using OpenCvSharp;

namespace FaceRecognition.Services;

/// <summary>
/// Haar Cascade sınıflandırıcısı ile görüntüdeki yüzleri bulur ve
/// tanıma için standart boyutta (100x100, gri) yüz görüntüsü hazırlar.
/// </summary>
public sealed class FaceDetector : IDisposable
{
    public static readonly OpenCvSharp.Size FaceSize = new OpenCvSharp.Size(100, 100);

    private readonly CascadeClassifier _cascade;

    public FaceDetector(string cascadePath)
    {
        if (!File.Exists(cascadePath))
            throw new FileNotFoundException("Yüz algılama model dosyası bulunamadı.", cascadePath);

        _cascade = LoadCascade(cascadePath);
    }

    /// <summary>En küçük yüz boyutu (piksel). Küçük değer uzak yüzleri de bulur ama yavaşlar.</summary>
    public int MinFaceSize { get; set; } = 60;

    /// <summary>BGR renkli görüntüdeki tüm yüzlerin dikdörtgenlerini döndürür.</summary>
    public Rect[] DetectFaces(Mat bgrImage)
    {
        if (bgrImage == null || bgrImage.Empty())
            return Array.Empty<Rect>();

        using var gray = new Mat();
        Cv2.CvtColor(bgrImage, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);

        return _cascade.DetectMultiScale(
            gray,
            scaleFactor: 1.1,
            minNeighbors: 5,
            flags: HaarDetectionTypes.ScaleImage,
            minSize: new OpenCvSharp.Size(MinFaceSize, MinFaceSize));
    }

    /// <summary>
    /// Yüz bölgesini keser, griye çevirir, 100x100 boyutuna getirir ve histogram eşitler.
    /// Eğitimde ve tahminde aynı ön işlemenin yapılması doğruluk için önemlidir.
    /// </summary>
    public static Mat ExtractFace(Mat bgrImage, Rect faceRect)
    {
        Rect safeRect = faceRect.Intersect(new Rect(0, 0, bgrImage.Width, bgrImage.Height));
        if (safeRect.Width <= 0 || safeRect.Height <= 0)
            throw new ArgumentException("Yüz bölgesi görüntünün dışında.");

        using var roi = new Mat(bgrImage, safeRect);
        using var gray = new Mat();
        Cv2.CvtColor(roi, gray, ColorConversionCodes.BGR2GRAY);

        var face = new Mat();
        Cv2.Resize(gray, face, FaceSize);
        Cv2.EqualizeHist(face, face);
        return face;
    }

    private static CascadeClassifier LoadCascade(string path)
    {
        var cascade = new CascadeClassifier(path);
        if (!cascade.Empty())
            return cascade;

        // Yol Türkçe karakter içeriyorsa OpenCV dosyayı açamayabilir: geçici klasöre kopyalayıp tekrar dene
        cascade.Dispose();
        string tempPath = Path.Combine(Path.GetTempPath(), "ymh219_haarcascade_frontalface.xml");
        File.Copy(path, tempPath, overwrite: true);

        cascade = new CascadeClassifier(tempPath);
        if (cascade.Empty())
        {
            cascade.Dispose();
            throw new InvalidOperationException("Yüz algılama modeli yüklenemedi: " + path);
        }
        return cascade;
    }

    public void Dispose()
    {
        _cascade.Dispose();
    }
}

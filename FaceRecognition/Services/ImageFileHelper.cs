using OpenCvSharp;

namespace FaceRecognition.Services;

/// <summary>
/// Görüntü dosyası okuma/yazma yardımcıları.
/// Cv2.ImRead / Cv2.ImWrite, Windows'ta Türkçe karakter içeren yollarda (ör. "Masaüstü") çalışmayabilir.
/// Bu yüzden dosya .NET ile byte[] olarak okunur/yazılır, OpenCV yalnızca kodlama/çözme yapar.
/// </summary>
public static class ImageFileHelper
{
    public static Mat Read(string path, ImreadModes mode = ImreadModes.Color)
    {
        byte[] bytes = File.ReadAllBytes(path);
        Mat image = Cv2.ImDecode(bytes, mode);
        if (image.Empty())
        {
            image.Dispose();
            throw new InvalidDataException("Dosya bir görüntü olarak okunamadı: " + Path.GetFileName(path));
        }
        return image;
    }

    public static void Write(string path, Mat image)
    {
        string extension = Path.GetExtension(path);
        if (string.IsNullOrEmpty(extension))
            extension = ".png";

        if (!Cv2.ImEncode(extension, image, out byte[] bytes))
            throw new InvalidOperationException("Görüntü kodlanamadı.");

        File.WriteAllBytes(path, bytes);
    }

    /// <summary>
    /// cv::putText yalnızca ASCII karakterleri çizebildiği için Türkçe harfleri sadeleştirir.
    /// (Tam ad arayüzdeki etiketlerde Türkçe karakterlerle gösterilir.)
    /// </summary>
    public static string ToAscii(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        return text
            .Replace('ç', 'c').Replace('Ç', 'C')
            .Replace('ğ', 'g').Replace('Ğ', 'G')
            .Replace('ı', 'i').Replace('İ', 'I')
            .Replace('ö', 'o').Replace('Ö', 'O')
            .Replace('ş', 's').Replace('Ş', 'S')
            .Replace('ü', 'u').Replace('Ü', 'U');
    }
}

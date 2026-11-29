using OpenCvSharp;

namespace FaceRecognition.Models;

/// <summary>Bir yüz için algılama + tanıma sonucu.</summary>
public class RecognitionResult
{
    public const string UnknownLabel = "Bilinmiyor";

    public RecognitionResult(Rect faceRect, string label, double distance, bool isKnown)
    {
        FaceRect = faceRect;
        Label = label;
        Distance = distance;
        IsKnown = isKnown;
    }

    /// <summary>Yüzün görüntüdeki konumu.</summary>
    public Rect FaceRect { get; }

    /// <summary>Tahmin edilen etiket (kişi adı) veya "Bilinmiyor".</summary>
    public string Label { get; }

    /// <summary>
    /// LBPH mesafesi: ne kadar KÜÇÜKSE eğitim örneklerine o kadar benzer.
    /// Model eğitilmemişse -1'dir.
    /// </summary>
    public double Distance { get; }

    public bool IsKnown { get; }

    /// <summary>
    /// Mesafeyi kullanıcıya daha anlaşılır bir 0-100 "benzerlik skoru"na çevirir.
    /// (Bilimsel bir olasılık değildir, yalnızca gösterim amaçlıdır.)
    /// </summary>
    public double SimilarityScore => Distance < 0 ? 0 : Math.Max(0, 100 - Distance);

    public override string ToString()
    {
        if (Distance < 0)
            return "Yüz algılandı (model eğitilmedi)";
        return $"{Label}  |  benzerlik: {SimilarityScore:0}  |  mesafe: {Distance:0.0}";
    }
}

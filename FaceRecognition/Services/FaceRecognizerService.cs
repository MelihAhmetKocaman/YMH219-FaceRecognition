using FaceRecognition.Models;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition.Services;

/// <summary>
/// LBPH (Local Binary Patterns Histograms) yüz tanıyıcısını saran servis.
/// LBPH, az sayıda örnekle ve farklı ışık koşullarında makul çalıştığı için küçük yerel kümeler için uygundur.
/// </summary>
public sealed class FaceRecognizerService : IDisposable
{
    public const int MinimumLabelCount = 2;

    private LBPHFaceRecognizer _model;
    private Dictionary<int, string> _labelNames = new Dictionary<int, string>();

    public bool IsTrained => _model != null;
    public int TrainedLabelCount => _labelNames.Count;
    public int TrainedSampleCount { get; private set; }

    /// <summary>
    /// Bu mesafenin üzerindeki tahminler "Bilinmiyor" kabul edilir.
    /// Ortama göre 60-100 arası denenebilir (küçük değer = daha katı).
    /// </summary>
    public double UnknownThreshold { get; set; } = 80;

    public void Train(FaceDataset dataset)
    {
        using TrainingData data = dataset.LoadTrainingData();

        if (data.LabelNames.Count < MinimumLabelCount)
            throw new InvalidOperationException(
                $"Eğitim için en az {MinimumLabelCount} farklı etiket (kişi) gerekir. Şu an: {data.LabelNames.Count}.");

        LBPHFaceRecognizer model = LBPHFaceRecognizer.Create();
        model.Train(data.Images, data.Labels);

        _model?.Dispose();
        _model = model;
        _labelNames = new Dictionary<int, string>(data.LabelNames);
        TrainedSampleCount = data.Images.Count;
    }

    /// <summary>Hazırlanmış (100x100 gri) yüz görüntüsü için tahmin yapar.</summary>
    public RecognitionResult Predict(Mat preparedFace, Rect faceRect)
    {
        if (!IsTrained)
            return new RecognitionResult(faceRect, RecognitionResult.UnknownLabel, -1, false);

        _model.Predict(preparedFace, out int labelId, out double distance);

        bool known = labelId >= 0 &&
                     distance <= UnknownThreshold &&
                     _labelNames.ContainsKey(labelId);

        string label = known ? _labelNames[labelId] : RecognitionResult.UnknownLabel;
        return new RecognitionResult(faceRect, label, distance, known);
    }

    public void Dispose()
    {
        _model?.Dispose();
        _model = null;
    }
}

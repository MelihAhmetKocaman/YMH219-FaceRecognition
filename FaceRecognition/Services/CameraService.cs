using OpenCvSharp;

namespace FaceRecognition.Services;

/// <summary>Web kamerasını açar, kare okur ve kapatır.</summary>
public sealed class CameraService : IDisposable
{
    private VideoCapture _capture;

    public bool IsRunning => _capture != null && _capture.IsOpened();

    public void Start(int cameraIndex = 0)
    {
        if (IsRunning) return;

        // Windows'ta DirectShow genellikle daha hızlı açılır
        var capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.DSHOW);
        if (!capture.IsOpened())
        {
            capture.Dispose();
            throw new InvalidOperationException(
                "Kamera açılamadı. Kameranın bağlı olduğundan, başka bir uygulama tarafından kullanılmadığından " +
                "ve Windows gizlilik ayarlarında kamera erişimine izin verildiğinden emin olun.");
        }

        capture.Set(VideoCaptureProperties.FrameWidth, 640);
        capture.Set(VideoCaptureProperties.FrameHeight, 480);
        _capture = capture;
    }

    /// <summary>Bir kare okur. Okunamazsa null döner. Dönen Mat çağıran tarafından Dispose edilmelidir.</summary>
    public Mat ReadFrame()
    {
        if (!IsRunning) return null;

        var frame = new Mat();
        if (!_capture.Read(frame) || frame.Empty())
        {
            frame.Dispose();
            return null;
        }
        return frame;
    }

    public void Stop()
    {
        if (_capture == null) return;
        _capture.Release();
        _capture.Dispose();
        _capture = null;
    }

    public void Dispose() => Stop();
}

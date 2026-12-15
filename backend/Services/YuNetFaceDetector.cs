using System.Buffers.Binary;
using OpenCvSharp;

namespace ExamSphere.Api.Services;

public sealed class YuNetFaceDetector(ILogger<YuNetFaceDetector> logger) : IDisposable
{
    public const int Width = 320;
    public const int Height = 240;
    public const int MaxFrameBytes = 96 * 1024;

    private readonly object detectorLock = new();
    private FaceDetectorYN? detector;

    public int CountFaces(byte[] jpeg, int length)
    {
        if (!IsSizedJpeg(jpeg.AsSpan(0, length)))
            throw DomainException.BadRequest("Send a 320 × 240 JPEG webcam frame.");

        // The native detector is mutable. Keep one CPU worker and decline excess requests.
        if (!Monitor.TryEnter(detectorLock))
            throw Unavailable("Webcam detection is busy. Try again in a moment.");

        try
        {
            using var frame = Cv2.ImDecode(jpeg.AsSpan(0, length), ImreadModes.Color | ImreadModes.IgnoreOrientation);
            if (frame.Empty() || frame.Width != Width || frame.Height != Height)
                throw DomainException.BadRequest("The webcam frame could not be decoded.");

            var modelPath = Path.Combine(AppContext.BaseDirectory, "Models", "YuNet", "face_detection_yunet_2023mar.onnx");
            detector ??= FaceDetectorYN.Create(modelPath, string.Empty, new Size(Width, Height),
                scoreThreshold: 0.8f, topK: 100);
            using var faces = new Mat();
            detector.Detect(frame, faces);
            return faces.Rows;
        }
        catch (Exception error) when (error is OpenCVException or TypeInitializationException or DllNotFoundException
            or EntryPointNotFoundException or BadImageFormatException)
        {
            logger.LogWarning("YuNet webcam inference failed ({ErrorType}).", error.GetType().Name);
            throw Unavailable("Webcam detection is temporarily unavailable.");
        }
        finally
        {
            Monitor.Exit(detectorLock);
        }
    }

    // Validate dimensions before passing untrusted image bytes to the native decoder.
    private static bool IsSizedJpeg(ReadOnlySpan<byte> jpeg)
    {
        if (jpeg.Length < 4 || jpeg[0] != 0xff || jpeg[1] != 0xd8) return false;

        var offset = 2;
        while (offset + 3 < jpeg.Length && jpeg[offset++] == 0xff)
        {
            while (offset < jpeg.Length && jpeg[offset] == 0xff) offset++;
            if (offset + 2 >= jpeg.Length) return false;
            var marker = jpeg[offset++];
            var length = BinaryPrimitives.ReadUInt16BigEndian(jpeg[offset..]);
            if (length < 2 || length > jpeg.Length - offset) return false;
            var segment = jpeg.Slice(offset, length);

            if (marker is 0xc0 or 0xc1 or 0xc2)
            {
                return segment.Length >= 8 && segment[2] == 8
                    && BinaryPrimitives.ReadUInt16BigEndian(segment[3..]) == Height
                    && BinaryPrimitives.ReadUInt16BigEndian(segment[5..]) == Width;
            }

            // Canvas JPEGs only need tables, application metadata, and optional comments
            // before their start-of-frame marker.
            if (marker is not (0xc4 or 0xdb or 0xdd or 0xfe or >= 0xe0 and <= 0xef)) return false;
            offset += length;
        }

        return false;
    }

    private static DomainException Unavailable(string message) =>
        new(StatusCodes.Status503ServiceUnavailable, message);

    public void Dispose()
    {
        lock (detectorLock) detector?.Dispose();
    }
}

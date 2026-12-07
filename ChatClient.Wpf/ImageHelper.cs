using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChatShared;

namespace ChatClientWpf;

/// <summary>Chuẩn bị ảnh để gửi (thu nhỏ nếu lớn) và giải mã ảnh nhận được để hiển thị.</summary>
public static class ImageHelper
{
    /// <summary>Ảnh nhỏ hơn mức này (byte) thì gửi nguyên file, giữ nguyên chất lượng và GIF động.</summary>
    private const int SendDirectlyBytes = 700_000;

    /// <summary>Ảnh lớn được thu nhỏ để cạnh dài nhất không vượt quá giá trị này (pixel).</summary>
    private const double MaxSide = 1280.0;

    /// <summary>
    /// Đọc file ảnh và trả về dữ liệu sẵn sàng gửi (tối đa Protocol.MaxImageBytes).
    /// Ném InvalidOperationException với thông báo tiếng Việt nếu không gửi được.
    /// Hàm này an toàn khi gọi từ luồng nền (Task.Run).
    /// </summary>
    public static byte[] PrepareForSend(string path)
    {
        var original = File.ReadAllBytes(path);
        if (original.Length <= SendDirectlyBytes) return original;

        if (Path.GetExtension(path).Equals(".gif", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Ảnh GIF tối đa khoảng 700 KB");

        var bitmap = new BitmapImage();
        using (var ms = new MemoryStream(original))
        {
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad; // đọc hết vào bộ nhớ để đóng được stream
            bitmap.StreamSource = ms;
            bitmap.EndInit();
        }
        bitmap.Freeze(); // đóng băng để dùng được trên mọi luồng

        BitmapSource source = bitmap;
        var scale = Math.Min(1.0, MaxSide / Math.Max(bitmap.PixelWidth, bitmap.PixelHeight));
        if (scale < 1.0)
        {
            var scaled = new TransformedBitmap(bitmap, new ScaleTransform(scale, scale));
            scaled.Freeze();
            source = scaled;
        }

        // Thử nén JPEG với chất lượng giảm dần cho tới khi đủ nhỏ.
        foreach (var quality in new[] { 85, 70, 55 })
        {
            var encoder = new JpegBitmapEncoder { QualityLevel = quality };
            encoder.Frames.Add(BitmapFrame.Create(source));
            using var output = new MemoryStream();
            encoder.Save(output);
            if (output.Length <= Protocol.MaxImageBytes) return output.ToArray();
        }

        throw new InvalidOperationException("Ảnh quá lớn, hãy chọn ảnh nhỏ hơn");
    }

    /// <summary>Giải mã chuỗi base64 thành ảnh để hiển thị trong khung chat.</summary>
    public static BitmapImage Decode(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        var image = new BitmapImage();
        using var ms = new MemoryStream(bytes);
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = ms;
        image.EndInit();
        image.Freeze();
        return image;
    }
}

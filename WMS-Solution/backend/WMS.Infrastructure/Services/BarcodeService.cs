using QRCoder;
using WMS.Application.Interfaces;

namespace WMS.Infrastructure.Services;

public class BarcodeService : IBarcodeService
{
    public string GenerateQrPngBase64(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        var bytes = png.GetGraphic(20);
        return "data:image/png;base64," + Convert.ToBase64String(bytes);
    }

    public string GenerateBarcodeValue(string prefix)
    {
        // Human-scannable, collision-resistant value: PREFIX + time + random.
        var ticks = DateTime.UtcNow.Ticks.ToString().PadLeft(18, '0')[^10..];
        var rnd = Random.Shared.Next(1000, 9999);
        return $"{prefix}{ticks}{rnd}";
    }
}

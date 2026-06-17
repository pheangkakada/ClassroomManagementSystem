using System.Drawing;
using QRCoder;

namespace ClassroomManagementSystem.Helpers
{
    public static class QRCodeHelper
    {
        public static Bitmap GenerateQRCode(string text)
        {
            // Generates a high-quality QR code from the provided text
            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q))
            using (QRCode qrCode = new QRCode(qrCodeData))
            {
                // The number 10 determines the size/resolution of the QR code
                return qrCode.GetGraphic(10);
            }
        }
    }
}
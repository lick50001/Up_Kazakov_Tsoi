using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using QRCoder;

namespace AttendanceDesktop.Pages
{
    public partial class QrWindow : Window
    {
        public QrWindow()
        {
            InitializeComponent();
            Loaded += QrWindow_Loaded;
            LocationChanged += QrWindow_LocationChanged;
        }

        private void QrWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Rect area = SystemParameters.WorkArea;
            Left = area.Right - Width - 20;
            Top = area.Bottom - Height - 20;
        }

        private void QrWindow_LocationChanged(object sender, EventArgs e)
        {
            double minLeft = SystemParameters.VirtualScreenLeft;
            double minTop = SystemParameters.VirtualScreenTop;
            double maxRight = minLeft + SystemParameters.VirtualScreenWidth;
            double maxBottom = minTop + SystemParameters.VirtualScreenHeight;

            if (Left < minLeft)
                Left = minLeft;
            if (Top < minTop)
                Top = minTop;
            if (Left + Width > maxRight)
                Left = maxRight - Width;
            if (Top + Height > maxBottom)
                Top = maxBottom - Height;
        }

        public void UpdateQr(string qrPayload)
        {
            using (QRCodeGenerator generator = new QRCodeGenerator())
            using (QRCodeData data = generator.CreateQrCode(qrPayload, QRCodeGenerator.ECCLevel.Q))
            {
                PngByteQRCode qrCode = new PngByteQRCode(data);
                byte[] bytes = qrCode.GetGraphic(10);

                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = ms;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    QrImage.Source = bitmap;
                }
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }
    }
}
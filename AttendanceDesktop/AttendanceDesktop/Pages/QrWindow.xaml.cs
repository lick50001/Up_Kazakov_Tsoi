using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QRCoder;

namespace AttendanceDesktop.Pages
{
    public partial class QrWindow : Window
    {
        private const int RefreshIntervalSeconds = 30;
        private readonly DispatcherTimer _timer;
        private int _secondsLeft = RefreshIntervalSeconds;
        private Func<Task<string>> _tokenProvider;

        public QrWindow(Func<Task<string>> tokenProvider = null)
        {
            InitializeComponent();

            _tokenProvider = tokenProvider;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += Timer_Tick;

            Loaded += QrWindow_Loaded;
            Closed += QrWindow_Closed;
            LocationChanged += QrWindow_LocationChanged;
        }

        private void QrWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Rect area = SystemParameters.WorkArea;
            Left = area.Right - Width - 20;
            Top = area.Bottom - Height - 20;

            if (_tokenProvider != null)
            {
                _secondsLeft = RefreshIntervalSeconds;
                UpdateTimerUi();
                _timer.Start();
            }
            else
            {
                TimerTextBlock.Text = "Действует 10 мин";
                TimerProgressBar.Value = RefreshIntervalSeconds;
            }
        }

        private void QrWindow_Closed(object sender, EventArgs e)
        {
            _timer.Stop();
        }

        private async void Timer_Tick(object sender, EventArgs e)
        {
            _secondsLeft--;

            if (_secondsLeft <= 0)
            {
                try
                {
                    string newToken = await _tokenProvider();
                    UpdateQr(newToken);
                }
                catch
                {
                    TimerTextBlock.Text = "Ошибка сети";
                }

                _secondsLeft = RefreshIntervalSeconds;
            }

            UpdateTimerUi();
        }

        private void UpdateTimerUi()
        {
            TimerTextBlock.Text = "Обновление: " + _secondsLeft + " сек";
            TimerProgressBar.Value = _secondsLeft;
        }

        private void QrWindow_LocationChanged(object sender, EventArgs e)
        {
            double minLeft = SystemParameters.VirtualScreenLeft;
            double minTop = SystemParameters.VirtualScreenTop;
            double maxRight = minLeft + SystemParameters.VirtualScreenWidth;
            double maxBottom = minTop + SystemParameters.VirtualScreenHeight;

            if (Left < minLeft) Left = minLeft;
            if (Top < minTop) Top = minTop;
            if (Left + Width > maxRight) Left = maxRight - Width;
            if (Top + Height > maxBottom) Top = maxBottom - Height;
        }

        public void UpdateQr(string qrPayload)
        {
            using (QRCodeGenerator generator = new QRCodeGenerator())
            using (QRCodeData data = generator.CreateQrCode(qrPayload, QRCodeGenerator.ECCLevel.Q))
            using (PngByteQRCode qrCode = new PngByteQRCode(data))
            {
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

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }
    }
}
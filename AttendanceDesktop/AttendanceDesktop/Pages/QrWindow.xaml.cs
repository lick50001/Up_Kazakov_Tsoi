using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QRCoder;

namespace AttendanceDesktop.Pages
{
    public class CheckQrInfo
    {
        public string Token { get; set; }
        public string StudentName { get; set; }
    }

    public partial class QrWindow : Window
    {
        private const int GeneralQrSeconds = 60;
        private const int CheckQrSeconds = 30;

        private readonly DispatcherTimer _timer;
        private int _secondsLeft;
        private bool _isCheckPhase;
        private bool _isLoopingChecks;
        private string _currentToken;
        private string _targetStudentName;
        private Func<Task<CheckQrInfo>>_nextCheckProvider;
        private Func<string, Task> _onCheckExpired;

        public QrWindow()
        {
            InitializeComponent();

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
        }

        private void QrWindow_Closed(object sender, EventArgs e)
        {
            _timer.Stop();
        }

        public void StartLessonFlow(
            string generalToken,
            Func<Task<CheckQrInfo>>nextCheckProvider,
            Func<string, Task> onCheckExpired)
        {
            _timer.Stop();
            _nextCheckProvider = nextCheckProvider;
            _onCheckExpired = onCheckExpired;
            _isCheckPhase = false;
            _isLoopingChecks = true;
            _currentToken = generalToken;
            _targetStudentName = null;
            _secondsLeft = GeneralQrSeconds;

            TimerProgressBar.Maximum = GeneralQrSeconds;
            TimerProgressBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB"));

            UpdateQr(generalToken);
            UpdateTimerUi();
            _timer.Start();
        }

        public void StartSingleStudentCheck(string token, string studentName)
        {
            _timer.Stop();
            _nextCheckProvider = null;
            _onCheckExpired = null;
            _isCheckPhase = true;
            _isLoopingChecks = false;
            _currentToken = token;
            _targetStudentName = studentName;
            _secondsLeft = CheckQrSeconds;

            TimerProgressBar.Maximum = CheckQrSeconds;
            TimerProgressBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EA580C"));

            UpdateQr(token);
            UpdateTimerUi();
            _timer.Start();
        }

        private void BeginCheckCountdown(CheckQrInfo checkInfo)
        {
            _isCheckPhase = true;
            _currentToken = checkInfo.Token;
            _targetStudentName = checkInfo.StudentName;
            _secondsLeft = CheckQrSeconds;

            TimerProgressBar.Maximum = CheckQrSeconds;
            TimerProgressBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EA580C"));

            UpdateQr(checkInfo.Token);
            UpdateTimerUi();
            _timer.Start();
        }

        private async void Timer_Tick(object sender, EventArgs e)
        {
            _secondsLeft--;

            if (_secondsLeft > 0)
            {
                UpdateTimerUi();
                return;
            }

            _timer.Stop();

            if (_isCheckPhase && _isLoopingChecks && _onCheckExpired != null && !string.IsNullOrEmpty(_currentToken))
            {
                try
                {
                    await _onCheckExpired(_currentToken);
                }
                catch
                {
                }
            }

            if (!_isLoopingChecks || _nextCheckProvider == null)
            {
                TimerProgressBar.Value = 0;
                TimerTextBlock.Text = "Время кода истекло";
                return;
            }

            TimerTextBlock.Text = "Выбор студента...";
            try
            {
                CheckQrInfo nextCheck = await _nextCheckProvider();
                if (nextCheck == null)
                {
                    TimerProgressBar.Value = 0;
                    TimerTextBlock.Text = "Проверка завершена";
                    return;
                }

                BeginCheckCountdown(nextCheck);
            }
            catch (Exception ex)
            {
                TimerProgressBar.Value = 0;
                TimerTextBlock.Text = "Ошибка проверки";
                MessageBox.Show("Ошибка при выборе студента: " + ex.Message, "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void UpdateTimerUi()
        {
            TimerProgressBar.Value = _secondsLeft;

            if (!_isCheckPhase)
            {
                TimerTextBlock.Text = "Общий QR: " + _secondsLeft + " сек";
            }
            else
            {
                string label = string.IsNullOrWhiteSpace(_targetStudentName) ? "Проверка" : _targetStudentName;
                TimerTextBlock.Text = label + ": " + _secondsLeft + " сек";
            }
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

        private void CloseButton_Click(object sender, EventArgs e)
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
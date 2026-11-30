using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Media;

namespace GaokaoCountdown
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DispatcherTimer _timer;
        private DateTime _endTime = new DateTime(DateTime.Now.Year, 6, 7); // 高考
        public MainWindow()
        {
            InitializeComponent();
            UpdateCountDownText();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(0.5);
            _timer.Tick += GobalTickHandler;
            _timer.Start();
            Debug.WriteLine("timer started successfully");

            double Left = -1;
            double Top = -1;
            var AppConf = ConfigManager.GetConfig();
            Left = AppConf?.Left ?? -1;
            Top = AppConf?.Top ?? -1;
            if (Left == -1 || Top == -1)
            {
                var ScreenWidth = SystemParameters.FullPrimaryScreenWidth;
                var ScreenHeight = SystemParameters.FullPrimaryScreenHeight;
                Left = ScreenWidth - 410;
                Top = 0;
                ConfigManager.SetConfig(Left:Left,Top: Top);
            }
            this.Left = Left;
            this.Top = Top;

            UpdateZWSC();
        }
        private async void UpdateZWSC()
        {
            var zwsc = await Cloud.GetZWSCFromCloud();
            if(zwsc == null)
            {
                ZWSCBorder.Visibility = Visibility.Collapsed;
                return;
            }
            ZWSCTextBlock.Text = zwsc.su_cai;
            ZWSCMateTextBlock.Text = $"——{zwsc.author}，{zwsc.update}";
        }
        private DateTime _LastFullScreenDetectedTime;
        private void ScreenDetect()
        {
            if (ScreenDetector.IsFullscreen())
            {
                this.Topmost = false;
                this.Visibility = Visibility.Hidden;
                _LastFullScreenDetectedTime = DateTime.Now;
                Debug.WriteLine($"FullScreen Detected;Hidden window");
            }
            else
            {
                if (DateTime.Now - _LastFullScreenDetectedTime > TimeSpan.FromSeconds(3) && this.Visibility == Visibility.Hidden)
                {
                    this.Topmost = true;
                    this.Visibility = Visibility.Visible;
                    Debug.WriteLine($"FullScreen mode closed and for 3 seconds;Show window");
                }
            }
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (ScreenDetector.HasWindowBehind(hwnd) && this.Opacity == 1)
            {
                this.Opacity = 0.6;
                Debug.WriteLine($"Window behind detected.Adjust Opacity -> {this.Opacity}");
            }
            if (!ScreenDetector.HasWindowBehind(hwnd) && this.Opacity != 1)
            {
                this.Opacity = 1;
                Debug.WriteLine("Window behind not detected.Normolize Opacity.");
            }
        }
        private void GobalTickHandler(object? sender, EventArgs e)
        {
            UpdateCountDownText();
            ScreenDetect();

            if (ZWSCTextBlock.Text == "【看到这个文字说明软件出Bug了】" || ZWSCMateTextBlock.Text == "【Mate】")
            {
                UpdateZWSC();
            }
        }
        private void UpdateCountDownText()
        {
            var remaing = DateTime.Now - _endTime;
            GaokaoCountdownTextBlock.Text = $"距离高考还有{remaing.Days}天";
            DateTextBlock.Text = DateTime.Now.ToString("yyyy年MM月dd日 dddd HH:mm:ss");
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
            ConfigManager.SetConfig(Left:this.Left, Top:this.Top);
        }
        private void CloseApplication(object sender, RoutedEventArgs e)
        {
            _timer?.Stop();
            this.Close();
        }
    }
}
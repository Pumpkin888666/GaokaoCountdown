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
        private DateTime _endTime = new DateTime(DateTime.Now.Year + 1, 6, 7); // 高考
        public MainWindow()
        {
            InitializeComponent();
            // 立刻更新文字
            UpdateCountDownText();
            // 启动全局Tick
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(0.5);
            _timer.Tick += GobalTickHandler;
            _timer.Start();
            Debug.WriteLine("timer started successfully");
            // 位置初始化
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
            // 获取作文素材
            UpdateZWSC();
        }
        private async void UpdateZWSC()
        {
            var AppConf = ConfigManager.GetConfig();
            if (AppConf != null && !AppConf.ZWSCSwtich && this.ZWSCBorder.Visibility != Visibility.Collapsed)
            {
                ZWSCBorder.Visibility = Visibility.Collapsed;
                ZWSCTextBlock.Text = "【看到这个文字说明软件出Bug了】";
                ZWSCMateTextBlock.Text = "【Mate】";
                Debug.WriteLine("Collapsed ZWSC border");
                return;
            }
            if (AppConf != null && AppConf.ZWSCSwtich && this.ZWSCBorder.Visibility != Visibility.Visible) this.ZWSCBorder.Visibility = Visibility.Visible;
            if (ZWSCTextBlock.Text != "【看到这个文字说明软件出Bug了】") return;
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
        /// <summary>
        /// 屏幕检测的函数，检测到全屏就隐藏，检测到遮挡就降低透明度。
        /// </summary>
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
        /// <summary>
        /// 课表功能函数
        /// </summary>
        private void UpdateTable()
        {

        }
        // 全局tick处理
        private void GobalTickHandler(object? sender, EventArgs e)
        {
            UpdateCountDownText();
            ScreenDetect();
            UpdateZWSC();
        }
        /// <summary>
        /// 更新倒数日和时间
        /// </summary>
        private void UpdateCountDownText()
        {
            var remaing = _endTime - DateTime.Now;
            GaokaoCountdownTextBlock.Text = $"距离高考还有{remaing.Days}天";
            DateTextBlock.Text = DateTime.Now.ToString("yyyy年MM月dd日 dddd HH:mm:ss");
        }
        /// <summary>
        /// 移动窗口处理函数，并自动记录当前位置。
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
            ConfigManager.SetConfig(Left:this.Left, Top:this.Top);
        }
        private void CloseApplication(object sender, RoutedEventArgs e)
        {
            _timer?.Stop();
            this.Close();
            SettingsWindow.Close();
        }
        private Window SettingsWindow = new Settings();
        private void OpenSettingsWindow(object sender,RoutedEventArgs e)
        {
            SettingsWindow.Show();
            SettingsWindow.Left = this.Left - this.Width - 10;
            SettingsWindow.Top = this.Top;
        }
    }
}
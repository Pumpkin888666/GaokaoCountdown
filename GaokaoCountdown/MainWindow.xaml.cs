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
    public class SavedWindowPosition
    {
        public double Left { get; set; }
        public double Top { get; set; }
    }
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DispatcherTimer _timer;
        private DateTime _endTime = new DateTime(DateTime.Now.Year, 6, 7); // 高考
        public string GetAppFolder()
        {
            string BasePath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string AppFolder = System.IO.Path.Combine(BasePath, "GaokaoCountdown");
            if (!Directory.Exists(AppFolder))
            {
                Directory.CreateDirectory(AppFolder);
            }
            return AppFolder;
        }
        public MainWindow()
        {
            InitializeComponent();
            UpdateCountDownText();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += GobalTickHandler;
            _timer.Start();
            Debug.WriteLine("timer started successfully");

            var AppFolder = GetAppFolder();
            string ConfigFilePath = System.IO.Path.Combine(AppFolder, "config.json");
            double Left = -1;
            double Top = -1;
            if (File.Exists(ConfigFilePath))
            {
                string FileContent = File.ReadAllText(ConfigFilePath);
                SavedWindowPosition? saved = JsonSerializer.Deserialize<SavedWindowPosition>(FileContent);
                if (saved != null)
                {
                    Left = saved.Left;
                    Top = saved.Top;
                    Debug.WriteLine($"Read config from file:{ConfigFilePath}");
                    Debug.WriteLine($"- Left: {Left}");
                    Debug.WriteLine($"- Top: {Top}");
                }
            }
            if (Left == -1 || Top == -1)
            {
                var ScreenWidth = SystemParameters.FullPrimaryScreenWidth;
                var ScreenHeight = SystemParameters.FullPrimaryScreenHeight;
                var padding = 40;
                Left = ScreenWidth - 400 - padding;
                Top = padding;
                using (var writer = System.IO.File.CreateText(ConfigFilePath))
                {
                    SavedWindowPosition saved = new SavedWindowPosition() { Left = Left, Top = Top };
                    writer.Write(JsonSerializer.Serialize(saved));
                    Debug.WriteLine($"Wrote config from file:{ConfigFilePath}");
                    Debug.WriteLine($"- Left: {Left}");
                    Debug.WriteLine($"- Top: {Top}");
                }
            }
            this.Left = Left;
            this.Top = Top;

        }
        private DateTime _LastFullScreenDetectedTime;
        private void GobalTickHandler(object? sender, EventArgs e)
        {
            UpdateCountDownText();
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
        private void UpdateCountDownText()
        {
            var remaing = DateTime.Now - _endTime;
            GaokaoCountdownTextBlock.Text = $"距离高考还有：{remaing.Days}天";
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
            try
            {
                var AppFolder = GetAppFolder();
                string ConfigFilePath = System.IO.Path.Combine(AppFolder, "config.json");
                using (var writer = System.IO.File.CreateText(ConfigFilePath))
                {
                    SavedWindowPosition saved = new SavedWindowPosition() { Left = Left, Top = Top };
                    writer.Write(JsonSerializer.Serialize(saved));
                    Debug.WriteLine($"Wrote config from file:{ConfigFilePath}");
                    Debug.WriteLine($"- Left: {Left}");
                    Debug.WriteLine($"- Top: {Top}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Write config file failed!{ex}");
            }
        }
        private void CloseApplication(object sender, RoutedEventArgs e)
        {
            _timer?.Stop();
            this.Close();
        }
    }
}
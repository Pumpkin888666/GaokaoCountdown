using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

// Generate By ChatGPT Website
// 2026.11.29 Pumpkin
// Optimize By Deepseek in 2026.11.29
namespace GaokaoCountdown
{
    public static class ScreenDetector
    {
        #region Win32

        private const uint MONITOR_DEFAULTTONEAREST = 2;

        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;

        private const uint GW_HWNDNEXT = 2;

        private const long WS_CAPTION = 0x00C00000L;
        private const long WS_THICKFRAME = 0x00040000L;
        private const long WS_POPUP = 0x80000000L;   // 修复：原来 unchecked((int)0x80000000) 会符号扩展成 0xFFFFFFFF80000000

        private const long WS_EX_TOOLWINDOW = 0x00000080L;
        private const long WS_EX_APPWINDOW = 0x00040000L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const long WS_EX_NOACTIVATE = 0x08000000L;

        private const int DWMWA_CLOAKED = 14;

        private const uint LWA_ALPHA = 0x00000002;


        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();


        [DllImport("user32.dll")]
        static extern bool GetWindowRect(
            IntPtr hWnd,
            out RECT rect);


        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(
            IntPtr hWnd);


        [DllImport("user32.dll")]
        static extern bool IsIconic(
            IntPtr hWnd);


        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(
            IntPtr hwnd,
            uint dwFlags);


        [DllImport("user32.dll")]
        static extern bool GetMonitorInfo(
            IntPtr hMonitor,
            ref MONITORINFO lpmi);


        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(
            IntPtr hWnd,
            out uint processId);


        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(
            IntPtr hWnd,
            uint uCmd);


        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(
            IntPtr hWnd,
            StringBuilder lpClassName,
            int nMaxCount);


        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(
            IntPtr hwnd,
            int dwAttribute,
            out int pvAttribute,
            int cbAttribute);


        [DllImport("user32.dll")]
        static extern bool GetLayeredWindowAttributes(
            IntPtr hwnd,
            out uint pcrKey,
            out byte pbAlpha,
            out uint pdwFlags);


        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        static extern IntPtr GetWindowLongPtr64(
            IntPtr hWnd,
            int nIndex);


        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        static extern IntPtr GetWindowLong32(
            IntPtr hWnd,
            int nIndex);


        static IntPtr GetWindowLongPtr(
            IntPtr hWnd,
            int index)
        {
            if (IntPtr.Size == 8)
                return GetWindowLongPtr64(hWnd, index);

            return GetWindowLong32(hWnd, index);
        }


        #endregion



        #region Struct


        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }


        [StructLayout(LayoutKind.Sequential)]
        struct MONITORINFO
        {
            public int cbSize;

            public RECT rcMonitor;

            public RECT rcWork;

            public uint dwFlags;
        }


        #endregion




        /// <summary>
        /// 判断当前是否有程序全屏
        /// </summary>
        public static bool IsFullscreen()
        {
            IntPtr hwnd = GetForegroundWindow();

            if (hwnd == IntPtr.Zero)
                return false;

            if (!IsWindowVisible(hwnd))
                return false;

            if (IsIconic(hwnd))
                return false;

            if (IsIgnoredWindow(hwnd))
                return false;

            if (!GetWindowRect(hwnd, out RECT rect))
                return false;

            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);

            MONITORINFO info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(info);

            if (!GetMonitorInfo(monitor, ref info))
                return false;

            bool coverScreen =
                Math.Abs(rect.Left - info.rcMonitor.Left) <= 1 &&
                Math.Abs(rect.Top - info.rcMonitor.Top) <= 1 &&
                Math.Abs(rect.Right - info.rcMonitor.Right) <= 1 &&
                Math.Abs(rect.Bottom - info.rcMonitor.Bottom) <= 1;

            if (!coverScreen)
                return false;

            long style = GetWindowLongPtr(hwnd, GWL_STYLE).ToInt64();

            bool popup = (style & WS_POPUP) != 0;
            bool caption = (style & WS_CAPTION) != 0;
            bool thick = (style & WS_THICKFRAME) != 0;

            // 无边框全屏
            if (popup)
                return true;

            // 没有标题栏和边框
            if (!caption && !thick)
                return true;

            /*
             * 某些程序：
             * PowerPoint
             * Chrome F11
             * 视频播放器
             *
             * Style 可能仍然存在
             * 因为窗口已经覆盖整个 Monitor
             * 所以认为全屏
             */

            return true;
        }





        /// <summary>
        /// 判断自己的 Widget 下方是否存在真正的应用窗口。
        /// 
        /// myWindow: 你的 WPF 窗口 Handle。
        /// 
        /// 关键改进：
        ///   1) hwnd == IntPtr.Zero 直接返回 false，避免 GetWindow(0, GW_HWNDNEXT)
        ///      拿到 Z 序最顶层窗口导致永远 true。
        ///   2) 增加"应用窗口"判定（cloaked / toolwindow / 透明层 / 有无标题栏），
        ///      不再靠无穷尽的黑名单。
        ///   3) 增加矩形重叠判断，只有与 widget 有交集的窗口才算被遮挡。
        /// </summary>
        public static bool HasWindowBehind(IntPtr myWindow)
        {
            if (myWindow == IntPtr.Zero)
                return false;

            if (!GetWindowRect(myWindow, out RECT myRect))
                return false;

            IntPtr hwnd = GetWindow(myWindow, GW_HWNDNEXT);

            while (hwnd != IntPtr.Zero)
            {
                IntPtr next = GetWindow(hwnd, GW_HWNDNEXT);

                if (!IsRealAppWindow(hwnd))
                {
                    hwnd = next;
                    continue;
                }

                if (!GetWindowRect(hwnd, out RECT rect))
                {
                    hwnd = next;
                    continue;
                }

                if (rect.Width <= 0 || rect.Height <= 0)
                {
                    hwnd = next;
                    continue;
                }

                // 与我的 widget 矩形是否有交集
                bool overlap =
                    rect.Left < myRect.Right &&
                    rect.Right > myRect.Left &&
                    rect.Top < myRect.Bottom &&
                    rect.Bottom > myRect.Top;

                if (overlap)
                    return true;

                hwnd = next;
            }

            return false;
        }





        /// <summary>
        /// 返回导致 HasWindowBehind 判定为 true 的那个窗口信息，
        /// 用于排查"背后明明只有桌面却返回 true"的问题。
        /// </summary>
        public static string DiagnoseHasWindowBehind(IntPtr myWindow)
        {
            if (myWindow == IntPtr.Zero)
                return "hwnd == IntPtr.Zero（句柄无效，HasWindowBehind 必返回 false）";

            if (!GetWindowRect(myWindow, out RECT myRect))
                return "GetWindowRect(myWindow) 失败";

            IntPtr hwnd = GetWindow(myWindow, GW_HWNDNEXT);

            while (hwnd != IntPtr.Zero)
            {
                IntPtr next = GetWindow(hwnd, GW_HWNDNEXT);

                if (!IsRealAppWindow(hwnd))
                {
                    hwnd = next;
                    continue;
                }

                if (!GetWindowRect(hwnd, out RECT rect))
                {
                    hwnd = next;
                    continue;
                }

                bool overlap =
                    rect.Left < myRect.Right &&
                    rect.Right > myRect.Left &&
                    rect.Top < myRect.Bottom &&
                    rect.Bottom > myRect.Top;

                if (overlap)
                {
                    GetWindowThreadProcessId(hwnd, out uint pid);
                    string proc = "?";
                    try { proc = Process.GetProcessById((int)pid).ProcessName; } catch { }

                    StringBuilder sb = new StringBuilder(256);
                    GetClassName(hwnd, sb, sb.Capacity);

                    long style = GetWindowLongPtr(hwnd, GWL_STYLE).ToInt64();
                    long exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();

                    return
                        $"元凶 hwnd=0x{hwnd:X} proc={proc} class={sb} " +
                        $"rect=({rect.Left},{rect.Top},{rect.Right},{rect.Bottom}) " +
                        $"style=0x{style:X} exStyle=0x{exStyle:X}";
                }

                hwnd = next;
            }

            return "未找到任何重叠的应用窗口（HasWindowBehind 应返回 false）";
        }





        /// <summary>
        /// 判断一个窗口是否"看起来像真正的应用窗口"。
        /// 分层过滤：
        ///   可见 / 非最小化
        ///   DWM cloaked（虚拟桌面残留、UWP 关闭残留）
        ///   WS_EX_TOOLWINDOW（工具窗 / 不在 Alt+Tab）
        ///   WS_EX_NOACTIVATE（不可激活）
        ///   全透明的分层窗口
        ///   白名单（进程名 / 类名）
        ///   必须带 WS_EX_APPWINDOW 或 WS_CAPTION
        /// </summary>
        private static bool IsRealAppWindow(IntPtr hwnd)
        {
            if (!IsWindowVisible(hwnd))
                return false;

            if (IsIconic(hwnd))
                return false;

            // ① DWM cloaked（老系统上调用失败则忽略）
            try
            {
                if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0
                    && cloaked != 0)
                    return false;
            }
            catch
            {
                // dwmapi 不可用（极老系统）时继续
            }

            long exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            long style = GetWindowLongPtr(hwnd, GWL_STYLE).ToInt64();

            // ② 工具窗、不可激活窗
            if ((exStyle & WS_EX_TOOLWINDOW) != 0)
                return false;

            if ((exStyle & WS_EX_NOACTIVATE) != 0)
                return false;

            // ③ 完全透明的分层窗口
            if ((exStyle & WS_EX_LAYERED) != 0
                && GetLayeredWindowAttributes(hwnd, out _, out byte alpha, out uint flags)
                && (flags & LWA_ALPHA) != 0
                && alpha == 0)
                return false;

            // ④ 白名单兜底
            if (IsIgnoredWindow(hwnd))
                return false;

            // ⑤ 必须"看起来像应用窗口"：
            //    有 WS_EX_APPWINDOW（会出现在 Alt+Tab）或者有标题栏。
            //    这一步能过滤掉 MSCTFIME UI / Default IME / 大量隐形系统窗口。
            bool hasAppWnd = (exStyle & WS_EX_APPWINDOW) != 0;
            bool hasCaption = (style & WS_CAPTION) != 0;

            return hasAppWnd || hasCaption;
        }





        /// <summary>
        /// 获取当前前台程序
        /// </summary>
        public static Process? GetForegroundProcess()
        {
            IntPtr hwnd = GetForegroundWindow();

            if (hwnd == IntPtr.Zero)
                return null;

            GetWindowThreadProcessId(hwnd, out uint pid);

            try
            {
                return Process.GetProcessById((int)pid);
            }
            catch
            {
                return null;
            }
        }





        /// <summary>
        /// 判断是否忽略窗口（进程名 / 类名黑名单）
        /// </summary>
        private static bool IsIgnoredWindow(IntPtr hwnd)
        {
            GetWindowThreadProcessId(hwnd, out uint pid);

            try
            {
                Process p = Process.GetProcessById((int)pid);

                string exe = p.ProcessName.ToLower();

                switch (exe)
                {
                    case "explorer":
                    case "dwm":
                    case "searchhost":
                    case "shellexperiencehost":
                    case "startmenuexperiencehost":
                    case "lockapp":
                    case "textinputhost":
                    case "ctfmon":              // 输入法框架
                    case "inputapp":            // Win11 输入
                    case "textinputframework":
                    case "sihost":
                    case "widgets":
                    case "widgetservice":
                        return true;
                }
            }
            catch
            {
            }

            StringBuilder sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);

            string cls = sb.ToString();

            switch (cls)
            {
                case "Progman":
                case "WorkerW":
                case "SHELLDLL_DefView":
                case "Shell_TrayWnd":
                case "Shell_SecondaryTrayWnd":
                case "NotifyIconOverflowWindow":
                case "MSCTFIME UI":         // 输入法框架窗口，最常见的隐形元凶
                case "IME":
                case "Default IME":
                case "DWM Window":
                case "SysShadow":
                case "ForegroundStaging":
                case "Tooltips_class32":
                case "Windows.UI.Core.CoreWindow":
                case "Windows.UI.Composition.DesktopWindowContentBridge":
                case "Windows.UI.Input.InputSite.WindowClass":
                case "ApplicationFrameWindow":
                case "XamlExplorerHostIslandWindow":
                case "MultitaskingViewFrame":
                case "TaskListThumbnailWnd":
                    return true;
            }

            return false;
        }

    }
}
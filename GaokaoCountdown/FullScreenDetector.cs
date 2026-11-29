using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

// Generate By ChatGPT Website
// 2026.11.29 Pumpkin
namespace GaokaoCountdown
{
    public static class ScreenDetector
    {
        #region Win32

        private const uint MONITOR_DEFAULTTONEAREST = 2;

        private const int GWL_STYLE = -16;

        private const uint GW_HWNDNEXT = 2;

        private const long WS_CAPTION = 0x00C00000L;
        private const long WS_THICKFRAME = 0x00040000L;
        private const long WS_POPUP = unchecked((int)0x80000000);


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


        [DllImport("user32.dll",
            CharSet = CharSet.Unicode)]
        static extern int GetClassName(
            IntPtr hWnd,
            StringBuilder lpClassName,
            int nMaxCount);



        [DllImport("user32.dll",
            EntryPoint = "GetWindowLongPtr")]
        static extern IntPtr GetWindowLongPtr64(
            IntPtr hWnd,
            int nIndex);



        [DllImport("user32.dll",
            EntryPoint = "GetWindowLong")]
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

            public int Width =>
                Right - Left;

            public int Height =>
                Bottom - Top;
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



            IntPtr monitor =
                MonitorFromWindow(
                    hwnd,
                    MONITOR_DEFAULTTONEAREST);



            MONITORINFO info = new MONITORINFO();

            info.cbSize =
                Marshal.SizeOf(info);



            if (!GetMonitorInfo(
                monitor,
                ref info))
                return false;




            bool coverScreen =
                Math.Abs(rect.Left -
                    info.rcMonitor.Left) <= 1 &&

                Math.Abs(rect.Top -
                    info.rcMonitor.Top) <= 1 &&

                Math.Abs(rect.Right -
                    info.rcMonitor.Right) <= 1 &&

                Math.Abs(rect.Bottom -
                    info.rcMonitor.Bottom) <= 1;



            if (!coverScreen)
                return false;



            long style =
                GetWindowLongPtr(
                    hwnd,
                    GWL_STYLE)
                .ToInt64();



            bool popup =
                (style & WS_POPUP) != 0;


            bool caption =
                (style & WS_CAPTION) != 0;


            bool thick =
                (style & WS_THICKFRAME) != 0;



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
             *
             * 因为窗口已经覆盖整个Monitor
             * 所以认为全屏
             */

            return true;
        }





        /// <summary>
        /// 判断自己的Widget下面是否有窗口
        /// 
        /// myWindow:
        /// 你的WPF窗口Handle
        /// </summary>
        public static bool HasWindowBehind(
            IntPtr myWindow)
        {

            IntPtr hwnd =
                GetWindow(
                    myWindow,
                    GW_HWNDNEXT);



            while (hwnd != IntPtr.Zero)
            {

                if (!IsWindowVisible(hwnd))
                {
                    hwnd =
                        GetWindow(
                            hwnd,
                            GW_HWNDNEXT);

                    continue;
                }



                if (IsIgnoredWindow(hwnd))
                {
                    hwnd =
                        GetWindow(
                            hwnd,
                            GW_HWNDNEXT);

                    continue;
                }



                return true;
            }


            return false;
        }





        /// <summary>
        /// 获取当前前台程序
        /// </summary>
        public static Process? GetForegroundProcess()
        {
            IntPtr hwnd =
                GetForegroundWindow();



            if (hwnd == IntPtr.Zero)
                return null;



            GetWindowThreadProcessId(
                hwnd,
                out uint pid);



            try
            {
                return Process.GetProcessById(
                    (int)pid);
            }
            catch
            {
                return null;
            }
        }






        /// <summary>
        /// 判断是否忽略窗口
        /// </summary>
        private static bool IsIgnoredWindow(
            IntPtr hwnd)
        {

            GetWindowThreadProcessId(
                hwnd,
                out uint pid);



            try
            {
                Process p =
                    Process.GetProcessById(
                        (int)pid);



                string exe =
                    p.ProcessName
                    .ToLower();



                switch (exe)
                {
                    case "explorer":
                    case "dwm":
                    case "searchhost":
                    case "shellexperiencehost":
                    case "startmenuexperiencehost":
                    case "lockapp":
                    case "textinputhost":

                        return true;
                }

            }
            catch
            {

            }



            StringBuilder sb =
                new StringBuilder(256);



            GetClassName(
                hwnd,
                sb,
                sb.Capacity);



            string cls =
                sb.ToString();



            switch (cls)
            {
                case "Progman":
                case "WorkerW":
                case "Shell_TrayWnd":

                    return true;
            }



            return false;
        }

    }
}
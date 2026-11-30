using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace GaokaoCountdown
{
    internal class ConfigManager
    {
        internal record AppConfig
        {
            public double? Left { get; set; }
            public double? Top { get; set; }
            public string? StartupShortcutTarget { get; set; }
            public bool AutoRunSwitch { get; set; }
        }
        /// <summary>
        /// 获取存放数据文件夹位置。
        /// </summary>
        /// <returns></returns>
        public static string GetAppFolder()
        {
            string BasePath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string AppFolder = System.IO.Path.Combine(BasePath, "GaokaoCountdown");
            if (!Directory.Exists(AppFolder))
            {
                Directory.CreateDirectory(AppFolder);
            }
            return AppFolder;
        }
        /// <summary>
        /// 获取app配置。
        /// </summary>
        /// <returns></returns>
        public static AppConfig? GetConfig()
        {
            var AppFolder = GetAppFolder();
            string ConfigFilePath = System.IO.Path.Combine(AppFolder, "config.json");
            if (!File.Exists(ConfigFilePath)) return null;
            try
            {
                string FileContent = File.ReadAllText(ConfigFilePath);
                Debug.WriteLine($"Read config from file:{ConfigFilePath}");
                return JsonSerializer.Deserialize<AppConfig>(FileContent);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to deserialize config file -> {ex}");
                File.Delete(ConfigFilePath);
                Debug.WriteLine($"Deleted config file -> {ConfigFilePath}");
                return null;
            }
        }
        /// <summary>
        /// 写入配置文件。
        /// </summary>
        /// <param name="AppConf"></param>
        /// <returns></returns>
        private static bool WriteConfigFile(AppConfig AppConf)
        {
            var AppFolder = GetAppFolder();
            string ConfigFilePath = Path.Combine(AppFolder, "config.json");
            try
            {
                using (var writer = File.CreateText(ConfigFilePath))
                {
                    writer.Write(JsonSerializer.Serialize(AppConf));
                    Debug.WriteLine($"Wrote config to file:{ConfigFilePath}");
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Wrote config file failed.->{ex}");
#if DEBUG
                MessageBox.Show($"写入配置文件时发生错误：\n{ex}","错误",MessageBoxButton.OK,MessageBoxImage.Error);
#endif
            }
            return false;
        }
        /// <summary>
        /// 设置配置，留空则默认保持原有内容。
        /// </summary>
        /// <param name="Left"></param>
        /// <param name="Top"></param>
        /// <param name="StartupShortcutTarget"></param>
        public static void SetConfig(double? Left = null, double? Top = null, string? StartupShortcutTarget = null,bool? AutoRunSwitch = null)
        {
            AppConfig? AppConf = GetConfig();
            if (AppConf == null) AppConf = new AppConfig();
            if (Left != null) AppConf.Left = Left;
            if (Top != null) AppConf.Top = Top;
            if (StartupShortcutTarget != null) AppConf.StartupShortcutTarget = StartupShortcutTarget;
            if (AutoRunSwitch != null) AppConf.AutoRunSwitch = (bool)AutoRunSwitch;
            if (AppConf != GetConfig())
            {
                if (WriteConfigFile(AppConf))
                {
                    Debug.WriteLine("Wrote config file successfully");
                    return;
                }
                else
                {
                    Debug.WriteLine("Wrote config file failed");
                }
            }
        }
    }
}

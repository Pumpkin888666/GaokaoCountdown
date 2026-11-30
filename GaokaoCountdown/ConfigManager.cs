using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using static GaokaoCountdown.ConfigManager;

namespace GaokaoCountdown
{
    internal class ConfigManager
    {
        private static AppConfig? _config_cache = null;
        internal enum ClassFunctionType
        {
            ShowTimeTable, // 只显示时间表
            ShowClassTable, // 显示课程表
        }
        internal record AppConfig
        {
            public double? Left { get; set; } // 窗口位置Left
            public double? Top { get; set; } // 窗口位置Top
            public string? StartupShortcutTarget { get; set; } // 自启动目标 用于检测创建的自启动快捷方式是否正确
            public bool AutoRunSwitch { get; set; } // 自启动开关
            public bool ZWSCSwtich { get; set; } // 作文素材显示开关
            public bool ClassFunction { get; set; } // 课程表功能
            public ClassFunctionType ClassFunction_Type { get; set; } // 课表功能模式
            public string? ClassFunction_FilePath { get; set; } // 课表功能的数据文件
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
        /// 把配置恢复成初始的样子，然后写入。
        /// </summary>
        public static void DefaultConfig()
        {
            SetConfig(null,null,null,true,true,false,null,null);
        }
        /// <summary>
        /// 获取app配置。
        /// </summary>
        /// <returns></returns>
        public static AppConfig? GetConfig(bool JumpCache = false)
        {
            if (_config_cache != null && !JumpCache) return _config_cache; // 缓存
            var AppFolder = GetAppFolder();
            string ConfigFilePath = System.IO.Path.Combine(AppFolder, "config.json");
            if (!File.Exists(ConfigFilePath)){
                DefaultConfig();
                return null;
            };
            try
            {
                string FileContent = File.ReadAllText(ConfigFilePath);
                Debug.WriteLine($"Read config from file:{ConfigFilePath}");
                var AppConf = JsonSerializer.Deserialize<AppConfig>(FileContent);
                _config_cache = AppConf;
                return AppConf;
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
        public static void SetConfig(double? Left = null, double? Top = null, string? StartupShortcutTarget = null, bool? AutoRunSwitch = null, bool? ZWSCSwtich = null, bool? ClassFunction = null, ClassFunctionType? ClassFunction_Type = null, string? ClassFunction_FilePath = null)
        {
            AppConfig? AppConf = GetConfig();
            if (AppConf == null) AppConf = new AppConfig();
            if (Left != null) AppConf.Left = Left;
            if (Top != null) AppConf.Top = Top;
            if (StartupShortcutTarget != null) AppConf.StartupShortcutTarget = StartupShortcutTarget;
            if (AutoRunSwitch != null) AppConf.AutoRunSwitch = (bool)AutoRunSwitch;
            if (ZWSCSwtich != null) AppConf.ZWSCSwtich = (bool)ZWSCSwtich;
            if (ClassFunction != null) AppConf.ClassFunction = (bool)ClassFunction;
            if (ClassFunction_Type != null) AppConf.ClassFunction_Type = (ClassFunctionType)ClassFunction_Type;
            if (ClassFunction_FilePath != null) AppConf.ClassFunction_FilePath = ClassFunction_FilePath;
            if (AppConf != GetConfig(JumpCache:true))
            {
                if (WriteConfigFile(AppConf))
                {
                    Debug.WriteLine("Wrote config file successfully");
                    RefreshConfig();
                    return;
                }
                else
                {
                    RefreshConfig();
                    Debug.WriteLine("Wrote config file failed");
                }
            }
            Debug.WriteLine("Jumped writing config file.");
        }
        /// <summary>
        /// 刷新配置缓存
        /// </summary>
        public static void RefreshConfig()
        {
            _config_cache = null;
            Debug.WriteLine("Refresh config successed");
        }
    }
}

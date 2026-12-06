using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace GaokaoCountdown
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 创建快捷方式
            string BaseStartupPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            string ExpectedStartupShortcutPlace = Path.Combine(BaseStartupPath, "GaokaoCountdown.lnk");
            Debug.WriteLine($"ExpectedStartupShortcutPlace:{ExpectedStartupShortcutPlace}");
            var AppConf = ConfigManager.GetConfig();
            if (AppConf == null || AppConf.AutoRunSwitch)
            {
                if (!File.Exists(ExpectedStartupShortcutPlace) || AppConf?.StartupShortcutTarget != Environment.ProcessPath!)
                {
                    if (Environment.ProcessPath != null)
                    {
                        ShortcutCreator.CreateShortcut(BaseStartupPath, "GaokaoCountdown", Environment.ProcessPath, "高考倒计时入口文件");
                        Debug.WriteLine($"Created shortcut in startup folder:{ExpectedStartupShortcutPlace}");
                        ConfigManager.SetConfig(StartupShortcutTarget: Environment.ProcessPath, AutoRunSwitch: true);
                    }
                    else
                    {
                        Debug.WriteLine($"Failed: Create shortcut in startup folder failed! -> Enviroment.Process returned null");
                    }
                }
                else
                {
                    Debug.WriteLine("Shortcut in startup folder existed.");
                }
            }else if(AppConf != null && !AppConf.AutoRunSwitch)
            {
                string LinkPath = Path.Combine(BaseStartupPath, "GaokaoCountdown.lnk");
                // 删除自启动
                if (File.Exists(LinkPath))
                {
                    File.Delete(LinkPath);
                    Debug.WriteLine($"Deleted startup lnk because of config. -> {LinkPath}");
                }
            }

            // 遥测统计
            Cloud.DefaultStatisticAction();
        }
    }

}

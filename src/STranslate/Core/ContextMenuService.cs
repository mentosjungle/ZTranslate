using Microsoft.Win32;
using System.Diagnostics;
using System.IO;

namespace STranslate.Core;

/// <summary>
/// 管理Windows全局右键菜单注册的服务
/// </summary>
public class ContextMenuService
{
    private const string MenuName = "STranslateOcr";
    private const string MenuText = "截图并识别";

    /// <summary>
    /// 注册表项根路径
    /// </summary>
    private static readonly string[] RegistryPaths =
    [
        @"*\shell",                    // 文件右键菜单
        @"Directory\shell",            // 目录右键菜单
        @"Directory\Background\shell", // 目录背景右键菜单（空白处右键）
        @"Drive\shell"                 // 驱动器右键菜单
    ];

    /// <summary>
    /// 检查右键菜单是否已注册
    /// </summary>
    public bool IsRegistered()
    {
        try
        {
            foreach (var basePath in RegistryPaths)
            {
                using var key = Registry.ClassesRoot.OpenSubKey($@"{basePath}\{MenuName}");
                if (key != null)
                    return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            LogError("检查右键菜单注册状态失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 注册右键菜单
    /// </summary>
    public bool Register()
    {
        try
        {
            var exePath = GetExecutablePath();
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
            {
                LogError("无法获取可执行文件路径");
                return false;
            }

            // 构建命令：使用 --screenshot-ocr 参数
            var command = $"\"{exePath}\" --screenshot-ocr";

            foreach (var basePath in RegistryPaths)
            {
                try
                {
                    // 创建主菜单项
                    using var menuKey = Registry.ClassesRoot.CreateSubKey($@"{basePath}\{MenuName}");
                    if (menuKey != null)
                    {
                        menuKey.SetValue("", MenuText);
                        menuKey.SetValue("Icon", $"\"{exePath}\",0");

                        // 添加"在STranslate中打开"作为子菜单
                        using var commandKey = menuKey.CreateSubKey("command");
                        commandKey?.SetValue("", command);
                    }
                }
                catch (Exception ex)
                {
                    LogError($"注册右键菜单失败: {basePath}", ex);
                }
            }

            LogInfo("右键菜单注册成功");
            return true;
        }
        catch (Exception ex)
        {
            LogError("注册右键菜单失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 注销右键菜单
    /// </summary>
    public bool Unregister()
    {
        try
        {
            foreach (var basePath in RegistryPaths)
            {
                try
                {
                    Registry.ClassesRoot.DeleteSubKeyTree($@"{basePath}\{MenuName}", false);
                }
                catch (Exception ex)
                {
                    LogError($"注销右键菜单失败: {basePath}", ex);
                }
            }

            LogInfo("右键菜单注销成功");
            return true;
        }
        catch (Exception ex)
        {
            LogError("注销右键菜单失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 获取当前可执行文件的完整路径
    /// </summary>
    private string? GetExecutablePath()
    {
        try
        {
            // 获取当前进程的可执行文件路径
            var process = Process.GetCurrentProcess();
            var mainModule = process.MainModule;
            if (mainModule != null)
            {
                var path = mainModule.FileName;
                return path;
            }

            // 备选方案：使用应用程序入口点
            return Environment.ProcessPath;
        }
        catch (Exception ex)
        {
            LogError("获取可执行文件路径失败", ex);
            return null;
        }
    }

    /// <summary>
    /// 刷新Windows Shell，使更改立即生效
    /// </summary>
    public void RefreshShell()
    {
        try
        {
            // 通知系统刷新图标和设置
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch (Exception ex)
        {
            LogError("刷新Shell失败", ex);
        }
    }

    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    private static extern void SHChangeNotify(long wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    #region Logging Helpers

    private void LogInfo(string message)
    {
        try
        {
            var logger = Ioc.Default.GetService<Microsoft.Extensions.Logging.ILogger<ContextMenuService>>();
            logger?.LogInformation(message);
        }
        catch
        {
            // 如果无法获取logger，忽略
            Debug.WriteLine($"[ContextMenuService] INFO: {message}");
        }
    }

    private void LogError(string message, Exception? ex = null)
    {
        try
        {
            var logger = Ioc.Default.GetService<Microsoft.Extensions.Logging.ILogger<ContextMenuService>>();
            if (ex != null)
                logger?.LogError(ex, message);
            else
                logger?.LogError(message);
        }
        catch
        {
            // 如果无法获取logger，忽略
            Debug.WriteLine($"[ContextMenuService] ERROR: {message}");
            if (ex != null)
                Debug.WriteLine($"Exception: {ex.Message}");
        }
    }

    #endregion
}

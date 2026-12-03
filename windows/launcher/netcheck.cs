// GitHub 网络自检 · Windows 启动器
// 目的：给 winget / scoop 这类包管理器一个可执行入口（它们只认 exe，不认 ps1）。
// 行为与「一键网络自检.bat」一致：
//   不带参数        -> 打开交互菜单（NetCheckMenu.ps1）
//   --console       -> 同上（菜单）
//   --cli           -> 跑一次完整自检，后面的参数继续透传
//   其它参数        -> 全部转给 netcheck.ps1（如 -Quick、-About、-CheckUpdate、-NoBrowser）
// 本程序只做一件事：找到同目录的脚本，用 powershell.exe 起子进程，退出码原样返回。
// 注意：winget 的 portable 安装会在 WinGet\Links 里放一个符号链接指向本 exe，
// 此时「exe 所在目录」是 Links 目录而不是真正的安装目录，所以下面会先把 exe 的真实路径解出来。

using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

[assembly: System.Reflection.AssemblyTitle("NetCheck")]
[assembly: System.Reflection.AssemblyProduct("GitHub 网络自检")]
[assembly: System.Reflection.AssemblyCompany("neurotracee")]
[assembly: System.Reflection.AssemblyVersion("1.1.8.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.8.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.1.8.0")]
[assembly: System.Reflection.AssemblyCopyright("Apache License 2.0")]

internal static class Program
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandle(IntPtr hFile, StringBuilder lpszFilePath, uint cchFilePath, uint dwFlags);

    private static int Main(string[] args)
    {
        string dir = RealDirectory(AppDomain.CurrentDomain.BaseDirectory, "netcheck.exe");

        string script = "netcheck.ps1";
        string forward = "";

        if (args.Length == 0)
        {
            script = "NetCheckMenu.ps1";
        }
        else if (args[0].Equals("--console", StringComparison.OrdinalIgnoreCase)
              || args[0].Equals("-console", StringComparison.OrdinalIgnoreCase))
        {
            script = "NetCheckMenu.ps1";
        }
        else if (args[0].Equals("--cli", StringComparison.OrdinalIgnoreCase)
              || args[0].Equals("-cli", StringComparison.OrdinalIgnoreCase))
        {
            string[] rest = new string[args.Length - 1];
            Array.Copy(args, 1, rest, 0, rest.Length);
            forward = QuoteAll(rest);
        }
        else
        {
            forward = QuoteAll(args);
        }

        string target = Path.Combine(dir, script);
        if (!File.Exists(target))
        {
            Console.Error.WriteLine("[错误] 同目录下找不到 " + script + "，请把 exe 与脚本放在一起。");
            return 2;
        }

        string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                                 @"WindowsPowerShell\v1.0\powershell.exe");
        if (!File.Exists(ps)) ps = "powershell.exe";

        StringBuilder cmdline = new StringBuilder();
        cmdline.Append("-NoProfile -ExecutionPolicy Bypass -File \"");
        cmdline.Append(target);
        cmdline.Append('"');
        if (forward.Length > 0)
        {
            cmdline.Append(' ');
            cmdline.Append(forward);
        }

        ProcessStartInfo psi = new ProcessStartInfo(ps, cmdline.ToString());
        psi.UseShellExecute = false;
        psi.WorkingDirectory = dir;

        using (Process p = Process.Start(psi))
        {
            p.WaitForExit();
            return p.ExitCode;
        }
    }

    // 把符号链接还原成真实目录；失败就退回传入的目录
    private static string RealDirectory(string dir, string exeName)
    {
        try
        {
            string probe = Path.Combine(dir, exeName);
            if (!File.Exists(probe)) return dir;
            using (FileStream fs = new FileStream(probe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                StringBuilder sb = new StringBuilder(1024);
                uint n = GetFinalPathNameByHandle(fs.SafeFileHandle.DangerousGetHandle(), sb, (uint)sb.Capacity, 0);
                if (n == 0 || n >= sb.Capacity) return dir;
                string real = sb.ToString();
                if (real.StartsWith(@"\\?\UNC\", StringComparison.Ordinal)) real = @"\\" + real.Substring(8);
                else if (real.StartsWith(@"\\?\", StringComparison.Ordinal)) real = real.Substring(4);
                string realDir = Path.GetDirectoryName(real);
                return string.IsNullOrEmpty(realDir) ? dir : realDir;
            }
        }
        catch
        {
            return dir;
        }
    }

    private static string QuoteAll(string[] items)
    {
        if (items == null || items.Length == 0) return "";
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < items.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            string s = items[i] ?? "";
            if (s.IndexOf(' ') >= 0 || s.IndexOf('\t') >= 0)
            {
                sb.Append('"').Append(s.Replace("\"", "\\\"")).Append('"');
            }
            else
            {
                sb.Append(s);
            }
        }
        return sb.ToString();
    }
}

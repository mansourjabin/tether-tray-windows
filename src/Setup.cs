using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("TetherTray Setup")]
[assembly: AssemblyProduct("TetherTray")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

internal static class SetupProgram
{
    [STAThread]
    private static void Main()
    {
        Install("TetherTray", "TetherTray.exe", "TetherTray.exe");
    }

    private static void Install(string appName, string resourceName, string fileName)
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), appName);
            string target = Path.Combine(dir, fileName);
            foreach (Process process in Process.GetProcessesByName(appName))
            {
                try { process.Kill(); process.WaitForExit(1500); } catch { } finally { process.Dispose(); }
            }
            Directory.CreateDirectory(dir);
            using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (input == null) throw new InvalidOperationException("Embedded application not found.");
                using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None)) input.CopyTo(output);
            }
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                key.SetValue(appName, "\"" + target + "\"");
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            MessageBox.Show("TetherTray نصب شد و با ورود به ویندوز خودکار اجرا می‌شود.", "TetherTray Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("نصب انجام نشد:\n" + ex.Message, "TetherTray Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("TetherTray")]
[assembly: System.Reflection.AssemblyDescription("Live USDT/IRT price in the Windows system tray")]
[assembly: System.Reflection.AssemblyCompany("TetherTray contributors")]
[assembly: System.Reflection.AssemblyProduct("TetherTray")]
[assembly: System.Reflection.AssemblyCopyright("Copyright 2026 TetherTray contributors")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        bool created;
        using (var mutex = new Mutex(true, "TetherTray.IR.v2", out created))
        {
            if (!created) return;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayContext());
        }
    }
}

internal sealed class TrayContext : ApplicationContext
{
    private const string ApiUrl = "https://apiv2.nobitex.ir/market/stats?srcCurrency=usdt&dstCurrency=rls";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "TetherTray";
    private const string ProjectUrl = "https://github.com/mansourjabin/tether-tray-windows";

    private readonly NotifyIcon tray = new NotifyIcon();
    private readonly ToolStripMenuItem priceItem = new ToolStripMenuItem("در حال دریافت قیمت…");
    private readonly ToolStripMenuItem startupItem = new ToolStripMenuItem("اجرا با شروع ویندوز");
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    private decimal? lastPrice;
    private bool updating;
    private Icon currentIcon;

    public TrayContext()
    {
        priceItem.Enabled = false;
        startupItem.Checked = IsStartupEnabled();
        startupItem.Click += ToggleStartup;

        var refreshItem = new ToolStripMenuItem("تازه‌سازی قیمت");
        refreshItem.Click += async (s, e) => await UpdatePrice();
        var exitItem = new ToolStripMenuItem("خروج");
        exitItem.Click += (s, e) => ExitThread();
        var githubItem = new ToolStripMenuItem("صفحه GitHub پروژه");
        githubItem.Click += (s, e) =>
        {
            try { Process.Start(new ProcessStartInfo(ProjectUrl) { UseShellExecute = true }); }
            catch { }
        };

        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        menu.Items.Add(priceItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(refreshItem);
        menu.Items.Add(startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(githubItem);
        menu.Items.Add(exitItem);

        SetIcon("…", Color.FromArgb(42, 48, 60));
        tray.Text = "قیمت تتر — در حال دریافت…";
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.MouseClick += TrayMouseClick;

        timer.Interval = 600000;
        timer.Tick += async (s, e) => await UpdatePrice();
        timer.Start();
        Task initialUpdate = UpdatePrice();
    }

    private async Task UpdatePrice()
    {
        if (updating) return;
        updating = true;
        try
        {
            string json;
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "TetherTray/1.0";
                client.Encoding = System.Text.Encoding.UTF8;
                json = await client.DownloadStringTaskAsync(ApiUrl);
            }

            var root = new JavaScriptSerializer().DeserializeObject(json) as System.Collections.Generic.Dictionary<string, object>;
            if (root == null || !root.ContainsKey("status") || Convert.ToString(root["status"]) != "ok")
                throw new InvalidDataException("Invalid price response");
            var stats = root["stats"] as System.Collections.Generic.Dictionary<string, object>;
            if (stats == null) throw new InvalidDataException("Market data missing");

            System.Collections.Generic.Dictionary<string, object> market = null;
            foreach (var pair in stats)
            {
                if (pair.Key.Replace("_", "-").ToLowerInvariant() == "usdt-rls")
                {
                    market = pair.Value as System.Collections.Generic.Dictionary<string, object>;
                    break;
                }
            }
            if (market == null || !market.ContainsKey("latest")) throw new InvalidDataException("USDT/RLS market missing");

            decimal rial = decimal.Parse(Convert.ToString(market["latest"]), CultureInfo.InvariantCulture);
            decimal toman = decimal.Round(rial / 10m, 0);
            Color color = !lastPrice.HasValue || toman == lastPrice.Value
                ? Color.FromArgb(40, 111, 210)
                : toman > lastPrice.Value ? Color.FromArgb(22, 145, 83) : Color.FromArgb(211, 58, 58);

            SetIcon(FormatShort(toman), color);
            string full = string.Format(CultureInfo.InvariantCulture, "{0:N0}", toman);
            tray.Text = Truncate("تتر: " + full + " تومان", 63);
            priceItem.Text = "تتر: " + full + " تومان";
            lastPrice = toman;
        }
        catch
        {
            priceItem.Text = "خطا در دریافت قیمت — دوباره تلاش می‌شود";
            tray.Text = "خطا در دریافت قیمت تتر";
            if (!lastPrice.HasValue) SetIcon("!", Color.FromArgb(211, 58, 58));
        }
        finally { updating = false; }
    }

    private static string FormatShort(decimal toman)
    {
        decimal thousands = toman / 1000m;
        return thousands < 1000m
            ? decimal.Round(thousands, 0).ToString("0", CultureInfo.InvariantCulture)
            : (thousands / 1000m).ToString("0.0", CultureInfo.InvariantCulture) + "m";
    }

    private void TrayMouseClick(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        tray.BalloonTipTitle = "قیمت لحظه‌ای تتر";
        tray.BalloonTipText = priceItem.Text;
        tray.BalloonTipIcon = ToolTipIcon.Info;
        tray.ShowBalloonTip(2500);
    }

    private void ToggleStartup(object sender, EventArgs e)
    {
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (startupItem.Checked)
                {
                    key.DeleteValue(RunName, false);
                    startupItem.Checked = false;
                }
                else
                {
                    key.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                    startupItem.Checked = true;
                }
            }
        }
        catch { MessageBox.Show("تغییر اجرای خودکار ممکن نشد.", "TetherTray"); }
    }

    private static bool IsStartupEnabled()
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                return key != null && key.GetValue(RunName) != null;
        }
        catch { return false; }
    }

    private void SetIcon(string text, Color background)
    {
        using (var bitmap = new Bitmap(32, 32))
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            graphics.Clear(Color.Transparent);
            using (var outer = new SolidBrush(Color.FromArgb(32, 36, 44))) graphics.FillEllipse(outer, 0, 0, 31, 31);
            using (var brush = new SolidBrush(background)) graphics.FillEllipse(brush, 2, 2, 27, 27);
            using (var shine = new SolidBrush(Color.FromArgb(65, 255, 255, 255))) graphics.FillEllipse(shine, 7, 4, 18, 6);
            float size = text.Length <= 2 ? 17f : text.Length == 3 ? 14f : 10f;
            using (var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(Color.White))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                graphics.DrawString(text, font, brush, new RectangleF(0, -1, 32, 32), format);

            IntPtr handle = bitmap.GetHicon();
            try
            {
                Icon icon = (Icon)Icon.FromHandle(handle).Clone();
                tray.Icon = icon;
                if (currentIcon != null) currentIcon.Dispose();
                currentIcon = icon;
            }
            finally { DestroyIcon(handle); }
        }
    }

    protected override void ExitThreadCore()
    {
        timer.Stop();
        tray.Visible = false;
        tray.Dispose();
        if (currentIcon != null) currentIcon.Dispose();
        base.ExitThreadCore();
    }

    private static string Truncate(string value, int max) { return value.Length <= max ? value : value.Substring(0, max); }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);
}

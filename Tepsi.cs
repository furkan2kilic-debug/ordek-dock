// ^ dugmesinin paneli: Windows'un gizli simgelerinin altinda Wi-Fi, Bluetooth ve pil satiri.
// Ayrica: muzik/video oynarken saat ve tarihin dock'a inmesi, duvar kagidinin PhoneBox'a eslenmesi.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

class TepsiSeridi : Window
{
    readonly DockWindow d; readonly StackPanel ic = new StackPanel { Orientation = Orientation.Horizontal }; readonly TextBlock wSimge, wYazi, pSimge, pYazi; readonly Border govde; public readonly Button Wifi, Bt, Pil;
    readonly DispatcherTimer bak = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; DateTime acildi; bool menuGoruldu, basiliydi; public const double Boy = 58;

    static TextBlock S(string s) { return new TextBlock { Text = s, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center }; }
    static TextBlock Y(string s) { return new TextBlock { Text = s, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) }; }
    public TepsiSeridi(DockWindow dock)
    {
        d = dock; Title = "Ördek Tepsi"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.Width; Height = Boy; FontFamily = new FontFamily("Segoe UI"); UseLayoutRounding = true;
        wSimge = S(""); wYazi = Y("Wi-Fi"); pSimge = S(""); pYazi = Y(L.T("Pil"));
        Wifi = Ekle(wSimge, wYazi, L.T("Wi-Fi ağları"), delegate { DockWindow.HizliAyarlar(); }); Bt = Ekle(S(""), Y("Bluetooth"), L.T("Bluetooth cihazları"), delegate { Ac("ms-settings:bluetooth"); }); Pil = Ekle(pSimge, pYazi, L.T("Güç ve pil"), delegate { Ac("ms-settings:powersleep"); });
        govde = new Border { Child = ic, Background = DockWindow.B("#F51A1A1E"), BorderBrush = DockWindow.B("#26FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(3) }; Content = govde;
        SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x08000000); }; bak.Tick += delegate { Bak(); };
    }
    Button Ekle(TextBlock s, TextBlock y, string ad, Action a)
    {
        s.Foreground = Brushes.White; y.Foreground = DockWindow.B("#CCFFFFFF"); var p = new StackPanel(); p.Children.Add(s); p.Children.Add(y); var b = DockWindow.Flat("", 12, 9); b.Content = p; b.Width = 84; b.Margin = new Thickness(2); b.ToolTip = ad; b.Background = DockWindow.B("#14FFFFFF");
        b.Click += delegate { Kapan(); a(); }; ic.Children.Add(b); return b;
    }
    static void Ac(string uri) { try { Process.Start(uri); } catch (Exception) { } }
    public void Goster(double x, double alt) // x: ortasi, alt: alt kenari
    {
        bool w = false; try { w = NetworkInterface.GetAllNetworkInterfaces().Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && n.OperationalStatus == OperationalStatus.Up); } catch (Exception) { }
        wSimge.Opacity = w ? 1 : .45; wYazi.Text = w ? "Wi-Fi" : L.T("Bağlı değil"); var p = System.Windows.Forms.SystemInformation.PowerStatus; bool pil = p.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery && p.BatteryLifePercent <= 1; Pil.Visibility = pil ? Visibility.Visible : Visibility.Collapsed;
        if (pil) { int y = (int)Math.Round(p.BatteryLifePercent * 100); pYazi.Text = L.Yuzde(y); pSimge.Text = p.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online ? "" : y > 95 ? "" : ((char)(0xE850 + Math.Min(9, y / 10))).ToString(); }
        menuGoruldu = false; basiliydi = true; acildi = DateTime.Now; Opacity = 0; Show(); UpdateLayout(); Left = Math.Max(0, Math.Min(Math.Round(x - ActualWidth / 2), SystemParameters.PrimaryScreenWidth - ActualWidth)); Top = Math.Round(alt - Boy); Opacity = 1; bak.Start();
    }
    public void Kapan() { bak.Stop(); if (IsVisible) Hide(); }
    // Windows'un menusu kapaninca ya da baska yere tiklaninca kapanir
    void Bak()
    {
        bool menu = DockWindow.TepsiMenusuAcik; if (menu) menuGoruldu = true; double gecen = (DateTime.Now - acildi).TotalMilliseconds; Native.POINT c; Native.GetCursorPos(out c); double k = d.AdaOlcek, x = c.X / k, y = c.Y / k; bool ustunde = x >= Left && x <= Left + ActualWidth && y >= Top && y <= Top + Boy, basili = (Native.GetAsyncKeyState(1) & 0x8000) != 0, yeni = basili && !basiliydi; basiliydi = basili;
        if (ustunde) return; if (menuGoruldu && !menu && gecen > 1700) { Kapan(); return; } if (!menu && yeni && gecen > 300) Kapan();
    }
}

partial class DockWindow
{
    internal TepsiSeridi tepsi; internal static bool TepsiMenusuAcik { get { return TrayFlyout() != IntPtr.Zero; } } internal static void HizliAyarlar() { Keys(0x5B, 0x41); }
    internal bool TepsiAcik { get { return tepsi != null && tepsi.IsVisible; } }
    void TepsiGoster(FrameworkElement at) { if (tepsi == null) tepsi = new TepsiSeridi(this); double k = Olcek; tepsi.Goster(at.PointToScreen(new Point(at.ActualWidth / 2, 0)).X / k, bar.PointToScreen(new Point(0, 0)).Y / k - 8); }

    // ---------- muzik/video oynarken saat dock'ta ----------
    bool saatDockta; DateTime medyaDegisti = DateTime.MinValue; bool sonMedya; internal bool SaatDockta { get { return saatDockta; } }
    // Sarki arasinda gidip gelmesin diye degisiklik biraz oturunca uygulanir
    internal void MedyaDurumu(bool oynuyor)
    {
        if (oynuyor != sonMedya) { sonMedya = oynuyor; medyaDegisti = DateTime.Now; } bool istenen = oynuyor && ayar.saatMedyada; if (istenen == saatDockta || (DateTime.Now - medyaDegisti).TotalMilliseconds < (oynuyor ? 500 : 2500)) return;
        saatDockta = istenen; SaatGorunumu(); dizilim = null; Esle();
    }
    void SaatGorunumu() { Goster(clockBox, ayar.saat || saatDockta); }

    // ---------- duvar kagidi -> PhoneBox ----------
    FileSystemWatcher duvarIzci; DispatcherTimer duvarBekle;
    internal void DuvarEsle()
    {
        var kok = Path.GetFullPath(Path.Combine(dir, "..")); var js = Path.Combine(kok, "duvar-esle", "esle.js"); var node = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe"); if (testMode || !File.Exists(js) || !File.Exists(node) || !File.Exists(Path.Combine(kok, "duvar", "ayar.json"))) return;
        if (duvarBekle == null)
        {
            duvarBekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            duvarBekle.Tick += delegate { duvarBekle.Stop(); if (!ayar.phoneboxEsle) return; try { Process.Start(new ProcessStartInfo(node, "\"" + js + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(js) }).Dispose(); } catch (Exception) { } };
            duvarIzci = new FileSystemWatcher(Path.Combine(kok, "duvar"), "ayar.json*"); Action tetik = delegate { Dispatcher.BeginInvoke(new Action(delegate { duvarBekle.Stop(); duvarBekle.Start(); })); };
            duvarIzci.Changed += delegate { tetik(); }; duvarIzci.Created += delegate { tetik(); }; duvarIzci.Renamed += delegate { tetik(); }; duvarIzci.EnableRaisingEvents = true;
        }
        duvarBekle.Stop(); duvarBekle.Start();
    }
}

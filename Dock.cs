// Ördek Dock: ekranin altinda duran kisayol ve acik pencere cubugu (Pencereler.cs, Ayarlar.cs)
// Derleme: derle.ps1
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

public class Item
{
    public string name { get; set; }
    public string cmd { get; set; }
    public string args { get; set; }
    public string cwd { get; set; }
    public string icon { get; set; }
    public string proc { get; set; }      // calisiyor mu diye bakilan program adi
    public string close { get; set; }     // window | kill | cmd | bos (kapatma yok)
    public string closeCmd { get; set; }
    public string closeArgs { get; set; }
}

static class Native
{
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct SHFILEINFO
    {
        public IntPtr hIcon; public int iIcon; public uint attr;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string display;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type;
    }
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint c, byte a, uint f);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] public static extern short GetKeyState(int k); [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SHGetFileInfo(string p, uint a, ref SHFILEINFO i, uint cb, uint f);
    [DllImport("shell32.dll")] public static extern int SHGetImageList(int size, ref Guid id, out IntPtr list);
    [DllImport("comctl32.dll")] public static extern IntPtr ImageList_GetIcon(IntPtr list, int i, uint f);
}

partial class DockWindow : Window
{
    const string Api = "http://127.0.0.1:8765/api/";
    const double Gap = 12; double Base = 30, WinH = 130, BarH = 52;
    static readonly CultureInfo Tr = L.Kultur; // tarih ve ay adlari secilen dilde

    readonly string dir = AppDomain.CurrentDomain.BaseDirectory;
    readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 20000000 };
    readonly bool testMode;
    List<Item> items = new List<Item>();

    Yuzey bar; StackPanel row; Border label; TextBlock labelText; Canvas overlay;
    TextBlock clock, date, weather, temps; FrameworkElement info, clockBox, weatherBox; Button soundButton, gearButton;
    Popup panel; Slider vol, bri; TextBlock volText, briText; Button spk, hp;
    bool setting, shown = true, menuOpen; DateTime volHold, briHold; int volWant = -1, briWant = -1;
    IntPtr hwnd;

    public DockWindow(bool test)
    {
        testMode = test;
        Title = "Ördek Dock"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
        FontFamily = new FontFamily("Segoe UI"); Foreground = Brushes.White; UseLayoutRounding = true;
        Build(); Uygula(); Load();
        SourceInitialized += delegate
        {
            hwnd = new WindowInteropHelper(this).Handle;
            Native.SetWindowLong(hwnd, -20, Native.GetWindowLong(hwnd, -20) | 0x80 | 0x08000000); // arac penceresi, odak calmaz
            taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated"); HwndSource.FromHwnd(hwnd).AddHook(Hook); PencereleriBaslat(); GostergeBaslat(); AdaUygula(); if (!testMode) { DuvarEsle(); SicaklikBaslat(); }
            if (!File.Exists(KeepFile)) { Process.Start(Process.GetCurrentProcess().MainModule.FileName, "--bekci " + Process.GetCurrentProcess().Id); HideTaskbar(); }
        };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate { Dispatcher.BeginInvoke(new Action(delegate { Place(); if (ada != null) ada.Yerlestir(); })); };
        Every(1, Saat);
        Every(3, delegate { var t = Poll(); });
        Every(600, delegate { var t = Weather(); });
        var send = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) }; send.Tick += delegate { Flush(); }; send.Start();
        if (!testMode) { var hide = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; hide.Tick += delegate { AutoHide(); }; hide.Start(); }
    }

    static void Every(int sec, Action a)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) }; t.Tick += delegate { a(); }; t.Start();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Loaded, a);
    }

    static void Keys(params byte[] k) { foreach (var x in k) Native.keybd_event(x, 0, 0, UIntPtr.Zero); for (int i = k.Length - 1; i >= 0; i--) Native.keybd_event(k[i], 0, 2, UIntPtr.Zero); }

    // ---------- Windows gorev cubugu: dock acikken gizlenir, kapaninca eski haline doner ----------
    static string StateFile { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gorev-cubugu-eski.txt"); } }
    static string KeepFile { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gorev-cubugu-goster.txt"); } }
    bool barHidden; uint taskbarCreated;
    static IntPtr Tray() { return Native.FindWindow("Shell_TrayWnd", null); }
    // Gorunmez gorev cubugu yine de ekranin altinda yer ayirir (buyutulmus pencerelerin altinda bosluk kalir).
    // Dock acikken cubuk Windows'un kendi "otomatik gizle" durumuna alinir: pencereler ekranin en altina kadar uzanir. Kapaninca eski durum geri gelir.
    [StructLayout(LayoutKind.Sequential)] struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage, uEdge; public Native.RECT rc; public IntPtr lParam; }
    [DllImport("shell32.dll")] static extern UIntPtr SHAppBarMessage(uint msg, ref APPBARDATA d);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    static string OtoGizleFile { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gorev-cubugu-otogizle.txt"); } }
    static int CubukDurumu() { var d = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)), hWnd = Tray() }; return (int)SHAppBarMessage(4, ref d).ToUInt32(); } // ABM_GETSTATE
    static void CubukDurumuYaz(int s) { var d = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)), hWnd = Tray(), lParam = (IntPtr)s }; SHAppBarMessage(10, ref d); } // ABM_SETSTATE
    static void CubukOtoGizle()
    {
        try
        {
            int s = CubukDurumu(); if (!File.Exists(OtoGizleFile)) File.WriteAllText(OtoGizleFile, s.ToString());
            if ((s & 1) == 0) CubukDurumuYaz(s | 1); // ABS_AUTOHIDE
        }
        catch (Exception) { }
    }
    static void CubukOtoGizleGeriAl()
    {
        try { int s; if (File.Exists(OtoGizleFile) && int.TryParse(File.ReadAllText(OtoGizleFile), out s)) CubukDurumuYaz(s); File.Delete(OtoGizleFile); } catch (Exception) { }
    }
    // Cubuk kapatilmaz, gorunmez ve tiklanmaz yapilir: gizli simgeler menusu ve pencereler icin ayrilan yer calismaya devam eder
    static void Invisible(IntPtr t)
    {
        int x = Native.GetWindowLong(t, -20); if ((x & 0x80020) == 0x80020) return;
        Native.SetWindowLong(t, -20, x | 0x80020); Native.SetLayeredWindowAttributes(t, 0, 0, 2);
    }
    void HideTaskbar()
    {
        var t = Tray(); if (t == IntPtr.Zero) return;
        if (!File.Exists(StateFile)) File.WriteAllText(StateFile, Native.GetWindowLong(t, -20).ToString());
        Invisible(t); CubukOtoGizle(); barHidden = true; Place();
    }
    public static void RestoreTaskbar()
    {
        CubukOtoGizleGeriAl();
        if (!File.Exists(StateFile)) return;
        int old; var t = Tray();
        if (t != IntPtr.Zero && int.TryParse(File.ReadAllText(StateFile), out old)) { Native.SetLayeredWindowAttributes(t, 0, 255, 2); Native.SetWindowLong(t, -20, old); }
        File.Delete(StateFile);
    }
    IntPtr Hook(IntPtr h, int m, IntPtr w, IntPtr l, ref bool handled) { if (kabukMesaji != 0 && m == (int)kabukMesaji) KabukHaberi(w.ToInt32(), l); if (barHidden && m == (int)taskbarCreated) { File.Delete(StateFile); Dispatcher.BeginInvoke(new Action(HideTaskbar)); } return IntPtr.Zero; }
    protected override void OnClosed(EventArgs e) { SimdiYaz(); GostergeDurdur(); if (barHidden) RestoreTaskbar(); base.OnClosed(e); }

    void Place()
    {
        var wa = barHidden ? new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight) : SystemParameters.WorkArea;
        Left = wa.Left; Width = wa.Width; Height = WinH; Top = wa.Bottom - WinH;
    }

    // ---------- gorunum ----------
    internal static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
    static TextBlock T(double size, string color, FontWeight w) { return new TextBlock { FontSize = size, Foreground = B(color), FontWeight = w }; }

    void Build()
    {
        row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
        bar = new Yuzey { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
        // Simgeler buyudugunde cubugun disina tasabilsin diye ayri katmanda durur
        row.HorizontalAlignment = HorizontalAlignment.Center;
        labelText = T(12, "#FFFFFF", FontWeights.Normal);
        label = new Border { Child = labelText, Background = B("#D9000000"), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 4, 10, 5), Visibility = Visibility.Hidden };
        overlay = new Canvas { IsHitTestVisible = false }; overlay.Children.Add(label);
        var root = new Grid(); root.Children.Add(bar); root.Children.Add(row); root.Children.Add(overlay); root.RenderTransform = kokKay;
        // dock gizliyken altta ortada duran ince cizgi (adanin seridi gibi); fareyi ekranin altina goturunce dock cikar
        seritK = new Border { Width = 120, Height = 5, CornerRadius = new CornerRadius(2.5), Background = B("#D8EDEDF2"), BorderBrush = B("#50000000"), BorderThickness = new Thickness(0.6), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 3), Opacity = 0, IsHitTestVisible = false };
        Content = new Grid { Children = { root, seritK } };

        clock = T(14, "#FFFFFF", FontWeights.SemiBold); date = T(10, "#B8FFFFFF", FontWeights.Normal);
        weather = T(11, "#FFFFFF", FontWeights.SemiBold); temps = T(10, "#B8FFFFFF", FontWeights.Normal);
        weather.Text = ayar.sehir; temps.Text = "CPU –  GPU –";
        var a = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 14, 0) }; a.Children.Add(clock); a.Children.Add(date); clockBox = a;
        var c = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; c.Children.Add(weather); c.Children.Add(temps); weatherBox = c;
        var mdl = new FontFamily("Segoe MDL2 Assets");
        var gear = Flat("\uE713", 15); gear.FontFamily = mdl; gear.Width = 30; gear.Height = 30; gear.Margin = new Thickness(6, 0, 0, 0); gear.ToolTip = Tip(L.T("Dock ayarları")); gear.Click += delegate { AyarAc(); }; gearButton = gear;
        var snd = Flat("\uE767", 15); snd.FontFamily = mdl; snd.Width = 30; snd.Height = 30; snd.Margin = new Thickness(6, 0, 0, 0); snd.ToolTip = Tip(L.T("Ses ve parlaklık")); snd.Click += delegate { OpenPanel(snd); }; soundButton = snd;
        var ip = new StackPanel { Orientation = Orientation.Horizontal, Height = BarH, VerticalAlignment = VerticalAlignment.Bottom }; ip.Children.Add(a); ip.Children.Add(c); ip.Children.Add(snd); ip.Children.Add(gear); info = ip;

        MouseMove += delegate(object s, MouseEventArgs e) { Magnify(e.GetPosition(row)); };
        MouseLeave += delegate { uzerinde = null; if (!menuOpen) Magnify(new Point(-9999, 0)); };
        row.AllowDrop = bar.AllowDrop = true; row.Background = Brushes.Transparent;
        DragEventHandler over = delegate(object s, DragEventArgs e) { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; };
        DragEventHandler drop = delegate(object s, DragEventArgs e) { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null) foreach (var p in f) AddFile(p); e.Handled = true; };
        row.DragOver += over; bar.DragOver += over; row.Drop += drop; bar.Drop += drop;
        bar.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { ShowMenu(DockMenu()); e.Handled = true; };
        ip.Background = Brushes.Transparent; ip.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { ShowMenu(DockMenu()); e.Handled = true; };
        BuildPanel();
    }

    internal static Button Flat(string text, double size, double kose = 10)
    {
        var f = new FrameworkElementFactory(typeof(Border)); f.SetValue(Border.CornerRadiusProperty, new CornerRadius(kose));
        f.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); f.AppendChild(p);
        var b = new Button { Content = text, FontSize = size, Foreground = Brushes.White, Background = B("#1AFFFFFF"), Focusable = false, Cursor = Cursors.Hand, Template = new ControlTemplate(typeof(Button)) { VisualTree = f } };
        b.MouseEnter += delegate { b.Opacity = .75; }; b.MouseLeave += delegate { b.Opacity = 1; };
        return b;
    }

    UniformGrid sesSecimi;
    void BuildPanel()
    {
        var sp = new StackPanel { Width = 270 };
        volText = T(12, "#FFFFFF", FontWeights.SemiBold); briText = T(12, "#FFFFFF", FontWeights.SemiBold);
        vol = AddSlider(sp, L.T("Ses"), volText, 0, 1); bri = AddSlider(sp, L.T("Parlaklık"), briText, 5, 5);
        vol.ValueChanged += delegate { volText.Text = (int)vol.Value + "%"; if (!setting) { volWant = (int)vol.Value; volHold = DateTime.Now.AddSeconds(2.5); } };
        bri.ValueChanged += delegate { briText.Text = (int)bri.Value + "%"; if (!setting) { briWant = (int)(Math.Round(bri.Value / 5) * 5); briHold = DateTime.Now.AddSeconds(2.5); } };
        var g = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 10, -4, 0) };
        spk = Flat(L.T("Hoparlör"), 12); hp = Flat(L.T("Kulaklık"), 12);
        foreach (var b in new[] { spk, hp }) { b.Height = 34; b.Margin = new Thickness(4, 0, 4, 0); g.Children.Add(b); }
        spk.Click += delegate { Mark(1); var t = Post("run/ses-cikisi?value=1"); }; hp.Click += delegate { Mark(2); var t = Post("run/ses-cikisi?value=2"); };
        sp.Children.Add(g); sesSecimi = g; briText.Parent.SetValue(VisibilityProperty, Visibility.Collapsed); bri.Visibility = g.Visibility = Visibility.Collapsed;
        var qs = Flat(L.T("Wi-Fi, Bluetooth ve pil…"), 12); qs.Height = 34; qs.Margin = new Thickness(0, 8, 0, 0); qs.Click += delegate { panel.IsOpen = false; Keys(0x5B, 0x41); }; sp.Children.Add(qs);
        panel = new Popup { AllowsTransparency = true, StaysOpen = false, Placement = PlacementMode.Top, VerticalOffset = -14, HorizontalOffset = -240, PopupAnimation = PopupAnimation.Fade };
        panel.Child = new Border { Child = sp, Background = B("#F51A1A1E"), BorderBrush = B("#26FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(16, 12, 16, 16) };
        System.Windows.Documents.TextElement.SetForeground(panel.Child, Brushes.White); System.Windows.Documents.TextElement.SetFontFamily(panel.Child, new FontFamily("Segoe UI"));
        panel.Closed += delegate { menuOpen = false; };
    }

    static Slider AddSlider(Panel p, string name, TextBlock value, double min, double step)
    {
        var h = new DockPanel { Margin = new Thickness(0, 4, 0, 2) }; DockPanel.SetDock(value, Dock.Right); h.Children.Add(value); var n = T(12, "#CCFFFFFF", FontWeights.Normal); n.Text = name; h.Children.Add(n);
        var s = new Slider { Minimum = min, Maximum = 100, TickFrequency = step, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, SmallChange = step, LargeChange = step * 5, Focusable = false };
        p.Children.Add(h); p.Children.Add(s); return s;
    }

    void Mark(int n)
    {
        spk.Background = n == 1 ? Brushes.White : B("#1AFFFFFF"); spk.Foreground = n == 1 ? Brushes.Black : Brushes.White;
        hp.Background = n == 2 ? Brushes.White : B("#1AFFFFFF"); hp.Foreground = n == 2 ? Brushes.Black : Brushes.White;
        hp.Content = n == 3 ? L.T("Kulaklık (yok)") : L.T("Kulaklık");
    }

    static ToolTip Tip(string s) { return new ToolTip { Content = s, FontFamily = new FontFamily("Segoe UI"), FontSize = 12 }; }

    // ---------- gizli simgeler (Windows'un kendi menusu) ----------
    bool trayWasOpen; DateTime traySeen = DateTime.MinValue;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    static IntPtr TrayFlyout() { var h = IntPtr.Zero; while ((h = FindWindowEx(IntPtr.Zero, h, "TopLevelWindowForOverflowXamlIsland", null)) != IntPtr.Zero) if (Native.IsWindowVisible(h)) return h; return IntPtr.Zero; }
    // Gorev cubugu otomatik gizliyken Windows icindeki dugmeleri erisilemez yapiyor: gizlemeyi bir an kapatip dugmeye basar, sonra geri acar
    static bool PressChevron()
    {
        var bar = Native.FindWindow("Shell_TrayWnd", null); if (bar == IntPtr.Zero) return false;
        int durum = -1; try { durum = CubukDurumu(); } catch (Exception) { }
        bool otoGizli = durum >= 0 && (durum & 1) != 0;
        if (otoGizli) CubukDurumuYaz(durum & ~1);
        try
        {
            System.Windows.Automation.AutomationElement e = null;
            for (int i = 0; i < (otoGizli ? 24 : 1) && e == null; i++)
            {
                if (i > 0) System.Threading.Thread.Sleep(50);
                e = System.Windows.Automation.AutomationElement.FromHandle(bar).FindFirst(System.Windows.Automation.TreeScope.Descendants,
                    new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ClassNameProperty, "SystemTray.NormalButton"));
            }
            if (e == null) return false;
            ((System.Windows.Automation.InvokePattern)e.GetCurrentPattern(System.Windows.Automation.InvokePattern.Pattern)).Invoke();
            if (otoGizli) for (int i = 0; i < 20 && TrayFlyout() == IntPtr.Zero; i++) System.Threading.Thread.Sleep(50);
            return true;
        }
        finally { if (otoGizli) CubukDurumuYaz(durum); }
    }
    async Task OpenTray(FrameworkElement at)
    {
        try
        {
            var p = at.PointToScreen(new Point(at.ActualWidth / 2, 0)); var top = bar.PointToScreen(new Point(0, 0)).Y;
            traySeen = DateTime.Now; if (ayar.baglanti) TepsiGoster(at);
            if (!await Task.Run(() => PressChevron())) { if (!ayar.baglanti) MessageBox.Show(L.T("Windows'ta gizli simge yok."), "Ördek Dock"); return; }
            for (int i = 0; i < 90; i++)
            {
                await Task.Delay(20); var h = TrayFlyout(); Native.RECT r;
                if (i == 45) await Task.Run(() => PressChevron()); if (h == IntPtr.Zero || !Native.GetWindowRect(h, out r)) continue;
                int w = r.R - r.L, x = (int)(p.X - w / 2), max = (int)SystemParameters.PrimaryScreenWidth * 4;
                Native.SetWindowPos(h, IntPtr.Zero, Math.Max(0, Math.Min(x, max)), (int)(top - (r.B - r.T) - 8 - (TepsiAcik ? (TepsiSeridi.Boy + 4) * Olcek : 0)), 0, 0, 0x15); // boyut, sira ve odak ayni kalir
                await Task.Delay(250); if (TrayFlyout() != IntPtr.Zero || i > 45) return; i = 44;
            }
        }
        catch (Exception e) { MessageBox.Show(L.T("Gizli simgeler açılamadı: ") + e.Message, "Ördek Dock"); }
    }

    void OpenPanel(UIElement at) { Activate(); menuOpen = true; panel.PlacementTarget = at; panel.HorizontalOffset = at == bar ? bar.ActualWidth / 2 - 151 : -240; panel.IsOpen = true; var t = Post("run/ses-cikisi?value=0"); }

    ImageSource LoadIcon(Item it)
    {
        try
        {
            if (!string.IsNullOrEmpty(it.icon))
            {
                var f = Path.Combine(dir, it.icon);
                if (File.Exists(f)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; }
            }
            var yol = Hedef(it)[0]; var ks = Pencereler.KabukSimgesi(File.Exists(Komut(it)) || yol.StartsWith("shell:") ? Komut(it) : yol); if (ks != null) return ks;
            var info = new Native.SHFILEINFO(); Native.SHGetFileInfo(yol, 0, ref info, (uint)Marshal.SizeOf(info), 0x4000);
            var id = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"); IntPtr list;
            if (Native.SHGetImageList(2, ref id, out list) == 0)
            {
                var h = Native.ImageList_GetIcon(list, info.iIcon, 1);
                if (h != IntPtr.Zero) { var s = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); Native.DestroyIcon(h); return s; }
            }
        }
        catch (Exception) { }
        return null;
    }

    // ---------- ayar dosyasi ----------
    string ConfigPath { get { return Path.Combine(dir, "dock.json"); } }
    void Load()
    {
        try { items = File.Exists(ConfigPath) ? json.Deserialize<List<Item>>(File.ReadAllText(ConfigPath, Encoding.UTF8)) ?? new List<Item>() : Varsayilan(); } // ilk calistirma: hazir birkac simge
        catch (Exception e) { MessageBox.Show(L.T("dock.json okunamadı: ") + e.Message, "Ördek Dock"); Environment.Exit(1); }
        Esle();
    }
    // dock.json yoksa (yeni kurulum): bilgisayarda bulunan tarayicilar
    static List<Item> Varsayilan()
    {
        var l = new List<Item>(); // Dosya Gezgini acikken zaten acik pencere olarak gorunur
        var pf = new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) };
        foreach (var t in new[] { new[] { "Microsoft Edge", @"Microsoft\Edge\Application\msedge.exe" }, new[] { "Google Chrome", @"Google\Chrome\Application\chrome.exe" }, new[] { "Firefox", @"Mozilla Firefox\firefox.exe" } })
            foreach (var k in pf) { var y = Path.Combine(k, t[1]); if (File.Exists(y)) { l.Add(new Item { name = t[0], cmd = y }); break; } }
        return l;
    }
    void Save()
    {
        try
        {
            var tmp = ConfigPath + ".yeni"; File.WriteAllText(tmp, json.Serialize(items).Replace("},{", "},\r\n{"), new UTF8Encoding(false));
            if (File.Exists(ConfigPath)) File.Replace(tmp, ConfigPath, ConfigPath + ".yedek"); else File.Move(tmp, ConfigPath); // ilk kayitta hedef dosya yok
        }
        catch (Exception e) { MessageBox.Show(L.T("Kaydedilemedi: ") + e.Message, "Ördek Dock"); }
        dizilim = null; Esle();
    }

    void Browse()
    {
        Activate(); menuOpen = true;
        var d = new Microsoft.Win32.OpenFileDialog { Title = L.T("Dock'a eklenecek uygulamayı seç"), Filter = L.T("Uygulama ve kısayollar|*.exe;*.lnk;*.url|Tüm dosyalar|*.*"), DereferenceLinks = false, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) };
        var ok = d.ShowDialog() == true; menuOpen = false;
        if (ok) AddFile(d.FileName);
    }

    void AddFile(string path)
    {
        try
        {
            var it = new Item { name = Path.GetFileNameWithoutExtension(path), cmd = path }; var ext = Path.GetExtension(path).ToLowerInvariant(); var target = path;
            if (ext == ".lnk" || ext == ".url")
            {
                // Masaustundeki kisayol silinse de calissin diye kopyasi saklanir
                var keep = Path.Combine(dir, "kisayollar"); Directory.CreateDirectory(keep);
                var copy = Path.Combine(keep, Path.GetFileName(path)); File.Copy(path, copy, true); it.cmd = copy;
                if (ext == ".lnk") { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); target = (string)sh.CreateShortcut(copy).TargetPath; }
            }
            if (target != null && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                var n = Path.GetFileNameWithoutExtension(target).ToLowerInvariant();
                // Ortak calistiricilarda kapatma sunma: baska pencereleri de kapatirdi
                if (!new[] { "chrome", "msedge", "firefox", "explorer", "cmd", "powershell", "wscript", "rundll32", "update" }.Contains(n)) { it.proc = Path.GetFileNameWithoutExtension(target); it.close = "window"; }
            }
            items.Add(it); Save();
        }
        catch (Exception e) { MessageBox.Show(L.T("Eklenemedi: ") + e.Message, "Ördek Dock"); }
    }

    // ---------- menuler ----------
    static void Add(ContextMenu m, string t, bool enabled, Action a) { var i = new MenuItem { Header = t, IsEnabled = enabled, Tag = t.Contains("kapat") || t.Contains("çık") || t.StartsWith("Close") || t.StartsWith("Quit") ? "kapat" : null }; i.Click += delegate { a(); }; m.Items.Add(i); }
    void ShowMenu(ContextMenu m, FrameworkElement hedef = null)
    {
        label.Visibility = Visibility.Hidden; onizleme.Kapan(); Activate(); menuOpen = true; m.PlacementTarget = hedef ?? (FrameworkElement)bar; double fx = hedef != null ? hedef.ActualWidth / 2 : Mouse.GetPosition(bar).X; m.Placement = PlacementMode.Custom; m.CustomPopupPlacementCallback = (b, h, o) => { double k = Olcek; return new[] { new CustomPopupPlacement(new Point(fx * k - b.Width / 2, -b.Height - 8 * k), PopupPrimaryAxis.Horizontal) }; };
        m.Closed += delegate { menuOpen = false; if (!IsMouseOver) Magnify(new Point(-9999, 0)); }; m.IsOpen = true;
    }
    // Acik pencereler menunun basinda adlariyla durur
    void PencereListesi(ContextMenu m, Hucre c)
    {
        foreach (var x in c.P.Take(12)) { var p = x; Add(m, (p.Baslik.Length > 48 ? p.Baslik.Substring(0, 47) + "…" : p.Baslik).Replace("_", "__"), true, delegate { Pencereler.Getir(p.H); }); }
        if (c.P.Count > 0) m.Items.Add(new Separator());
    }
    ContextMenu AcikMenu(Hucre c)
    {
        var m = new ContextMenu(); PencereListesi(m, c); if (c.P.Count == 0) return m; var p = c.P[0];
        Add(m, L.T("Yeni pencere aç"), true, delegate { YeniAc(c); }); Add(m, L.T("Dock'a sabitle"), true, delegate { Sabitle(p); });
        Add(m, c.P.Count > 1 ? L.T("Tüm pencereleri kapat") : L.T("Pencereyi kapat"), true, delegate { foreach (var w in c.P.ToList()) Pencereler.Kapat(w.H); }); return m;
    }
    ContextMenu ItemMenu(Hucre c)
    {
        var it = c.Sabit; var m = new ContextMenu(); int i = items.IndexOf(it); PencereListesi(m, c);
        Add(m, c.P.Count > 0 ? L.T("Yeni pencere aç") : L.T("Aç"), true, delegate { Launch(it); });
        if (c.P.Count > 0) Add(m, c.P.Count > 1 ? L.T("Tüm pencereleri kapat") : L.T("Pencereyi kapat"), true, delegate { foreach (var w in c.P.ToList()) Pencereler.Kapat(w.H); });
        if (it.close == "cmd" || it.close == "kill") Add(m, L.T("Uygulamadan tamamen çık"), IsRunning(it), delegate { CloseApp(it); });
        m.Items.Add(new Separator());
        Add(m, L.T("Sola taşı"), i > 0, delegate { items.RemoveAt(i); items.Insert(i - 1, it); Save(); });
        Add(m, L.T("Sağa taşı"), i < items.Count - 1, delegate { items.RemoveAt(i); items.Insert(i + 1, it); Save(); });
        Add(m, L.T("Dock'tan kaldır"), true, delegate { items.Remove(it); Save(); });
        return m;
    }
    static string StartupLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Ördek Dock.lnk"); } }
    ContextMenu DockMenu()
    {
        var m = new ContextMenu(); Add(m, L.T("Dock ayarları…"), true, delegate { AyarAc(); }); Add(m, L.T("Uygulama ekle…"), true, Browse); Add(m, L.T("Ses ve parlaklık…"), true, delegate { Dispatcher.BeginInvoke(new Action(delegate { OpenPanel(bar); }), DispatcherPriority.Background); }); Add(m, L.T("Masaüstünü göster"), true, MasaustuGoster); Add(m, L.T("Görev Yöneticisi"), true, delegate { try { Process.Start("taskmgr.exe"); } catch (Exception) { } }); m.Items.Add(new Separator());
        var s = new MenuItem { Header = L.T("Bilgisayar açılınca başlat"), IsChecked = OtomatikBaslat }; s.Click += delegate { OtomatikBaslat = !OtomatikBaslat; }; m.Items.Add(s);
        var tb = new MenuItem { Header = L.T("Windows görev çubuğunu gizle"), IsChecked = barHidden }; tb.Click += delegate { CubukGizli = !CubukGizli; }; m.Items.Add(tb);
        m.Items.Add(new Separator()); Add(m, L.T("Dock'u kapat"), true, delegate { Application.Current.Shutdown(); });
        return m;
    }
    // ---------- baslatma / kapatma ----------
    void Launch(Item it)
    {
        try { Process.Start(new ProcessStartInfo { FileName = Komut(it), Arguments = it.args ?? "", WorkingDirectory = Tam(it.cwd), UseShellExecute = true }); }
        catch (Exception e) { MessageBox.Show(it.name + L.T(" açılamadı: ") + e.Message, "Ördek Dock"); }
    }
    bool IsRunning(Item it) { return !string.IsNullOrEmpty(it.proc) && it.proc.Split('|').Any(calisan.Contains); }
    void CloseApp(Item it)
    {
        try
        {
            if (it.close == "cmd") { Process.Start(Tam(it.closeCmd), it.closeArgs ?? ""); return; }
            var ids = new HashSet<uint>();
            foreach (var p in it.proc.Split('|').SelectMany(Process.GetProcessesByName)) { if (it.close == "kill") p.Kill(); else ids.Add((uint)p.Id); p.Dispose(); }
            // Normal kapatma: uygulama kaydetmek isterse sorabilir
            if (it.close == "window") Native.EnumWindows(delegate(IntPtr h, IntPtr l) { uint pid; Native.GetWindowThreadProcessId(h, out pid); if (ids.Contains(pid) && Native.IsWindowVisible(h)) Native.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); return true; }, IntPtr.Zero);
        }
        catch (Exception e) { MessageBox.Show(it.name + L.T(" kapatılamadı: ") + e.Message, "Ördek Dock"); }
    }

    // ---------- kendiliginden gizlenme ----------
    Border seritK; bool seritAcik;
    void Serit(bool ac)
    {
        if (seritK == null || ac == seritAcik) return; seritAcik = ac;
        seritK.BeginAnimation(OpacityProperty, new DoubleAnimation(ac ? 1 : 0, TimeSpan.FromMilliseconds(ac ? 260 : 120)) { BeginTime = TimeSpan.FromMilliseconds(ac ? 180 : 0) });
    }
    void AutoHide()
    {
        if (hwnd == IntPtr.Zero) return; if (TrayFlyout() != IntPtr.Zero) traySeen = DateTime.Now; bool trayOn = (DateTime.Now - traySeen).TotalMilliseconds < 600;
        var src = PresentationSource.FromVisual(this); if (src == null) return;
        double k = src.CompositionTarget.TransformToDevice.M11;
        double sw = SystemParameters.PrimaryScreenWidth * k, sh = SystemParameters.PrimaryScreenHeight * k;
        double half = (bar.ActualWidth / 2 + 10) * k, mid = (Left + Width / 2) * k, bottom = (Top + Height) * k, top = bottom - BarH * k; if (barHidden) Invisible(Tray());
        Native.POINT c; Native.GetCursorPos(out c);
        bool full = false, covered = false; var f = Native.GetForegroundWindow(); Native.RECT r;
        if (f != IntPtr.Zero && f != hwnd && Native.GetWindowRect(f, out r))
        {
            var cls = new StringBuilder(64); Native.GetClassName(f, cls, 64); var n = cls.ToString(); uint pid; Native.GetWindowThreadProcessId(f, out pid);
            if (n != "Progman" && n != "WorkerW" && n != "Shell_TrayWnd" && n != "Windows.UI.Core.CoreWindow" && !n.StartsWith("XamlExplorerHostIslandWindow") && n != "TopLevelWindowForOverflowXamlIsland" && pid != (uint)Process.GetCurrentProcess().Id)
            {
                full = r.L <= 0 && r.T <= 0 && r.R >= sw - 1 && r.B >= sh - 1 && !IsZoomed(f); // buyutulmus pencere oyun/video gibi tam ekran sayilmaz
                bool ustunde = r.L < mid + half && r.R > mid - half && r.T < bottom && r.B > top + 4;
                // gorev cubugu gizliyken pencereler ekranin en altina uzanir: buyutulmus pencere dock'u ortunce dock saklanir, altta cizgi kalir
                covered = ustunde && (!barHidden || IsZoomed(f));
            }
        }
        tamEkran = full; bool inX = c.X > mid - half && c.X < mid + half;
        bool mouse = shown ? inX && c.Y > top - 10 && c.Y <= sh : inX && c.Y >= sh - 3 && c.Y <= sh; // gizliyken: fareyi ekranin en altina gotur
        bool want = menuOpen || trayOn || TepsiAcik || onizleme.IsVisible || (!full && (ayar.otoGizle ? mouse : !covered || mouse));
        Serit(!want && !full); // pencere dock'un ustune gelince: altta ortada ince cizgi (oyun/video tam ekranda hic gorunmez)
        if (want == shown) return;
        shown = want;
        var root = (UIElement)Content; root.IsHitTestVisible = want;
        kokKay.BeginAnimation(TranslateTransform.YProperty, Yay.Yap(want ? 0 : WinH, 400, 35, .8, .4));
        if (want) { Topmost = false; Topmost = true; }
    }

    // ---------- PhoneBox verisi ----------
    async Task<Dictionary<string, object>> Get(string url) { return json.Deserialize<Dictionary<string, object>>(await http.GetStringAsync(url)); }
    async Task Post(string path) { try { using (var r = await http.PostAsync(Api + path, new StringContent(""))) { } } catch (Exception) { } }
    static object Dig(object o, params string[] keys) { foreach (var k in keys) { var d = o as Dictionary<string, object>; if (d == null || !d.TryGetValue(k, out o)) return null; } return o; }
    static double? Num(object o) { if (o == null || o is bool) return null; double v; return double.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : (double?)null; }

    // Islemci sicakligi: surucusuz, Windows'un kendi isi sensoru. Betik zaten calisiyorsa ikincisi kendini kapatir
    void SicaklikBaslat() { try { var v = Path.GetFullPath(Path.Combine(dir, "..", "cpu-sicaklik.vbs")); if (File.Exists(v)) System.Diagnostics.Process.Start(Path.Combine(Environment.SystemDirectory, "wscript.exe"), "\"" + v + "\""); } catch (Exception) { } }

    bool polling;
    async Task Poll()
    {
        if (polling) return; polling = true;
        double? cpu = null, gpu = null;
        try
        {
            var v = AnaSes.Oku(); if (v.HasValue && DateTime.Now > volHold) Set(vol, v.Value, volText);
            var s = await Get(Api + "state"); gpu = Num(Dig(s, "pc", "gpu", "temp")); var p = await Get(Api + "push"); var exp = Num(Dig(p, "items", "cputemp", "expiresAt"));
            if (!exp.HasValue || exp.Value > (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds) cpu = Num(Dig(p, "items", "cputemp", "data"));
            var b = Num(Dig(p, "items", "parlaklik", "data")); if (b.HasValue) { bri.Visibility = Visibility.Visible; briText.Parent.SetValue(VisibilityProperty, Visibility.Visible); } if (b.HasValue && DateTime.Now > briHold) Set(bri, b.Value, briText);
            var o = Num(Dig(p, "items", "sescikisi", "data")); if (o.HasValue) { sesSecimi.Visibility = Visibility.Visible; Mark((int)o.Value); }
        }
        catch (Exception) { }
        temps.Text = "CPU " + (cpu.HasValue ? Math.Round(cpu.Value) + "°" : "–") + "   GPU " + (gpu.HasValue ? Math.Round(gpu.Value) + "°" : "–");
        polling = false;
    }
    void Set(Slider s, double v, TextBlock t) { setting = true; s.Value = v; t.Text = (int)v + "%"; setting = false; }
    void Flush()
    {
        if (volWant >= 0) { AnaSes.Yaz(volWant); volWant = -1; }
        if (briWant >= 0) { var t = Post("run/parlaklik?value=" + briWant); briWant = -1; }
    }

    async Task Weather()
    {
        try
        {
            var w = await Get("https://api.open-meteo.com/v1/forecast?latitude=" + ayar.enlem.ToString(CultureInfo.InvariantCulture) + "&longitude=" + ayar.boylam.ToString(CultureInfo.InvariantCulture) + "&current=temperature_2m,weather_code,is_day");
            var t = Num(Dig(w, "current", "temperature_2m")); var c = Num(Dig(w, "current", "weather_code")); var d = Num(Dig(w, "current", "is_day"));
            if (t.HasValue && c.HasValue) { weather.Text = ayar.sehir + " · " + Sky((int)c.Value, d != 0) + " " + Math.Round(t.Value) + "°"; SizeBar(); HavaKod = (int)c.Value; HavaDerece = (int)Math.Round(t.Value); HavaGunduz = d != 0; if (ada != null) { ada.Yaz(); ada.Boyutla(false); } }
        }
        catch (Exception) { }
    }
    static string Sky(int c, bool day)
    {
        if (c == 0) return day ? L.T("Güneşli") : L.T("Açık hava"); if (c <= 2) return L.T("Parçalı bulutlu"); if (c == 3) return L.T("Bulutlu"); if (c == 45 || c == 48) return L.T("Sisli");
        if (c >= 51 && c <= 57) return L.T("Çiseleyen yağmur"); if (c >= 61 && c <= 67) return L.T("Yağmurlu"); if ((c >= 71 && c <= 77) || c == 85 || c == 86) return L.T("Karlı"); if (c >= 80 && c <= 82) return L.T("Sağanak"); if (c >= 95) return L.T("Fırtınalı"); return "";
    }

    // ---------- deneme resmi ----------
    void Shot(string file)
    {
        var v = new DrawingVisual(); using (var dc = v.RenderOpen()) { dc.DrawRectangle(B("#35506B"), null, new Rect(0, 0, Width, Height)); dc.DrawRectangle(new VisualBrush((Visual)Content) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, Width, Height) }, null, new Rect(0, 0, Width, Height)); }
        var r = new RenderTargetBitmap((int)Width, (int)Height, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(file)) e.Save(s);
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] a)
    {
        if (a.Length == 2 && a[0] == "--bekci")
        {
            // Dock cokerse ya da Gorev Yoneticisi'nden kapatilirsa gorev cubugunu geri getirir
            try { Process.GetProcessById(int.Parse(a[1])).WaitForExit(); } catch (ArgumentException) { }
            Thread.Sleep(800); if (Process.GetProcessesByName("OrdekDock").Length <= 1) { DockWindow.RestoreTaskbar(); WindowsBari.GeriGetir(); } return;
        }
        bool adaTest = a.Length == 2 && a[0] == "--test-ada", test = adaTest || (a.Length == 2 && a[0] == "--test"), first;
        using (var m = new Mutex(true, test ? "OrdekDockTest" : "OrdekDock", out first))
        {
            if (!first) return;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }; MenuTema.Yukle(); var w = new DockWindow(test);
            if (test) w.Loaded += delegate { w.Dene(a[1], adaTest); };
            app.Run(w);
        }
    }
}

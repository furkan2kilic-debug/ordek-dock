// Acik pencereler: listeleme, dock simgeleriyle eslestirme, one getirme, canli onizleme
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path = System.IO.Path;

class Pencere
{
    public IntPtr H; public uint Pid; public string Yol = "", Ad = "", Aumid = "", Sinif = "", Baslik = ""; public DateTime Ilk = DateTime.Now, Son;
    public bool Terminal { get { return Sinif == "CASCADIA_HOSTING_WINDOW_CLASS" || Sinif == "ConsoleWindowClass"; } }
    // "Chrome.www.youtube.com_/" -> www.youtube.com
    public string WebUygulamasi { get { int i = Aumid.IndexOf('.'), j = Aumid.IndexOf("_/"); return i > 0 && j > i ? Aumid.Substring(i + 1, j - i - 1) : null; } }
    public string Anahtar { get { return Ad == "ApplicationFrameHost" ? Aumid : WebUygulamasi != null ? Yol.ToLowerInvariant() + "|" + WebUygulamasi : Yol != "" ? Yol.ToLowerInvariant() : Sinif; } }
}

static class Pencereler
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool alt);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(IntPtr hedef, IntPtr kaynak, out IntPtr t);
    [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(IntPtr t);
    [DllImport("dwmapi.dll")] public static extern int DwmQueryThumbnailSourceSize(IntPtr t, out Boy b);
    [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(IntPtr t, ref Kucuk p);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref int n);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [StructLayout(LayoutKind.Sequential)] public struct Boy { public int X, Y; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct Kucuk { public int Bayrak; public Native.RECT Hedef, Kaynak; public byte Opak; public int Gorunur, Istemci; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct PKey { public Guid G; public uint Id; }
    [StructLayout(LayoutKind.Sequential)] public struct PVar { public ushort Vt, A, B, C; public IntPtr P, Q; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore { [PreserveSig] int GetCount(out uint c); [PreserveSig] int GetAt(uint i, out PKey k); [PreserveSig] int GetValue(ref PKey k, out PVar v); }
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
    [DllImport("ole32.dll")] public static extern int PropVariantClear(ref PVar v);
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IResim { [PreserveSig] int GetImage(Boy b, int f, out IntPtr bmp); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr c, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IResim r);

    static readonly Dictionary<IntPtr, Pencere> bilinen = new Dictionary<IntPtr, Pencere>();

    static string Aumid(IntPtr h)
    {
        var g = new Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"); IPropertyStore s; if (SHGetPropertyStoreForWindow(h, ref g, out s) != 0 || s == null) return "";
        try { var k = new PKey { G = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 }; PVar v; if (s.GetValue(ref k, out v) != 0) return ""; var r = v.Vt == 31 ? Marshal.PtrToStringUni(v.P) : ""; PropVariantClear(ref v); return r ?? ""; }
        finally { Marshal.ReleaseComObject(s); }
    }

    static string ProgramYolu(uint pid)
    {
        var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return ""; // yonetici olarak calisanlarda da izin verilir
        try { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : ""; } finally { CloseHandle(p); }
    }

    // Windows gorev cubugunun gosterdigi pencerelerle ayni kural
    public static List<Pencere> Listele()
    {
        var l = new List<Pencere>(); var simdi = DateTime.Now;
        Native.EnumWindows(delegate(IntPtr h, IntPtr x)
        {
            if (!Native.IsWindowVisible(h)) return true;
            int ex = Native.GetWindowLong(h, -20); bool app = (ex & 0x40000) != 0;
            if ((ex & 0x80) != 0 || (!app && ((ex & 0x08000000) != 0 || GetWindow(h, 4) != IntPtr.Zero))) return true;
            int gizli; if (DwmGetWindowAttribute(h, 14, out gizli, 4) == 0 && gizli != 0) return true;
            var t = new StringBuilder(300); GetWindowText(h, t, 300); if (t.Length == 0) return true;
            uint pid; Native.GetWindowThreadProcessId(h, out pid); Pencere p;
            if (!bilinen.TryGetValue(h, out p) || p.Pid != pid)
            {
                var c = new StringBuilder(128); Native.GetClassName(h, c, 128); if (c.ToString() == "Progman" || c.ToString() == "WorkerW") return true;
                p = new Pencere { H = h, Pid = pid, Sinif = c.ToString(), Yol = ProgramYolu(pid) }; p.Ad = Path.GetFileNameWithoutExtension(p.Yol); bilinen[h] = p;
            }
            // Kimlik pencere acildiktan biraz sonra yazilabiliyor
            if (p.Son == DateTime.MinValue || ((simdi - p.Ilk).TotalSeconds < 15 && (simdi - p.Son).TotalSeconds > 1)) { p.Aumid = Aumid(h); p.Son = simdi; }
            p.Baslik = t.ToString(); l.Add(p); return true;
        }, IntPtr.Zero);
        foreach (var h in bilinen.Keys.Where(k => !IsWindow(k)).ToList()) bilinen.Remove(h);
        return l;
    }

    public static IntPtr Ondeki() { var f = Native.GetForegroundWindow(); return f == IntPtr.Zero ? f : GetAncestor(f, 3); }
    public static void Getir(IntPtr h)
    {
        if (Native.IsIconic(h)) ShowWindowAsync(h, 9);
        Native.SetForegroundWindow(h); if (Native.GetForegroundWindow() != h) SwitchToThisWindow(h, true);
    }
    public static void Kucult(IntPtr h) { ShowWindowAsync(h, 6); }
    public static void Kapat(IntPtr h) { Native.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }

    public static ImageSource KabukSimgesi(string yol)
    {
        var id = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); IResim r; IntPtr b;
        if (SHCreateItemFromParsingName(yol, IntPtr.Zero, ref id, out r) != 0 || r == null) return null;
        try { if (r.GetImage(new Boy { X = 64, Y = 64 }, 4, out b) != 0) return null; try { var s = Imaging.CreateBitmapSourceFromHBitmap(b, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } finally { DeleteObject(b); } }
        finally { Marshal.ReleaseComObject(r); }
    }
    static ImageSource PencereSimgesi(IntPtr h)
    {
        IntPtr i; SendMessageTimeout(h, 0x7F, (IntPtr)1, IntPtr.Zero, 2, 150, out i); if (i == IntPtr.Zero) i = GetClassLongPtr(h, -14); if (i == IntPtr.Zero) return null;
        var s = Imaging.CreateBitmapSourceFromHIcon(i, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s;
    }
    public static ImageSource Simge(Pencere p)
    {
        try
        {
            ImageSource s = null;
            if (p.Ad == "ApplicationFrameHost") s = KabukSimgesi("shell:AppsFolder\\" + p.Aumid); else if (p.WebUygulamasi != null) s = PencereSimgesi(p.H); else if (p.Yol != "") s = KabukSimgesi(p.Yol);
            return s ?? PencereSimgesi(p.H);
        }
        catch (Exception) { return null; }
    }
}

class Hucre { public Item Sabit; public string Anahtar, Ad, Kimlik; public FrameworkElement Gorsel; public Grid Kutu; public Border Nokta, Uyari; public Action Is; public ScaleTransform Olc, Pop; public TranslateTransform Kay, Yer; public int Durum; public double Hedef; public List<Pencere> P = new List<Pencere>(); }

// Simgenin ustunde acilan canli kucuk resimler
class Onizleme : Window
{
    const double KW = 208, KH = 152; readonly DockWindow dock; readonly List<IntPtr> resimler = new List<IntPtr>(); IntPtr h; string imza = "";
    public Hucre Kimin; public List<Button> Kapatlar = new List<Button>(); public List<Border> Kartlar = new List<Border>();
    public Onizleme(DockWindow d)
    {
        dock = d; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Title = L.T("Önizleme"); FontFamily = new FontFamily("Segoe UI"); SizeToContent = SizeToContent.Manual; UseLayoutRounding = true;
        SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x08000000); int v = 2; Pencereler.DwmSetWindowAttribute(h, 33, ref v, 4); };
    }
    public void Goster(Hucre c)
    {
        var yeni = string.Join(",", c.P.Select(x => x.H + x.Baslik)); if (IsVisible && Kimin == c && imza == yeni) return; imza = yeni; Kimin = c;
        Temizle(); Kapatlar.Clear(); Kartlar.Clear(); var zemin = dock.DuzRenk(); Background = zemin;
        int sut = Math.Min(c.P.Count, Math.Max(1, (int)((SystemParameters.PrimaryScreenWidth - 40) / KW))), sat = (c.P.Count + sut - 1) / sut; var g = new UniformGrid { Columns = sut, Rows = sat, Margin = new Thickness(4) };
        foreach (var p in c.P)
        {
            var pp = p; var dp = new DockPanel { Height = 26, LastChildFill = true, VerticalAlignment = VerticalAlignment.Top }; var x = DockWindow.Flat("", 9); x.FontFamily = new FontFamily("Segoe MDL2 Assets"); x.Foreground = dock.Yazi(255); x.Width = 24; x.Height = 22; x.Margin = new Thickness(4, 0, 0, 0); DockPanel.SetDock(x, Dock.Right);
            x.Click += delegate(object s, RoutedEventArgs e) { Pencereler.Kapat(pp.H); e.Handled = true; }; dp.Children.Add(x); Kapatlar.Add(x);
            dp.Children.Add(new TextBlock { Text = p.Baslik, FontSize = 12, Foreground = dock.Yazi(255), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
            var k = new Border { Background = dock.Yazi(14), CornerRadius = new CornerRadius(8), Margin = new Thickness(4), Padding = new Thickness(8, 5, 5, 5), Child = dp, Cursor = Cursors.Hand }; Kartlar.Add(k);
            k.MouseEnter += delegate { k.Background = dock.Yazi(45); }; k.MouseLeave += delegate { k.Background = dock.Yazi(14); };
            k.MouseLeftButtonUp += delegate { Pencereler.Getir(pp.H); Kapan(); }; g.Children.Add(k);
        }
        Content = g; Width = sut * KW + 8; Height = sat * KH + 8;
        var n = dock.HucreUstu(c); Left = Math.Max(8, Math.Min(n.X - Width / 2, SystemParameters.PrimaryScreenWidth - Width - 8)); Top = n.Y - Height - 12;
        if (!IsVisible) Show(); UpdateLayout(); double o = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
        for (int i = 0; i < c.P.Count; i++)
        {
            IntPtr t; if (Pencereler.DwmRegisterThumbnail(h, c.P[i].H, out t) != 0) continue; resimler.Add(t); Pencereler.Boy b; Pencereler.DwmQueryThumbnailSourceSize(t, out b); if (b.X < 1 || b.Y < 1) continue;
            double ax = 4 + (i % sut) * KW + 10, ay = 4 + (i / sut) * KH + 36, aw = KW - 20, ah = KH - 46, s = Math.Min(aw / b.X, ah / b.Y), w = b.X * s, y = b.Y * s; ax += (aw - w) / 2; ay += (ah - y) / 2;
            var pr = new Pencereler.Kucuk { Bayrak = 1 | 4 | 8, Opak = 255, Gorunur = 1, Hedef = new Native.RECT { L = (int)(ax * o), T = (int)(ay * o), R = (int)((ax + w) * o), B = (int)((ay + y) * o) } }; Pencereler.DwmUpdateThumbnailProperties(t, ref pr);
        }
    }
    void Temizle() { foreach (var t in resimler) Pencereler.DwmUnregisterThumbnail(t); resimler.Clear(); }
    public void Kapan() { if (!IsVisible) return; Temizle(); imza = ""; Kimin = null; Hide(); }
}

partial class DockWindow
{
    readonly List<Hucre> hucreler = new List<Hucre>(); readonly List<string> sira = new List<string>(); readonly HashSet<IntPtr> claudeler = new HashSet<IntPtr>(), isteyen = new HashSet<IntPtr>();
    readonly Dictionary<string, ImageSource> simgeBellegi = new Dictionary<string, ImageSource>(); readonly Dictionary<string, string[]> hedefler = new Dictionary<string, string[]>();
    List<Pencere> acik = new List<Pencere>(); HashSet<string> calisan = new HashSet<string>(StringComparer.OrdinalIgnoreCase); DateTime calisanZamani; bool taraniyor, yineTara; string dizilim; uint kabukMesaji;
    Onizleme onizleme; Hucre uzerinde; DateTime uzerindeZaman, disarida = DateTime.Now;

    void PencereleriBaslat()
    {
        Pencereler.RegisterShellHookWindow(hwnd); kabukMesaji = Native.RegisterWindowMessage("SHELLHOOK"); onizleme = new Onizleme(this);
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += delegate { var x = Tara(); }; t.Start(); var ilk = Tara();
        var o = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; o.Tick += delegate { OnizlemeDenetle(); }; o.Start();
    }
    // Windows pencere acildi / kapandi / one geldi / dikkat istiyor diye haber verir
    void KabukHaberi(int kod, IntPtr h) { if (kod == 12) { int tus = (int)((h.ToInt64() >> 16) & 0xFFF); if (tus >= 8 && tus <= 10) Dispatcher.BeginInvoke(new Action(SesTusu)); } if (kod == 0x8006) isteyen.Add(h); if (kod == 1 || kod == 2 || kod == 4 || kod == 0x8004 || kod == 0x8006) { var x = Tara(); } }

    async Task Tara()
    {
        if (taraniyor) { yineTara = true; return; } taraniyor = true;
        try
        {
            do
            {
                yineTara = false; bool surec = (DateTime.Now - calisanZamani).TotalSeconds > 3; HashSet<string> c = null;
                var l = await Task.Run(delegate { if (surec) { c = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var p in Process.GetProcesses()) { c.Add(p.ProcessName); p.Dispose(); } } return Pencereler.Listele(); });
                if (c != null) { calisan = c; calisanZamani = DateTime.Now; } acik = l; Esle();
            } while (yineTara);
        }
        catch (Exception e) { try { File.WriteAllText(Path.Combine(dir, "hata.txt"), DateTime.Now + " " + e); } catch (IOException) { } }
        taraniyor = false;
    }

    // ---------- pencere hangi simgeye ait ----------
    static string Tam(string s) { return Environment.ExpandEnvironmentVariables(s ?? ""); }
    string Komut(Item it) { var c = Tam(it.cmd); if (c.StartsWith("..") || c.StartsWith("kisayollar")) c = Path.GetFullPath(Path.Combine(dir, c)); return c; }
    string[] Hedef(Item it) // program yolu + parametreler (kisayolsa icindeki)
    {
        string[] r; var c = Komut(it); if (hedefler.TryGetValue(c + it.args, out r)) return r; r = new[] { c, it.args ?? "" };
        if (c.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(c)) try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = sh.CreateShortcut(c); r = new[] { (string)k.TargetPath, (string)k.Arguments }; } catch (Exception) { }
        hedefler[c + it.args] = r; return r;
    }
    bool ClaudePenceresi(Pencere p)
    {
        if (!p.Terminal) return false; var b = p.Baslik.TrimStart();
        if (b.IndexOf("claude", StringComparison.OrdinalIgnoreCase) >= 0 || (b.Length > 0 && (b[0] == '✳' || (b[0] >= '⠀' && b[0] <= '⣿')))) { claudeler.Add(p.H); return true; }
        if (b.EndsWith("cmd.exe", StringComparison.OrdinalIgnoreCase) || b.EndsWith("powershell.exe", StringComparison.OrdinalIgnoreCase) || b == "Komut İstemi" || b == "Command Prompt" || b == "Windows PowerShell") claudeler.Remove(p.H); // claude kapandi, duz terminal kaldi
        return claudeler.Contains(p.H);
    }
    bool Uyar(Item it, Pencere p)
    {
        var h = Hedef(it); int a = h[1].IndexOf("--app=", StringComparison.OrdinalIgnoreCase);
        if (a >= 0) { Uri u; var s = h[1].Substring(a + 6).Trim('"').Split(' ')[0].Trim('"'); return p.WebUygulamasi != null && Uri.TryCreate(s, UriKind.Absolute, out u) && string.Equals(u.Host, p.WebUygulamasi, StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFileName(h[0]), Path.GetFileName(p.Yol), StringComparison.OrdinalIgnoreCase); }
        if (h[1].IndexOf("claude.cmd", StringComparison.OrdinalIgnoreCase) >= 0) return ClaudePenceresi(p);
        if (p.WebUygulamasi != null) return false;
        if (!string.IsNullOrEmpty(it.proc)) return it.proc.Split('|').Contains(p.Ad, StringComparer.OrdinalIgnoreCase);
        if (h[0].StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase)) return string.Equals(h[0].Substring(17), p.Aumid, StringComparison.OrdinalIgnoreCase);
        return h[1].Trim() == "" && string.Equals(h[0], p.Yol, StringComparison.OrdinalIgnoreCase);
    }

    Dictionary<Item, List<Pencere>> sabitler = new Dictionary<Item, List<Pencere>>(); Dictionary<string, List<Pencere>> digerleri = new Dictionary<string, List<Pencere>>();
    void Esle()
    {
        sabitler = items.ToDictionary(i => i, i => new List<Pencere>()); digerleri = new Dictionary<string, List<Pencere>>(); claudeler.RemoveWhere(h => !Pencereler.IsWindow(h));
        foreach (var p in acik.OrderBy(x => x.Ilk).ThenBy(x => x.H.ToInt64()))
        {
            var it = items.FirstOrDefault(i => Uyar(i, p)); if (it != null) { sabitler[it].Add(p); continue; }
            List<Pencere> l; if (!digerleri.TryGetValue(p.Anahtar, out l)) digerleri[p.Anahtar] = l = new List<Pencere>(); l.Add(p); if (!sira.Contains(p.Anahtar)) sira.Add(p.Anahtar);
        }
        sira.RemoveAll(k => !digerleri.ContainsKey(k)); var d = ayar.aciklar ? string.Join("\n", sira) : "";
        if (d != dizilim && surukle == null) { dizilim = d; Render(); } else Isaretle();
    }

    void Isaretle()
    {
        var on = Pencereler.Ondeki(); isteyen.Remove(on);
        foreach (var c in hucreler)
        {
            if (c.Nokta == null) continue; List<Pencere> l = null; if (c.Sabit != null) sabitler.TryGetValue(c.Sabit, out l); else if (c.Anahtar != null) digerleri.TryGetValue(c.Anahtar, out l); c.P = l ?? new List<Pencere>();
            c.Nokta.Width = c.P.Count > 1 ? 20 : 14; c.Nokta.Opacity = c.P.Count > 0 ? 1 : 0; c.Uyari.Visibility = c.P.Any(p => isteyen.Contains(p.H)) ? Visibility.Visible : Visibility.Collapsed;
        }
        if (onizleme != null && onizleme.IsVisible && onizleme.Kimin != null) { if (onizleme.Kimin.P.Count == 0 || !hucreler.Contains(onizleme.Kimin)) onizleme.Kapan(); else onizleme.Goster(onizleme.Kimin); }
    }

    static string UygulamaAdi(Pencere p)
    {
        switch (p.Ad.ToLowerInvariant()) { case "windowsterminal": return "Terminal"; case "cmd": return L.T("Komut İstemi"); case "powershell": case "pwsh": return "PowerShell"; case "explorer": return L.T("Dosya Gezgini"); case "notepad": return L.T("Not Defteri"); }
        if (p.Ad == "ApplicationFrameHost" || p.WebUygulamasi != null) return p.Baslik;
        try { var d = FileVersionInfo.GetVersionInfo(p.Yol).FileDescription; if (!string.IsNullOrWhiteSpace(d)) return d.Trim(); } catch (Exception) { }
        return p.Ad == "" ? p.Baslik : p.Ad;
    }
    ImageSource AcikSimgesi(Pencere p) { ImageSource s; if (!simgeBellegi.TryGetValue(p.Anahtar, out s) || s == null) simgeBellegi[p.Anahtar] = s = Pencereler.Simge(p); return s; }
    static Item ItemYap(Pencere p)
    {
        var it = new Item { name = UygulamaAdi(p), cmd = p.Yol };
        if (p.Ad == "ApplicationFrameHost") it.cmd = "shell:AppsFolder\\" + p.Aumid; else if (p.WebUygulamasi != null) it.args = "--app=https://" + p.WebUygulamasi; else if (p.Ad == "WindowsTerminal") { it.cmd = "wt.exe"; it.proc = p.Ad; } else if (p.Aumid.Contains("!") && p.Yol.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) > 0) { it.cmd = "shell:AppsFolder\\" + p.Aumid; it.proc = p.Ad; }
        else if (p.Ad != "chrome" && p.Ad != "msedge" && p.Ad != "explorer") { it.proc = p.Ad; }
        return it;
    }
    void Sabitle(Pencere p)
    {
        var it = ItemYap(p); var s = AcikSimgesi(p) as BitmapSource;
        if (s != null) { var ad = "simgeler\\acik-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".png"; Directory.CreateDirectory(Path.Combine(dir, "simgeler")); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(s)); using (var f = File.Create(Path.Combine(dir, ad))) e.Save(f); it.icon = ad; }
        items.Add(it); Save(); Esle();
    }

    // ---------- tiklama ----------
    void Tikla(Hucre c)
    {
        onizlemeBekle = DateTime.Now.AddMilliseconds(900);
        if (c.P.Count == 0) { if (c.Sabit != null) Launch(c.Sabit); return; }
        if (c.P.Count > 1) { if (onizleme.IsVisible && onizleme.Kimin == c && onizlemeTikla) { onizlemeTikla = false; onizleme.Kapan(); } else { onizlemeTikla = true; disarida = DateTime.Now; label.Visibility = Visibility.Hidden; onizleme.Goster(c); } return; }
        onizleme.Kapan(); var h = c.P[0].H; if (Pencereler.Ondeki() == h && !Native.IsIconic(h)) Pencereler.Kucult(h); else Pencereler.Getir(h); var t = Tara();
    }
    void YeniAc(Hucre c) { if (c.Sabit != null) Launch(c.Sabit); else if (c.P.Count > 0) Launch(ItemYap(c.P[0])); }

    bool onizlemeTikla; DateTime onizlemeBekle;
    void OnizlemeDenetle()
    {
        Native.POINT m; Native.GetCursorPos(out m);
        if (onizleme.IsVisible)
        {
            double k = PresentationSource.FromVisual(onizleme).CompositionTarget.TransformToDevice.M11; bool ic = m.X >= onizleme.Left * k - 6 && m.X <= (onizleme.Left + onizleme.Width) * k + 6 && m.Y >= onizleme.Top * k - 6 && m.Y <= (onizleme.Top + onizleme.Height + 16) * k;
            if (ic || uzerinde == onizleme.Kimin || testMode) disarida = DateTime.Now; else if ((DateTime.Now - disarida).TotalMilliseconds > 350) { onizlemeTikla = false; onizleme.Kapan(); }
        }
        if (uzerinde == null || menuOpen || !ayar.onizleme || uzerinde.P.Count == 0 || DateTime.Now < onizlemeBekle || (DateTime.Now - uzerindeZaman).TotalMilliseconds < 450) return;
        if (onizleme.Kimin != uzerinde) { onizlemeTikla = false; label.Visibility = Visibility.Hidden; onizleme.Goster(uzerinde); }
    }
    public Point HucreUstu(Hucre c) { return new Point(Left + Merkez(c), Top + Height - BarH); }

    public static void MasaustuGoster()
    {
        try { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); s.ToggleDesktop(); } catch (Exception) { Keys(0x5B, 0x44); }
    }
}

// Ana ses duzeyi: dogrudan Windows'tan (PhoneBox gerekmez)
static class AnaSes
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Sayici { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISayici { [PreserveSig] int Hepsi(int f, int s, out IListe c); [PreserveSig] int Varsayilan(int f, int r, out IAygit d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IListe { [PreserveSig] int Sayi(out int n); [PreserveSig] int Oge(int i, out IAygit d); }
    // Windows'un varsayilan cihaz secimi (Ses ayarlarinin kullandigi arayuz)
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Politika { }
    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolitika
    {
        [PreserveSig] int A(); [PreserveSig] int B(); [PreserveSig] int C(); [PreserveSig] int D(); [PreserveSig] int E(); [PreserveSig] int F(); [PreserveSig] int G(); [PreserveSig] int H(); [PreserveSig] int I(); [PreserveSig] int J();
        [PreserveSig] int VarsayilanYap([MarshalAs(UnmanagedType.LPWStr)] string id, int rol);
    }

    // Bicim: 1 hoparlor, 3 kulaklik, 5 mikrofonlu kulaklik (PKEY_AudioEndpoint_FormFactor)
    public class Aygit { public string Id, Tur = "", Ad = ""; public bool Varsayilan; public int Bicim = -1; public bool Kulaklik { get { if (Bicim == 3 || Bicim == 5) return true; var s = (Tur + " " + Ad).ToLowerInvariant(); return s.Contains("kulak") || s.Contains("head") || s.Contains("earphone") || s.Contains("buds") || s.Contains("airpods"); } } }
    static int Sayi(Pencereler.IPropertyStore p, string g, uint id)
    {
        var k = new Pencereler.PKey { G = new Guid(g), Id = id }; Pencereler.PVar v; if (p.GetValue(ref k, out v) != 0) return -1;
        int r = v.Vt == 19 ? (int)(v.P.ToInt64() & 0xFFFFFFFF) : -1; Pencereler.PropVariantClear(ref v); return r;
    }
    static string Ozellik(Pencereler.IPropertyStore p, string g, uint id)
    {
        var k = new Pencereler.PKey { G = new Guid(g), Id = id }; Pencereler.PVar v; if (p.GetValue(ref k, out v) != 0) return "";
        var s = v.Vt == 31 ? Marshal.PtrToStringUni(v.P) : ""; Pencereler.PropVariantClear(ref v); return s ?? "";
    }
    // Bagli (etkin) ses cikislari
    public static System.Collections.Generic.List<Aygit> Cikislar()
    {
        var l = new System.Collections.Generic.List<Aygit>();
        try
        {
            var say = (ISayici)new Sayici(); string vid = null; IAygit va; if (say.Varsayilan(0, 1, out va) == 0 && va != null) va.Kimlik(out vid);
            IListe liste; if (say.Hepsi(0, 1, out liste) != 0 || liste == null) return l; int n; liste.Sayi(out n);
            for (int i = 0; i < n; i++)
            {
                IAygit a; if (liste.Oge(i, out a) != 0 || a == null) continue; var x = new Aygit(); if (a.Kimlik(out x.Id) != 0) continue;
                Pencereler.IPropertyStore p; if (a.Ozellik(0, out p) == 0)
                {
                    x.Tur = Ozellik(p, "a45c254e-df1c-4efd-8020-67d146a850e0", 2);           // Hoparlor, Kulaklik...
                    x.Ad = Ozellik(p, "026e516e-b814-414b-83cd-856d6fef4822", 2);            // cihazin adi (Realtek, H2033 Pro...)
                    if (x.Ad.Length == 0) x.Ad = Ozellik(p, "a45c254e-df1c-4efd-8020-67d146a850e0", 14);
                    x.Bicim = Sayi(p, "1da5d803-d492-4edd-8c23-e0c0ffee7f0e", 0);
                }
                x.Varsayilan = x.Id == vid; l.Add(x);
            }
        }
        catch (Exception) { }
        return l;
    }
    // Uc rolde de (konsol, multimedya, iletisim) varsayilan yapar
    public static bool VarsayilanYap(string id)
    {
        try { var p = (IPolitika)new Politika(); bool ok = true; for (int r = 0; r < 3; r++) ok &= p.VarsayilanYap(id, r) == 0; return ok; }
        catch (Exception) { return false; }
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAygit { [PreserveSig] int Ac(ref Guid id, int c, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int Ozellik(int m, [MarshalAs(UnmanagedType.Interface)] out Pencereler.IPropertyStore s); [PreserveSig] int Kimlik([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDuzey { [PreserveSig] int A(IntPtr p); [PreserveSig] int B(IntPtr p); [PreserveSig] int C(out int n); [PreserveSig] int D(float f, ref Guid g); [PreserveSig] int Yaz(float f, ref Guid g); [PreserveSig] int E(out float f); [PreserveSig] int Oku(out float f); [PreserveSig] int F(uint k, float f, ref Guid g); [PreserveSig] int G(uint k, float f, ref Guid g); [PreserveSig] int H(uint k, out float f); [PreserveSig] int I(uint k, out float f); [PreserveSig] int SessizYaz(int s, ref Guid g); [PreserveSig] int Sessiz(out int s); }
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IOlcer { [PreserveSig] int Tepe(out float f); }

    public class Cikis
    {
        public string Id, Ad = ""; internal object D, O;
        public bool Oku(out int v, out bool m) { float f; int s; v = 0; m = false; if (((IDuzey)D).Oku(out f) != 0 || ((IDuzey)D).Sessiz(out s) != 0) return false; v = (int)Math.Round(f * 100); m = s != 0; return true; }
        public float Tepe() { float f; return O != null && ((IOlcer)O).Tepe(out f) == 0 ? f : 0; }
    }
    // Varsayilan ses cikisi; yoksa null
    public static Cikis Bul()
    {
        IAygit a; if (((ISayici)new Sayici()).Varsayilan(0, 1, out a) != 0 || a == null) return null; var c = new Cikis(); if (a.Kimlik(out c.Id) != 0) return null;
        var g = typeof(IDuzey).GUID; if (a.Ac(ref g, 23, IntPtr.Zero, out c.D) != 0) return null; g = typeof(IOlcer).GUID; if (a.Ac(ref g, 23, IntPtr.Zero, out c.O) != 0) c.O = null;
        Pencereler.IPropertyStore p; if (a.Ozellik(0, out p) == 0) { var k = new Pencereler.PKey { G = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Id = 14 }; Pencereler.PVar v; if (p.GetValue(ref k, out v) == 0) { if (v.Vt == 31) c.Ad = Marshal.PtrToStringUni(v.P); Pencereler.PropVariantClear(ref v); } }
        return c;
    }
    static IDuzey Al()
    {
        IAygit d; if (((ISayici)new Sayici()).Varsayilan(0, 1, out d) != 0) return null; var g = typeof(IDuzey).GUID; object o; return d.Ac(ref g, 23, IntPtr.Zero, out o) == 0 ? (IDuzey)o : null;
    }
    public static double? Oku() { try { var v = Al(); float f; return v != null && v.Oku(out f) == 0 ? Math.Round(f * 100) : (double?)null; } catch (Exception) { return null; } }
    public static void Yaz(int y) { try { var v = Al(); var g = Guid.Empty; if (v != null) v.Yaz(Math.Max(0, Math.Min(100, y)) / 100f, ref g); } catch (Exception) { } }
}

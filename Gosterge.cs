// Sagda beliren ses / parlaklik bari, ses ve parlaklik izleyicileri, Windows'un kendi barini gizleme
using System;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Path = System.IO.Path;

class Gosterge : Window
{
    const double CubukH = 138; readonly DockWindow d; readonly Border kutu, isik, yol, dolu; readonly StackPanel icerik; readonly TextBlock simge, yazi; readonly TranslateTransform kay = new TranslateTransform(24, 0); readonly DispatcherTimer sure; bool acik;
    public bool Acik { get { return acik; } } public string Yazi { get { return yazi.Text; } } public FrameworkElement Kutu { get { return kutu; } }

    public Gosterge(DockWindow dock)
    {
        d = dock; Title = "Ördek Dock Göstergesi"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false;
        FontFamily = new FontFamily("Segoe UI"); UseLayoutRounding = true; Width = 80; Height = 240;
        yazi = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 10) };
        simge = new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 13) };
        dolu = new Border { VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(4), Height = 0 }; yol = new Border { Width = 8, Height = CubukH, CornerRadius = new CornerRadius(4), Child = dolu };
        var s = icerik = new StackPanel(); isik = new Border { Background = Yuzey.Isik, Child = s }; s.Children.Add(yazi); s.Children.Add(yol); s.Children.Add(simge);
        kutu = new Border { Width = 50, Child = isik, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransform = kay, Opacity = 0 }; Content = kutu;
        SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x20 | 0x08000000); }; // tiklama alttaki pencereye gecer
        sure = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1700) }; sure.Tick += delegate { sure.Stop(); Kapan(); };
    }

    public void Goster(bool parlaklik, int deger, bool sessiz)
    {
        var a = d.ayar; kutu.Background = d.Zemin(a.opaklik); kutu.BorderBrush = d.Yazi(a.yazi == "siyah" ? (byte)36 : (byte)56); icerik.Effect = DockWindow.Golge(a); kutu.BorderThickness = new Thickness(a.kenarlik ? 1 : 0); kutu.CornerRadius = new CornerRadius(Math.Min(a.kose, 25)); isik.CornerRadius = new CornerRadius(Math.Max(0, Math.Min(a.kose, 25) - 1));
        yol.Background = d.Yazi(46); dolu.Background = sessiz ? d.Yazi(110) : DockWindow.B(a.vurgu); yazi.Foreground = simge.Foreground = d.Yazi(255);
        yazi.Text = deger.ToString(); simge.Text = parlaklik ? "\uE706" : sessiz || deger == 0 ? "\uE74F" : deger < 34 ? "\uE993" : deger < 67 ? "\uE994" : "\uE995";
        double h = CubukH * Math.Max(0, Math.Min(100, deger)) / 100; if (acik) Oynat(dolu, HeightProperty, h, 110); else { dolu.BeginAnimation(HeightProperty, null); dolu.Height = h; }
        if (!acik)
        {
            acik = true; Left = SystemParameters.PrimaryScreenWidth - Width - 4; Top = (SystemParameters.PrimaryScreenHeight - Height) / 2; if (!IsVisible) Show(); Topmost = false; Topmost = true;
            Oynat(kutu, OpacityProperty, 1, 130); kay.BeginAnimation(TranslateTransform.XProperty, Anim(0, 190));
        }
        sure.Stop(); sure.Start();
    }
    void Kapan()
    {
        acik = false; kay.BeginAnimation(TranslateTransform.XProperty, Anim(24, 220)); var o = Anim(0, 200); o.Completed += delegate { if (!acik) Hide(); }; kutu.BeginAnimation(OpacityProperty, o);
    }
    static DoubleAnimation Anim(double v, int ms) { return new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; }
    static void Oynat(UIElement e, DependencyProperty p, double v, int ms) { e.BeginAnimation(p, Anim(v, ms)); }
}

// Ses duzeyini, sessizi ve varsayilan cikis aygitini arka planda izler
class SesIzci
{
    public Action<int, bool> Degisti = delegate { }; public Action<string> Aygit = delegate { }; public volatile bool Olc; public volatile float Tepe; volatile bool dur;
    public void Basla() { var t = new Thread(Dongu) { IsBackground = true, Name = "ses izleyici" }; t.SetApartmentState(ApartmentState.MTA); t.Start(); }
    public void Dur() { dur = true; }
    void Dongu()
    {
        AnaSes.Cikis c = null; string id = null; int v0 = -1; bool m0 = false; var bakis = DateTime.MinValue;
        while (!dur)
        {
            try
            {
                if (c == null || (DateTime.UtcNow - bakis).TotalSeconds > 1.5)
                {
                    bakis = DateTime.UtcNow; var y = AnaSes.Bul(); // kulaklik takilinca cikis degisir
                    if (y != null && (c == null || y.Id != c.Id)) { c = y; if (id != null && y.Id != id) Aygit(y.Ad); if (id != y.Id) v0 = -1; id = y.Id; }
                    else if (y == null) c = null;
                }
                int v; bool m; if (c != null && c.Oku(out v, out m)) { if (v0 >= 0 && (v != v0 || m != m0)) Degisti(v, m); v0 = v; m0 = m; Tepe = Olc ? c.Tepe() : 0; } else c = null;
            }
            catch (Exception) { c = null; }
            Thread.Sleep(c == null ? 1000 : Olc ? 60 : 110);
        }
    }
}

// Dizustu ekraninin parlakligi: Windows degistikce haber verir
class ParlaklikIzci
{
    public Action<int> Degisti = delegate { }; ManagementEventWatcher w; bool dur; int son = -1;
    public void Basla() { ThreadPool.QueueUserWorkItem(delegate { Kur(); }); }
    void Kur()
    {
        try
        {
            son = Oku(); var x = new ManagementEventWatcher(new ManagementScope(@"\\.\root\wmi"), new EventQuery("SELECT * FROM WmiMonitorBrightnessEvent"));
            x.EventArrived += delegate(object s, EventArrivedEventArgs e) { int v = Convert.ToInt32(e.NewEvent["Brightness"]); if (v == son) return; son = v; Degisti(v); };
            x.Stopped += delegate { if (!dur) { Thread.Sleep(5000); if (!dur) Kur(); } }; x.Start(); w = x;
        }
        catch (Exception) { } // masaustu ekranlarda bu ozellik yoktur
    }
    public static int Oku()
    {
        try { using (var a = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE")) foreach (ManagementObject o in a.Get()) return Convert.ToInt32(o["CurrentBrightness"]); } catch (Exception) { } return -1;
    }
    public void Dur() { dur = true; try { if (w != null) w.Stop(); } catch (Exception) { } }
}

// Windows'un altta cikan ses / parlaklik bari kapatilmaz, yalnizca gorunmez yapilir; dock kapaninca geri gelir
static class WindowsBari
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr h);
    static string Dosya { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "windows-bari-eski.txt"); } }
    static IntPtr gizli;
    static bool Sinif(IntPtr h) { var s = new StringBuilder(64); Native.GetClassName(h, s, 64); return s.ToString() == "XamlExplorerHostIslandWindow"; }

    // Ayni siniftan baska kabuk pencereleri de var (Alt+Tab gibi): yalnizca altta ortadaki kucuk, adsiz, odak almayan pencere secilir
    static IntPtr Bul(double k)
    {
        double sw = SystemParameters.PrimaryScreenWidth * k, sh = SystemParameters.PrimaryScreenHeight * k; IntPtr h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, "XamlExplorerHostIslandWindow", null)) != IntPtr.Zero)
        {
            Native.RECT r; if (GetWindowTextLength(h) > 0 || (Native.GetWindowLong(h, -20) & 0x08000088) != 0x08000088 || !Native.GetWindowRect(h, out r)) continue;
            double w = (r.R - r.L) / k, b = (r.B - r.T) / k; if (w > 120 && w < 340 && b > 36 && b < 90 && Math.Abs((r.L + r.R) / 2.0 - sw / 2) < 8 * k && r.T > sh * .7) return h;
        }
        return IntPtr.Zero;
    }
    public static bool Gizle(double k)
    {
        if (gizli != IntPtr.Zero && Pencereler.IsWindow(gizli) && Sinif(gizli)) { if ((Native.GetWindowLong(gizli, -20) & 0x80020) == 0x80020) return true; }
        var h = Bul(k); if (h == IntPtr.Zero) return false; int x = Native.GetWindowLong(h, -20);
        if ((x & 0x80000) == 0) try { File.WriteAllText(Dosya, h.ToInt64().ToString(CultureInfo.InvariantCulture) + " " + x); } catch (IOException) { return false; }
        Native.SetWindowLong(h, -20, x | 0x80020); Native.SetLayeredWindowAttributes(h, 0, 0, 2); gizli = h; return true;
    }
    public static void GeriGetir()
    {
        gizli = IntPtr.Zero; if (!File.Exists(Dosya)) return;
        try
        {
            var p = File.ReadAllText(Dosya).Split(' '); long a; int x;
            if (p.Length == 2 && long.TryParse(p[0], out a) && int.TryParse(p[1], out x) && Sinif(new IntPtr(a))) { Native.SetLayeredWindowAttributes(new IntPtr(a), 0, 255, 2); Native.SetWindowLong(new IntPtr(a), -20, x); }
            File.Delete(Dosya);
        }
        catch (IOException) { }
    }
}

partial class DockWindow
{
    internal Gosterge gosterge; readonly SesIzci sesIzci = new SesIzci(); readonly ParlaklikIzci parlaklikIzci = new ParlaklikIzci(); DispatcherTimer bariAra; int araSay;
    double Olcek { get { var s = PresentationSource.FromVisual(this); return s == null ? 1 : s.CompositionTarget.TransformToDevice.M11; } }

    void GostergeBaslat()
    {
        gosterge = new Gosterge(this);
        sesIzci.Degisti = (v, m) => Dispatcher.BeginInvoke(new Action(() => GostergeGoster(false, v, m))); sesIzci.Aygit = ad => Dispatcher.BeginInvoke(new Action(() => { if (ada != null) ada.SesAygiti(ad); }));
        parlaklikIzci.Degisti = v => Dispatcher.BeginInvoke(new Action(() => GostergeGoster(true, v, false)));
        // Windows'un bari ancak tusa basilinca olusur; o anda kisa sure aranir
        bariAra = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(15) }; bariAra.Tick += delegate { if (WindowsBari.Gizle(Olcek) || ++araSay > 60) bariAra.Stop(); };
        sesIzci.Basla(); parlaklikIzci.Basla(); GostergeUygula();
    }
    void GostergeUygula() { if (gosterge == null) return; if (ayar.gosterge && ayar.windowsBariGizle) WindowsBari.Gizle(Olcek); else { bariAra.Stop(); WindowsBari.GeriGetir(); } }
    void BariGizle() { if (ayar.gosterge && ayar.windowsBariGizle && !WindowsBari.Gizle(Olcek)) { araSay = 0; bariAra.Start(); } }

    void GostergeGoster(bool parlaklik, int v, bool sessiz)
    {
        if (gosterge == null || !ayar.gosterge) return; BariGizle();
        if (panel.IsOpen) return; // dock'un kendi kaydiricisi zaten ekranda
        if (ada != null && ada.Hal == AdaHal.Genis && ada.Kaydiriyor) return; // adadaki kaydirici zaten degeri gosteriyor
        gosterge.Goster(parlaklik, v, sessiz);
    }
    // Ses tusu: duzey 0 ya da 100'deyken degisiklik olmaz ama bar yine de gorunmeli
    void SesTusu() { BariGizle(); int v; bool m; var c = AnaSes.Bul(); if (c != null && c.Oku(out v, out m)) GostergeGoster(false, v, m); }
    void GostergeDurdur() { sesIzci.Dur(); parlaklikIzci.Dur(); if (bariAra != null) bariAra.Stop(); WindowsBari.GeriGetir(); }
}

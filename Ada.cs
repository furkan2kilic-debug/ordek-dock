// Dinamik ada: ekranin ust ortasinda duran, duruma gore buyuyup kuculen bolum.
// Pencere hep ayni boyda kalir, yalnizca icindeki govde canlandirilir; gorunum tek yerden (Karar) secilir. Titreme ve takilma bu yuzden olmaz.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

enum AdaHal { Gizli, Serit, Kucuk, Olay, Genis }

class Ada : Window
{
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    const double Ust = 0; static readonly FontFamily Mdl = new FontFamily("Segoe MDL2 Assets");
    readonly DockWindow d; readonly Grid govde; readonly Yuzey yuzey = new Yuzey { Ustte = true }; readonly SolidColorBrush cam = new SolidColorBrush(); readonly Grid ic = new Grid(); IntPtr hwnd;
    // kucuk
    readonly StackPanel kSaat, kMedya; readonly TextBlock ksSaat, ksPil, ksPilYazi, kmBaslik; readonly Border kmKapak; readonly Border[] cubuk = new Border[4];
    // olay
    readonly StackPanel olay; readonly TextBlock oSimge, oBaslik, oAlt;
    // genis
    readonly Grid gMedya; readonly Border gKapak, gYol, gDolu; readonly TextBlock gBaslik, gSanatci, gGecen, gToplam, gNota; readonly Button gGeri, gOynat, gIleri; readonly Grid gZaman;
    readonly Grid gBilgi; readonly TextBlock bSaat, bTarih, bHava, bSicak, bPil, bPilSimge;
    // kucuk: hava (Nectar gibi solda)
    readonly StackPanel kHava; readonly TextBlock khSimge, khDerece;
    // genis paneller: fare tekerlegiyle gecilir (Muzik, Kontrol Merkezi, Takvim, Bilgi)
    const int PMuzik = 0, PKontrol = 1, PTakvim = 2, PBilgi = 3;
    readonly StackPanel noktalar; readonly Border[] nokta = new Border[4];
    readonly Grid gKontrol; readonly Border kWifi, kBt, kWifiDaire, kBtDaire; readonly TextBlock kWifiS, kWifiY, kWifiD, kBtS, kBtY, kBtD; readonly Kaydirici sesK, parK;
    readonly Grid gTakvim; readonly TextBlock tBaslik; readonly TextBlock[] tAd = new TextBlock[7], tGun = new TextBlock[42]; readonly Border[] tHucre = new Border[42]; readonly Button tGeri, tIleri; DateTime tAy;
    int panel = -1, kayYon; DateTime sonCevirme = DateTime.MinValue; bool? wifiAcik, btAcik; bool parVar = true, kontrolOkunuyor;

    public AdaHal Hal = AdaHal.Gizli; public MedyaBilgi M; public bool Zorla; public AdaHal ZorlaHal; FrameworkElement gorunen; double gW, gH;
    DateTime uzerineGeldi = DateTime.MaxValue, ayrildi = DateTime.MinValue, olayBitis = DateTime.MinValue; bool genis, medyaOkunuyor, ilkMedya = true, ilkPil = true, prizde; int pil = -1, uyarilan = 101, tik; string sonSarki = "";

    public FrameworkElement Govde { get { return govde; } } public FrameworkElement Gorunen { get { return gorunen; } } public string OlayYazi { get { return oBaslik.Text + " | " + oAlt.Text; } }

    static TextBlock T(double boy, bool kalin) { return new TextBlock { FontSize = boy, FontWeight = kalin ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; }
    static TextBlock S(double boy, string s) { return new TextBlock { FontFamily = Mdl, FontSize = boy, Text = s, VerticalAlignment = VerticalAlignment.Center }; }
    static Border Kapak(double boy, double kose) { var b = new Border { Width = boy, Height = boy, CornerRadius = new CornerRadius(kose), VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality); return b; }

    public Ada(DockWindow dock)
    {
        d = dock; Title = "Ördek Ada"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize;
        FontFamily = new FontFamily("Segoe UI"); UseLayoutRounding = true; Width = 460; Height = 290;

        ksSaat = T(13, true); ksPil = S(14, ""); ksPil.Margin = new Thickness(12, 1, 4, 0); ksPilYazi = T(12, false);
        khSimge = new TextBlock { FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 14, VerticalAlignment = VerticalAlignment.Center }; khDerece = T(12, true); khDerece.Margin = new Thickness(4, 0, 0, 0);
        kHava = Yatay(khSimge, khDerece); kHava.Margin = new Thickness(0, 0, 12, 0); kHava.Visibility = Visibility.Collapsed;
        kSaat = Yatay(kHava, ksSaat, ksPil, ksPilYazi);
        kmKapak = Kapak(20, 5); kmBaslik = T(12, true); kmBaslik.MaxWidth = 170; kmBaslik.Margin = new Thickness(9, 0, 10, 1); var ek = new StackPanel { Orientation = Orientation.Horizontal, Height = 16, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 4; i++) { cubuk[i] = new Border { Width = 3, Height = 3, CornerRadius = new CornerRadius(1.5), Margin = new Thickness(1, 0, 1, 0), VerticalAlignment = VerticalAlignment.Center }; ek.Children.Add(cubuk[i]); }
        kMedya = Yatay(kmKapak, kmBaslik, ek);

        oSimge = S(20, ""); oBaslik = T(13, true); oAlt = T(11, false); oBaslik.MaxWidth = oAlt.MaxWidth = 250; var oy = new StackPanel { Margin = new Thickness(13, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; oy.Children.Add(oBaslik); oy.Children.Add(oAlt); olay = Yatay(oSimge, oy);

        gKapak = Kapak(92, 12); gNota = S(30, ""); gNota.HorizontalAlignment = HorizontalAlignment.Center; gKapak.Child = gNota; gBaslik = T(14, true); gSanatci = T(12, false); gSanatci.Margin = new Thickness(0, 1, 0, 0);
        gDolu = new Border { HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Width = 0 }; gYol = new Border { Height = 4, CornerRadius = new CornerRadius(2), Child = gDolu, Margin = new Thickness(38, 0, 38, 0), VerticalAlignment = VerticalAlignment.Center };
        gGecen = T(10, false); gToplam = T(10, false); gToplam.HorizontalAlignment = HorizontalAlignment.Right; gZaman = new Grid { Height = 16, Margin = new Thickness(0, 5, 0, 1) }; gZaman.Children.Add(gGecen); gZaman.Children.Add(gYol); gZaman.Children.Add(gToplam);
        gGeri = Dugme("", 13, "onceki"); gOynat = Dugme("", 15, "oynat"); gIleri = Dugme("", 13, "sonraki"); var dg = Yatay(gGeri, gOynat, gIleri); dg.HorizontalAlignment = HorizontalAlignment.Center;
        var sag = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) }; sag.Children.Add(gBaslik); sag.Children.Add(gSanatci); sag.Children.Add(gZaman); sag.Children.Add(dg);
        gMedya = new Grid { Width = 372, Height = 96 }; gMedya.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); gMedya.ColumnDefinitions.Add(new ColumnDefinition()); Grid.SetColumn(sag, 1); gMedya.Children.Add(gKapak); gMedya.Children.Add(sag);

        bSaat = T(32, true); bTarih = T(12, false); bHava = T(12, true); bSicak = T(11, false); bPil = T(12, false); bPilSimge = S(15, ""); bPilSimge.Margin = new Thickness(0, 1, 6, 0);
        var b1 = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; b1.Children.Add(bSaat); b1.Children.Add(bTarih); var pilSatir = Yatay(bPilSimge, bPil); pilSatir.HorizontalAlignment = HorizontalAlignment.Right; pilSatir.Margin = new Thickness(0, 4, 0, 0);
        var b2 = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right }; foreach (var t in new[] { bHava, bSicak }) { t.TextAlignment = TextAlignment.Right; b2.Children.Add(t); } b2.Children.Add(pilSatir);
        gBilgi = new Grid { Width = 330, Height = 72 }; gBilgi.Children.Add(b1); gBilgi.Children.Add(b2);

        // ---------- Kontrol Merkezi: Wi-Fi / Bluetooth kutucuklari, ses ve parlaklik ----------
        kWifi = Kutucuk("", "Wi-Fi", out kWifiDaire, out kWifiS, out kWifiY, out kWifiD, true); kBt = Kutucuk("", "Bluetooth", out kBtDaire, out kBtS, out kBtY, out kBtD, false); kBt.Margin = new Thickness(12, 0, 0, 0);
        var kSatir = Yatay(kWifi, kBt); kSatir.HorizontalAlignment = HorizontalAlignment.Center;
        sesK = new Kaydirici("") { Margin = new Thickness(0, 12, 0, 0) }; parK = new Kaydirici("") { Margin = new Thickness(0, 10, 0, 0) };
        sesK.Degisti = v => AnaSes.Yaz(v); parK.Degisti = v => ParlaklikYaz(v);
        var kDikey = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; kDikey.Children.Add(kSatir); kDikey.Children.Add(sesK); kDikey.Children.Add(parK);
        gKontrol = new Grid { Width = 340, Height = 130 }; gKontrol.Children.Add(kDikey);

        // ---------- Takvim: Pazartesi ile baslayan ay ----------
        tGeri = DockWindow.Flat("", 10, 8); tIleri = DockWindow.Flat("", 10, 8); foreach (var b in new[] { tGeri, tIleri }) { b.FontFamily = Mdl; b.Width = 30; b.Height = 24; }
        tGeri.Click += delegate { tAy = tAy.AddMonths(-1); TakvimCiz(); }; tIleri.Click += delegate { tAy = tAy.AddMonths(1); TakvimCiz(); };
        tBaslik = T(13, true); tBaslik.HorizontalAlignment = HorizontalAlignment.Center;
        var tUst = new Grid { Height = 26 }; tGeri.HorizontalAlignment = HorizontalAlignment.Left; tIleri.HorizontalAlignment = HorizontalAlignment.Right; tUst.Children.Add(tGeri); tUst.Children.Add(tBaslik); tUst.Children.Add(tIleri);
        var tIzgara = new Grid { Margin = new Thickness(0, 6, 0, 0) }; for (int i = 0; i < 7; i++) tIzgara.ColumnDefinitions.Add(new ColumnDefinition()); for (int i = 0; i < 7; i++) tIzgara.RowDefinitions.Add(new RowDefinition { Height = new GridLength(i == 0 ? 20 : 26) });
        var gunAd = new[] { L.T("Pzt"), L.T("Sal"), L.T("Çar"), L.T("Per"), L.T("Cum"), L.T("Cmt"), L.T("Paz") };
        for (int i = 0; i < 7; i++) { tAd[i] = T(10.5, false); tAd[i].Text = gunAd[i]; tAd[i].HorizontalAlignment = HorizontalAlignment.Center; Grid.SetColumn(tAd[i], i); tIzgara.Children.Add(tAd[i]); }
        for (int i = 0; i < 42; i++) { tGun[i] = T(11.5, false); tGun[i].HorizontalAlignment = HorizontalAlignment.Center; tHucre[i] = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Child = tGun[i], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Grid.SetRow(tHucre[i], 1 + i / 7); Grid.SetColumn(tHucre[i], i % 7); tIzgara.Children.Add(tHucre[i]); }
        var tDikey = new StackPanel(); tDikey.Children.Add(tUst); tDikey.Children.Add(tIzgara);
        gTakvim = new Grid { Width = 300, Height = 208 }; gTakvim.Children.Add(tDikey); tAy = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        // Genis paneller noktalarin ustunde kalsin, gecerken yana kaysin
        foreach (var x in new FrameworkElement[] { gMedya, gKontrol, gTakvim, gBilgi }) { x.Margin = new Thickness(0, 0, 0, 16); x.RenderTransform = new TranslateTransform(); }

        foreach (FrameworkElement x in new FrameworkElement[] { kSaat, kMedya, olay, gMedya, gKontrol, gTakvim, gBilgi }) { x.Opacity = 0; x.IsHitTestVisible = false; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; ic.Children.Add(x); }
        // Icerik govdeden buyukken kirpilsin ama ortalansin diye Canvas yerine negatif kenar bosluklu bir katman kullanilir
        ic.Margin = new Thickness(-400); govde = new Grid { Width = 70, Height = 5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, Ust, 0, 0), Opacity = 0 };
        noktalar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 10), Opacity = 0, IsHitTestVisible = false };
        for (int i = 0; i < 4; i++) { int p = i; nokta[i] = new Border { Height = 6, Width = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(3, 0, 3, 0), Cursor = Cursors.Hand }; nokta[i].MouseLeftButtonUp += delegate { if (!Zorla && Var(p)) { kayYon = p > GecerliPanel() ? 1 : -1; panel = p; Boyutla(false); } }; noktalar.Children.Add(nokta[i]); }
        govde.Children.Add(yuzey); govde.Children.Add(new Border { Child = ic, ClipToBounds = true }); govde.Children.Add(noktalar); Content = govde; gW = 70; gH = 5;
        govde.MouseWheel += delegate(object s, MouseWheelEventArgs e) { if (Zorla || Hal != AdaHal.Genis) return; Cevir(e.Delta < 0 ? 1 : -1); e.Handled = true; };
        SourceInitialized += delegate { hwnd = new WindowInteropHelper(this).Handle; Native.SetWindowLong(hwnd, -20, Native.GetWindowLong(hwnd, -20) | 0x80 | 0x08000000); };
        Yerlestir(); Uygula();
        var z = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; z.Tick += delegate { Tik(); }; Loaded += delegate { z.Start(); }; Closed += delegate { z.Stop(); };
    }

    static StackPanel Yatay(params UIElement[] e) { var s = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; foreach (var x in e) s.Children.Add(x); return s; }
    Button Dugme(string s, double boy, string komut)
    {
        var b = DockWindow.Flat(s, boy); b.FontFamily = Mdl; b.Width = 40; b.Height = 30; b.Margin = new Thickness(4, 2, 4, 0);
        b.Click += async delegate { if (Zorla) return; if (komut == "oynat" && M != null) { M.Konum = M.Simdi; M.Zaman = DateTime.UtcNow; M.Caliyor = !M.Caliyor; Yaz(); } await Task.Run(() => Medya.Komut(komut)); await Task.Delay(250); var t = MedyaOku(); }; return b;
    }

    // Kontrol Merkezi kutucugu: tikla ac/kapat, sag tikla Windows ayarini ac
    Border Kutucuk(string simge, string ad, out Border daire, out TextBlock s, out TextBlock y, out TextBlock durum, bool wifi)
    {
        s = S(14, simge); s.HorizontalAlignment = HorizontalAlignment.Center; daire = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Child = s, VerticalAlignment = VerticalAlignment.Center };
        y = T(12, true); y.Text = ad; durum = T(11, false); durum.Text = "…"; var yazi = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; yazi.Children.Add(y); yazi.Children.Add(durum);
        var k = new Border { Width = 164, Height = 52, CornerRadius = new CornerRadius(14), Padding = new Thickness(10, 0, 8, 0), Child = Yatay(daire, yazi), Cursor = Cursors.Hand, ToolTip = ad + L.T(": tıkla aç/kapat, sağ tıkla ayarlar") };
        k.MouseLeftButtonUp += delegate { if (!Zorla) RadyoDegistir(wifi); };
        k.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; try { System.Diagnostics.Process.Start(wifi ? "ms-settings:network-wifi" : "ms-settings:bluetooth"); } catch (Exception) { } };
        return k;
    }

    // ---------- paneller ----------
    bool Var(int p) { return p != PMuzik || M != null; }
    // Kullanici hic panel secmediyse eskisi gibi: muzik varsa Muzik, yoksa Bilgi; sectiyse son secilen hatirlanir
    int GecerliPanel() { int p = panel < 0 ? (M != null ? PMuzik : PBilgi) : panel; return Var(p) ? p : PBilgi; }
    FrameworkElement PanelEl(int p) { return p == PMuzik ? gMedya : p == PKontrol ? (FrameworkElement)gKontrol : p == PTakvim ? gTakvim : gBilgi; }
    void Cevir(int yon)
    {
        if ((DateTime.Now - sonCevirme).TotalMilliseconds < 260) return; // tek tekerlek hareketi birden cok panel atlamasin
        int q = GecerliPanel(); do q += yon; while (q >= 0 && q <= 3 && !Var(q)); if (q < 0 || q > 3) return;
        sonCevirme = DateTime.Now; kayYon = yon; panel = q; Boyutla(false);
    }
    // Deneme icin: belirli paneli goster
    public void PanelSec(int p) { panel = p; kayYon = 0; Boyutla(false); }
    public bool Kaydiriyor { get { return sesK.Mesgul || parK.Mesgul; } }
    void NoktaCiz()
    {
        int g = GecerliPanel(); Brush y = d.Yazi(255);
        for (int i = 0; i < 4; i++) { nokta[i].Visibility = Var(i) ? Visibility.Visible : Visibility.Collapsed; nokta[i].Background = y; nokta[i].Opacity = i == g ? 1 : .35; nokta[i].BeginAnimation(WidthProperty, A(i == g ? 16 : 6, 200, false)); }
    }

    // Ses, parlaklik ve radyolar panel acilinca okunur
    async void KontrolYenile()
    {
        if (kontrolOkunuyor) return; kontrolOkunuyor = true;
        try
        {
            var v = AnaSes.Oku(); if (v.HasValue) sesK.Deger = (int)v.Value;
            int p = await Task.Run(() => ParlaklikIzci.Oku()); parVar = p >= 0; parK.Visibility = parVar ? Visibility.Visible : Visibility.Collapsed; if (parVar) parK.Deger = p; gKontrol.Height = parVar ? 130 : 92;
            wifiAcik = await Radyo.Durum(true); btAcik = await Radyo.Durum(false); KutucukCiz();
            if (Hal == AdaHal.Genis && gorunen == gKontrol) Boyutla(false);
        }
        catch (Exception) { } // async void: beklenmedik bir hata dock'u kapatmasin
        finally { kontrolOkunuyor = false; }
    }
    void KutucukCiz()
    {
        Brush y = d.Yazi(255), s = d.Yazi(184), v = DockWindow.B(d.ayar.vurgu);
        foreach (var w in new[] { true, false })
        {
            bool? acik = w ? wifiAcik : btAcik; var k = w ? kWifi : kBt; var dr = w ? kWifiDaire : kBtDaire; var sm = w ? kWifiS : kBtS; var dz = w ? kWifiD : kBtD;
            k.Background = d.Yazi(acik == true ? (byte)34 : (byte)20); dr.Background = acik == true ? v : d.Yazi(34); sm.Foreground = acik == true ? Brushes.Black : y;
            dz.Text = acik == null ? L.T("Bulunamadı") : acik == true ? L.T("Açık") : L.T("Kapalı"); dz.Foreground = s; k.Opacity = acik == null ? .55 : 1;
        }
    }
    async void RadyoDegistir(bool wifi)
    {
        bool? simdi = wifi ? wifiAcik : btAcik;
        if (simdi == null) { try { System.Diagnostics.Process.Start(wifi ? "ms-settings:network-wifi" : "ms-settings:bluetooth"); } catch (Exception) { } return; }
        try
        {
            bool yeni = !simdi.Value; if (wifi) wifiAcik = yeni; else btAcik = yeni; KutucukCiz(); // hemen tepki versin
            await Radyo.Ayarla(wifi, yeni); var son = await Radyo.Durum(wifi); if (wifi) wifiAcik = son; else btAcik = son; KutucukCiz();
        }
        catch (Exception) { } // async void: beklenmedik bir hata dock'u kapatmasin
    }
    // Parlaklik WMI ile yazilir; surukleme sirasinda yalnizca son deger islenir
    static int parIstek = -1, parCalisiyor;
    static void ParlaklikYaz(int v)
    {
        Interlocked.Exchange(ref parIstek, Math.Max(0, Math.Min(100, v))); if (Interlocked.CompareExchange(ref parCalisiyor, 1, 0) != 0) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                int x; while ((x = Interlocked.Exchange(ref parIstek, -1)) >= 0)
                    try { using (var a = new System.Management.ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE")) foreach (System.Management.ManagementObject m in a.Get()) m.InvokeMethod("WmiSetBrightness", new object[] { 0u, (byte)x }); } catch (Exception) { }
            }
            finally { Interlocked.Exchange(ref parCalisiyor, 0); if (parIstek >= 0) ParlaklikYaz(parIstek); }
        });
    }

    void TakvimCiz()
    {
        var tr = L.Kultur; Brush y = d.Yazi(255), s = d.Yazi(150), v = DockWindow.B(d.ayar.vurgu);
        tBaslik.Text = tr.DateTimeFormat.GetMonthName(tAy.Month) + " " + tAy.Year; foreach (var a in tAd) a.Foreground = s;
        var bas = tAy.AddDays(-(((int)tAy.DayOfWeek + 6) % 7)); var bugun = DateTime.Today;
        for (int i = 0; i < 42; i++)
        {
            var g = bas.AddDays(i); bool buAy = g.Month == tAy.Month, bu = g == bugun; tGun[i].Text = g.Day.ToString();
            tHucre[i].Background = bu ? v : Brushes.Transparent; tGun[i].Foreground = bu ? Brushes.Black : buAy ? y : s; tGun[i].FontWeight = bu ? FontWeights.SemiBold : FontWeights.Normal; tGun[i].Opacity = buAy || bu ? 1 : .45;
        }
    }
    // Open-Meteo hava kodu -> Segoe UI Symbol simgesi (tek renk, yazi rengini alir)
    static string HavaSimge(int c, bool gunduz)
    {
        if (c == 0) return gunduz ? "☀" : "☽"; if (c <= 2) return "⛅"; if (c == 3 || c == 45 || c == 48) return "☁";
        if ((c >= 71 && c <= 77) || c == 85 || c == 86) return "❄"; if (c >= 95) return "⛈"; return "☔";
    }

    public void Yerlestir() { Left = Math.Round((SystemParameters.PrimaryScreenWidth - Width) / 2); Top = 0; }

    // ---------- tema: dock ile ayni ayarlar ----------
    public void Uygula()
    {
        var a = d.ayar; yuzey.Dolgu = cam; ic.Effect = DockWindow.Golge(a); yuzey.Cizgi = a.kenarlik ? d.Yazi(a.yazi == "siyah" ? (byte)36 : (byte)56) : null; yuzey.InvalidateVisual(); Brush y = d.Yazi(255), s = d.Yazi(184), v = DockWindow.B(a.vurgu);
        foreach (var t in new[] { ksSaat, ksPil, kmBaslik, oBaslik, gBaslik, gNota, bSaat, bHava, bPilSimge }) t.Foreground = y; foreach (var t in new[] { ksPilYazi, oAlt, gSanatci, gGecen, gToplam, bTarih, bSicak, bPil }) t.Foreground = s;
        oSimge.Foreground = v; foreach (var c in cubuk) c.Background = v; gDolu.Background = v; gYol.Background = d.Yazi(46); foreach (var b in new[] { gGeri, gOynat, gIleri, tGeri, tIleri }) { b.Foreground = y; b.Background = d.Yazi(26); }
        foreach (var t in new[] { khSimge, khDerece, kWifiY, kBtY, tBaslik }) t.Foreground = y; foreach (var k in new[] { sesK, parK }) k.Boya(d.Yazi(30), v, y);
        KutucukCiz(); TakvimCiz(); NoktaCiz(); Yaz(); Boyutla(true);
    }

    // ---------- veriler ----------
    static string Sure(double s) { var t = TimeSpan.FromSeconds(Math.Max(0, s)); return t.TotalHours >= 1 ? (int)t.TotalHours + t.ToString(@"\:mm\:ss") : t.Minutes + t.ToString(@"\:ss"); }
    static void Koy(TextBlock t, string s) { if (t.Text != s) t.Text = s; }
    public void Yaz()
    {
        int hk = d.HavaKod; kHava.Visibility = hk < 0 ? Visibility.Collapsed : Visibility.Visible; if (hk >= 0) { Koy(khSimge, HavaSimge(hk, d.HavaGunduz)); Koy(khDerece, d.HavaDerece + "°"); }
        Koy(ksSaat, d.SaatYazi); Koy(bSaat, d.SaatYazi); Koy(bTarih, d.TarihYazi); Koy(bHava, d.HavaYazi); Koy(bSicak, d.SicakYazi);
        var ps = prizde ? "" : pil < 0 ? "" : pil > 95 ? "" : ((char)(0xE850 + Math.Min(9, pil / 10))).ToString(); Koy(ksPil, ps); Koy(bPilSimge, ps); Koy(ksPilYazi, pil < 0 ? "" : L.Yuzde(pil)); Koy(bPil, pil < 0 ? "" : L.Yuzde(pil) + (prizde ? (pil >= 100 ? L.T(" · prizde, dolu") : L.T(" · prizde")) : L.T(" · pilde"))); ksPil.Visibility = ksPilYazi.Visibility = pil < 0 ? Visibility.Collapsed : Visibility.Visible;
        if (M == null) return;
        Koy(kmBaslik, M.Baslik); Koy(gBaslik, M.Baslik); Koy(gSanatci, M.Sanatci); gSanatci.Visibility = M.Sanatci == "" ? Visibility.Collapsed : Visibility.Visible; gOynat.Content = M.Caliyor ? "" : "";
        Brush k = M.Kapak == null ? d.Yazi(31) : new ImageBrush(M.Kapak) { Stretch = Stretch.UniformToFill }; kmKapak.Background = k; gKapak.Background = k; gNota.Visibility = M.Kapak == null ? Visibility.Visible : Visibility.Hidden;
        gZaman.Visibility = M.Sure > 1 ? Visibility.Visible : Visibility.Collapsed; Ilerle();
    }
    void Ilerle() { if (M == null || M.Sure <= 1) return; double s = M.Simdi; Koy(gGecen, Sure(s)); Koy(gToplam, Sure(M.Sure)); gDolu.Width = Math.Max(0, gYol.ActualWidth * s / M.Sure); }

    async Task MedyaOku()
    {
        if (medyaOkunuyor || Zorla) return; medyaOkunuyor = true; var m = await Task.Run(() => Medya.Oku()); medyaOkunuyor = false; if (Zorla) return;
        M = m; if (m != null) { if (m.Caliyor && m.Kimlik != sonSarki) { if (!ilkMedya) Bildir("", m.Baslik, m.Sanatci == "" ? L.T("Şimdi çalıyor") : m.Sanatci, 2600); sonSarki = m.Kimlik; } } ilkMedya = false; Yaz(); Boyutla(false);
    }
    void PilOku()
    {
        var p = System.Windows.Forms.SystemInformation.PowerStatus; bool var_ = p.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery && p.BatteryLifePercent <= 1; bool priz = var_ && p.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
        int y = var_ ? (int)Math.Round(p.BatteryLifePercent * 100) : -1; bool degisti = !ilkPil && priz != prizde; pil = y; prizde = priz; ilkPil = false; if (!var_) return;
        if (degisti) Bildir(priz ? "" : "", priz ? L.T("Şarj aleti takıldı") : L.T("Pile geçildi"), (L.Ingilizce ? "Battery " + y + "%" : "Pil %" + y), 3000);
        if (priz) uyarilan = 101; else foreach (var sinir in new[] { 10, 20 }) if (y <= sinir && uyarilan > sinir) { uyarilan = sinir; Bildir("", L.T("Pil azaldı"), (L.Ingilizce ? y + "% left, plug in" : "%" + y + " kaldı, şarja tak"), 5000); break; }
    }
    public void SesAygiti(string ad) { Bildir("", L.T("Ses çıkışı değişti"), ad, 3000); }
    public void Bildir(string simge, string baslik, string alt, int ms) { if (!d.ayar.adaBildirim) return; Koy(oSimge, simge); Koy(oBaslik, baslik); Koy(oAlt, alt); olayBitis = DateTime.Now.AddMilliseconds(ms); Boyutla(false); }

    // ---------- hangi gorunum ----------
    AdaHal Karar()
    {
        if (Zorla) return ZorlaHal; if (d.TamEkran) { genis = false; uzerineGeldi = DateTime.MaxValue; return AdaHal.Gizli; }
        var simdi = DateTime.Now; double k = d.AdaOlcek; Native.POINT c; Native.GetCursorPos(out c); double x = Math.Abs(c.X / k - SystemParameters.PrimaryScreenWidth / 2), y = c.Y / k;
        bool ustunde = c.Y >= 0 && (Hal == AdaHal.Serit ? x < 60 && y <= 3 : x <= gW / 2 + 3 && y <= Ust + gH + 4);
        if (genis && Kaydiriyor) ustunde = true; // kaydirici surukleniyorken fare disari tassa da kapanmasin
        if (ustunde) { ayrildi = DateTime.MaxValue; if (uzerineGeldi == DateTime.MaxValue) uzerineGeldi = simdi; } else { uzerineGeldi = DateTime.MaxValue; if (ayrildi == DateTime.MaxValue) ayrildi = simdi; }
        bool basili = (Native.GetKeyState(1) & 0x8000) != 0; // surukleme sirasinda acilmasin
        if (!genis && ustunde && !basili && (simdi - uzerineGeldi).TotalMilliseconds > (Hal == AdaHal.Serit ? 300 : 160)) genis = true; if (genis && !ustunde && (simdi - ayrildi).TotalMilliseconds > 380) genis = false;
        if (genis) return AdaHal.Genis; if (simdi < olayBitis) return AdaHal.Olay;
        if (d.ayar.adaKuculsun) { var f = Native.GetForegroundWindow(); if (f != IntPtr.Zero && IsZoomed(f)) return AdaHal.Serit; } return AdaHal.Kucuk;
    }
    void Tik()
    {
        tik++; if (tik % 17 == 1) { PilOku(); Yaz(); var t = MedyaOku(); } if (tik % 50 == 0 && Hal != AdaHal.Gizli && !Zorla) Native.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); // ustte kal, odak alma
        d.MedyaDurumu(M != null && M.Caliyor); var h = Karar(); if (h != Hal) { Hal = h; Boyutla(false); }
        bool caliyor = gorunen == kMedya && M != null && M.Caliyor; d.Olc(caliyor);
        if (caliyor) { double v = Zorla ? .7 : Math.Min(1, Math.Sqrt(d.Tepe) * 1.15); for (int i = 0; i < 4; i++) { double hedef = 3 + 13 * v * (.45 + .55 * Math.Abs(Math.Sin(tik * (.37 + i * .13) + i * 1.7))); cubuk[i].Height += (hedef - cubuk[i].Height) * .5; } }
        if (gorunen == gMedya && tik % 4 == 0) Ilerle();
        if (gorunen == gKontrol && tik % 17 == 9 && !Kaydiriyor) { var sv = AnaSes.Oku(); if (sv.HasValue) sesK.Deger = (int)sv.Value; } // ses tuslarla degisirse kaydirici da izlesin
    }

    // Duruma gore icerigi ve boyu secer; ayni sonuc cikarsa hicbir sey yapmaz
    public void Boyutla(bool hemen)
    {
        FrameworkElement g = null; double w = gW, h = gH, kose = 16;
        switch (Hal)
        {
            case AdaHal.Serit: w = 76; h = 5; kose = 2.5; break;
            case AdaHal.Kucuk: g = M != null && M.Caliyor ? kMedya : kSaat; h = 34; kose = 18; break;
            case AdaHal.Olay: g = olay; h = 50; kose = 25; break;
            case AdaHal.Genis: g = PanelEl(GecerliPanel()); w = g.Width + 34; h = g.Height + 30 + 16; kose = 26; break;
        }
        bool nk = Hal == AdaHal.Genis; if (nk) NoktaCiz(); if (nk != noktalar.IsHitTestVisible) { noktalar.IsHitTestVisible = nk; noktalar.BeginAnimation(OpacityProperty, A(nk ? 1 : 0, nk ? 200 : 90, false)); }
        if (Hal == AdaHal.Kucuk || Hal == AdaHal.Olay) { g.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); w = Math.Ceiling(g.DesiredSize.Width) + (Hal == AdaHal.Olay ? 44 : 32); }
        if (g != gorunen)
        {
            if (gorunen != null) { gorunen.IsHitTestVisible = false; gorunen.BeginAnimation(OpacityProperty, A(0, 90, false)); }
            if (g != null) { g.IsHitTestVisible = true; var o = A(1, 200, false); o.BeginTime = TimeSpan.FromMilliseconds(90); g.BeginAnimation(OpacityProperty, o); } gorunen = g;
            // Tekerlekle gecince yeni panel kaydigi yonden gelsin
            var kt = g == null ? null : g.RenderTransform as TranslateTransform; if (kt != null) kt.BeginAnimation(TranslateTransform.XProperty, kayYon != 0 && Hal == AdaHal.Genis ? new DoubleAnimation(36 * kayYon, 0, TimeSpan.FromMilliseconds(250)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } } : null); kayYon = 0;
            if (g == gKontrol) KontrolYenile(); if (g == gTakvim) { var b = DateTime.Today; if (tAy.Year != b.Year || tAy.Month != b.Month) tAy = new DateTime(b.Year, b.Month, 1); TakvimCiz(); }
        }
        // Kucukken dock ile ayni cam; acilinca yazilar okunsun diye koyulasir
        var rk = ((SolidColorBrush)d.Zemin(Hal == AdaHal.Genis || Hal == AdaHal.Olay ? Math.Max(d.ayar.opaklik, 72) : d.ayar.opaklik)).Color; if (rk != camHedef) { camHedef = rk; cam.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(rk, TimeSpan.FromMilliseconds(220))); }
        double op = Hal == AdaHal.Gizli ? 0 : 1; if (op != hedefOp) { hedefOp = op; govde.IsHitTestVisible = op > 0; govde.BeginAnimation(OpacityProperty, A(op, 160, false)); }
        if (w == gW && h == gH && !hemen) return; bool buyuyor = w * h > gW * gH; gW = w; gH = h; yuzey.Kose = kose; int ms = hemen ? 1 : buyuyor ? 320 : 240;
        govde.BeginAnimation(WidthProperty, A(w, ms, buyuyor)); govde.BeginAnimation(HeightProperty, A(h, ms, buyuyor));
    }
    double hedefOp; Color camHedef;
    // Esneme yalnizca buyurken: kuculurken eksi boyuta dusmesin
    static DoubleAnimation A(double v, int ms, bool esnek) { return new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { EasingFunction = esnek ? (IEasingFunction)new BackEase { Amplitude = .22, EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut } }; }
}

// Nectar tarzi kalin kaydirici: solda simge, sagda yuzde; tikla ya da surukle
class Kaydirici : Grid
{
    readonly Border iz, dolu; readonly TextBlock simge, yuzde; int deger = -1; public bool Suruklen; public DateTime Birakti = DateTime.MinValue; public Action<int> Degisti = delegate { };
    // Birakildiktan hemen sonra gelen ses olayi da surukleme sayilir (ekran kenarindaki bar bos yere cikmasin)
    public bool Mesgul { get { return Suruklen || (DateTime.Now - Birakti).TotalMilliseconds < 700; } }
    public Kaydirici(string s)
    {
        Height = 28; Cursor = Cursors.Hand; Background = Brushes.Transparent;
        dolu = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 0, CornerRadius = new CornerRadius(14) }; iz = new Border { CornerRadius = new CornerRadius(14), Child = dolu };
        simge = new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 13, Text = s, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 0, 0), IsHitTestVisible = false };
        yuzde = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 11, 0), IsHitTestVisible = false };
        Children.Add(iz); Children.Add(simge); Children.Add(yuzde);
        MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { Suruklen = CaptureMouse(); Ayarla(e.GetPosition(this).X); e.Handled = true; };
        MouseMove += delegate(object o, MouseEventArgs e) { if (Suruklen) Ayarla(e.GetPosition(this).X); };
        MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (Suruklen) ReleaseMouseCapture(); e.Handled = true; };
        LostMouseCapture += delegate { Suruklen = false; Birakti = DateTime.Now; };
        SizeChanged += delegate { Ciz(); };
    }
    public void Boya(Brush zemin, Brush vurgu, Brush yazi) { iz.Background = zemin; dolu.Background = vurgu; simge.Foreground = yuzde.Foreground = yazi; }
    void Ayarla(double x) { int v = (int)Math.Round(Math.Max(0, Math.Min(1, x / Math.Max(1, ActualWidth))) * 100); if (v == deger) return; deger = v; Ciz(); Degisti(v); }
    // Disaridan gelen deger surukleme sirasinda yok sayilir
    public int Deger { get { return deger; } set { if (Suruklen) return; int v = Math.Max(0, Math.Min(100, value)); if (v == deger) return; deger = v; Ciz(); } }
    void Ciz() { int v = Math.Max(0, deger); dolu.Width = v == 0 ? 0 : Math.Max(28, ActualWidth * v / 100.0); yuzde.Text = deger < 0 ? "" : v + "%"; }
}

partial class DockWindow
{
    // Ada'nin kucuk halindeki hava: Weather() doldurur; -1 = henuz yok
    internal int HavaKod = -1, HavaDerece; internal bool HavaGunduz = true;
    internal static System.Windows.Media.Effects.Effect Golge(Ayar a) { var g = new System.Windows.Media.Effects.DropShadowEffect { Color = a.yazi == "siyah" ? Colors.White : Colors.Black, BlurRadius = 6, ShadowDepth = 0, Opacity = .85 }; g.Freeze(); return g; }
    internal Ada ada; bool tamEkran;
    internal bool TamEkran { get { return tamEkran; } } internal double AdaOlcek { get { return Olcek; } } internal float Tepe { get { return sesIzci.Tepe; } } internal void Olc(bool v) { sesIzci.Olc = v; }
    internal string SaatYazi { get { return clock.Text; } } internal string TarihYazi { get { return date.Text; } } internal string HavaYazi { get { return weather.Text; } } internal string SicakYazi { get { return temps.Text; } }
    void AdaUygula()
    {
        if (hwnd == IntPtr.Zero) return;
        if (!ayar.ada) { if (ada != null) { ada.Close(); ada = null; Olc(false); if (saatDockta) { saatDockta = sonMedya = false; SaatGorunumu(); dizilim = null; Esle(); } } return; }
        if (ada == null) { ada = new Ada(this); ada.Show(); } else { ada.Yerlestir(); ada.Uygula(); }
    }
}

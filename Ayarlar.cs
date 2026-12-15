// Dock ayarlari: ayarlar.json ve ayar penceresi. Her degisiklik aninda dock'a uygulanir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

public class Ayar
{
    public string renk = "#000000", vurgu = "#35D0E0", yazi = "beyaz";
    public int opaklik = 10, simge = 30, kose = 18, buyutmeOrani = 10;
    public bool kenarlik = true, tamGenislik = false, buyutme = true, etiket = true, onizleme = true, otoGizle = false, aciklar = true;
    public bool baslat = true, masaustu = true, ekle = false, saat = false, hava = false, sicaklik = false, gizliSimgeler = true, ses = false, disli = false, baglanti = true, saatMedyada = true, phoneboxEsle = true, saat24 = true, saniye = false, ada = true, adaKuculsun = true, adaBildirim = true, gosterge = true, windowsBariGizle = true;
    public string dil = ""; // "" Windows dili, "tr" ya da "en" (Dil.cs)
    public string sehir = "İstanbul"; public double enlem = 41.0138, boylam = 28.9497;

    static string Dosya { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ayarlar.json"); } }
    public static bool RenkMi(string s) { return s != null && Regex.IsMatch(s, "^#[0-9a-fA-F]{6}$"); }
    static int Sinir(int v, int a, int b) { return Math.Max(a, Math.Min(b, v)); }
    public void Duzelt()
    {
        if (!RenkMi(renk)) renk = "#000000"; if (!RenkMi(vurgu)) vurgu = "#35D0E0"; if (yazi != "siyah") yazi = "beyaz"; if (dil != "tr" && dil != "en") dil = ""; if (string.IsNullOrWhiteSpace(sehir)) { sehir = "İstanbul"; enlem = 41.0138; boylam = 28.9497; }
        opaklik = Sinir(opaklik, 0, 100); simge = Sinir(simge, 22, 48); kose = Sinir(kose, 0, 30); buyutmeOrani = Sinir(buyutmeOrani, 10, 100);
    }
    public static Ayar Oku() { Ayar a = null; try { if (File.Exists(Dosya)) a = new JavaScriptSerializer().Deserialize<Ayar>(File.ReadAllText(Dosya, Encoding.UTF8)); } catch (Exception) { } a = a ?? new Ayar(); a.Duzelt(); return a; }
    public void Yaz() { try { File.WriteAllText(Dosya, new JavaScriptSerializer().Serialize(this).Replace(",\"", ",\r\n\""), new UTF8Encoding(false)); } catch (Exception e) { MessageBox.Show(L.T("Ayarlar kaydedilemedi: ") + e.Message, "Ördek Dock"); } }
}

partial class DockWindow
{
    internal Ayar ayar = Ayar.Oku(); DispatcherTimer yazici; AyarPenceresi ayarPenceresi;
    internal Brush Yazi(byte a) { byte v = ayar.yazi == "siyah" ? (byte)0 : (byte)255; var b = new SolidColorBrush(Color.FromArgb(a, v, v, v)); b.Freeze(); return b; }
    internal Brush Zemin(int yuzde) { var c = (Color)ColorConverter.ConvertFromString(ayar.renk); c.A = (byte)Math.Max(1, yuzde * 255 / 100); var b = new SolidColorBrush(c); b.Freeze(); return b; }
    internal Brush DuzRenk() { return ayar.renk == "#000000" ? B("#16161A") : Zemin(100); }

    internal void Degisti(bool diz = true)
    {
        ayar.Duzelt(); Uygula(); if (diz) { dizilim = null; Esle(); }
        if (yazici == null) { yazici = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; yazici.Tick += delegate { yazici.Stop(); ayar.Yaz(); }; } yazici.Stop(); yazici.Start();
    }
    internal void SimdiYaz() { if (yazici != null && yazici.IsEnabled) { yazici.Stop(); ayar.Yaz(); } }
    internal void Sifirla() { ayar = new Ayar(); Degisti(); var t = Weather(); }

    void Uygula()
    {
        Base = ayar.simge; BarH = Base + 22; WinH = Math.Max(130, BarH + 60);
        bar.Dolgu = Zemin(ayar.opaklik); bar.Height = BarH; bar.Kose = Math.Min(ayar.kose, BarH / 2); bar.Cizgi = ayar.kenarlik ? Yazi(ayar.yazi == "siyah" ? (byte)36 : (byte)56) : null; bar.InvalidateVisual(); info.Height = BarH;
        clock.Foreground = weather.Foreground = Yazi(255); date.Foreground = temps.Foreground = Yazi(184); foreach (var b in new[] { soundButton, gearButton }) { b.Foreground = Yazi(255); b.Background = Yazi(26); }
        SaatGorunumu(); Goster(weather, ayar.hava); Goster(temps, ayar.sicaklik); Goster(weatherBox, ayar.hava || ayar.sicaklik); Goster(soundButton, ayar.ses); Goster(gearButton, ayar.disli);
        Saat(); Place(); GostergeUygula(); AdaUygula();
    }
    static void Goster(UIElement e, bool v) { e.Visibility = v ? Visibility.Visible : Visibility.Collapsed; }
    void Saat() { var n = DateTime.Now; var t = n.ToString((ayar.saat24 ? "HH:mm" : "h:mm") + (ayar.saniye ? ":ss" : "") + (ayar.saat24 ? "" : " tt"), ayar.saat24 ? Tr : CultureInfo.InvariantCulture); if (clock.Text.Length != t.Length) { clock.Text = t; SizeBar(); } else clock.Text = t; date.Text = n.ToString(L.Ingilizce ? "dddd, MMMM d" : "d MMMM dddd", Tr); }

    internal async Task<string> SehirBul(string ad)
    {
        try
        {
            var r = await Get("https://geocoding-api.open-meteo.com/v1/search?count=1&language=" + L.Dil + "&name=" + Uri.EscapeDataString(ad)); var l = r.ContainsKey("results") ? r["results"] as System.Collections.IList : null; if (l == null || l.Count == 0) return L.T("Bu adla bir yer bulunamadı.");
            var y = Num(Dig(l[0], "latitude")); var x = Num(Dig(l[0], "longitude")); if (!y.HasValue || !x.HasValue) return L.T("Bu adla bir yer bulunamadı.");
            ayar.sehir = Convert.ToString(Dig(l[0], "name")); ayar.enlem = y.Value; ayar.boylam = x.Value; Degisti(false); await Weather(); return L.T("Ayarlandı: ") + ayar.sehir + ", " + Dig(l[0], "country");
        }
        catch (Exception) { return L.T("Hava durumu servisine ulaşılamadı."); }
    }

    internal bool OtomatikBaslat
    {
        get { return File.Exists(StartupLink); }
        set
        {
            try { if (!value) File.Delete(StartupLink); else { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic l = sh.CreateShortcut(StartupLink); l.TargetPath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName; l.WorkingDirectory = dir; l.Save(); } }
            catch (Exception e) { MessageBox.Show(L.T("Değiştirilemedi: ") + e.Message, "Ördek Dock"); }
        }
    }
    internal bool CubukGizli
    {
        get { return barHidden; }
        set
        {
            if (value == barHidden) return;
            if (!value) { File.WriteAllText(KeepFile, ""); RestoreTaskbar(); barHidden = false; var dt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; dt.Tick += delegate { dt.Stop(); Place(); }; dt.Start(); }
            else { File.Delete(KeepFile); System.Diagnostics.Process.Start(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName, "--bekci " + System.Diagnostics.Process.GetCurrentProcess().Id); HideTaskbar(); }
        }
    }
    internal AyarPenceresi AyarAc() { if (ayarPenceresi == null) { ayarPenceresi = new AyarPenceresi(this); ayarPenceresi.Closed += delegate { ayarPenceresi = null; SimdiYaz(); }; ayarPenceresi.Show(); } if (ayarPenceresi.WindowState == WindowState.Minimized) ayarPenceresi.WindowState = WindowState.Normal; ayarPenceresi.Activate(); return ayarPenceresi; }
    internal void EkleSec() { Browse(); }
    // Dil degisince: ayarlari yaz, 3 sn sonra kendini yeniden actiracak gizli bir komut birak ve kapan (gorev cubugu bu arada geri gelir)
    internal void YenidenBaslat()
    {
        SimdiYaz(); var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -Command \"Start-Sleep 3; Start-Process -FilePath '" + exe.Replace("'", "''") + "' -WorkingDirectory '" + dir.Replace("'", "''") + "'\"") { UseShellExecute = false, CreateNoWindow = true });
        Application.Current.Shutdown();
    }
}

class AyarPenceresi : Window
{
    readonly DockWindow d; readonly StackPanel menu = new StackPanel { Margin = new Thickness(12, 16, 12, 12) }, sayfa = new StackPanel { Margin = new Thickness(8, 16, 20, 20) }; StackPanel kart; public string Acik;
    static readonly string[] Sayfalar = { L.T("Görünüm"), L.T("Davranış"), L.T("Dock'ta görünenler"), L.T("Saat ve hava"), L.T("Ada ve barlar"), L.T("Sistem") }; static readonly string[] Simgeler = { "", "", "", "", "\uE945", "" };
    const string Mor = "#7C5CFF"; static Brush B(string c) { return DockWindow.B(c); }
    public StackPanel Sayfa { get { return sayfa; } }

    public AyarPenceresi(DockWindow dock)
    {
        d = dock; Title = L.T("Ördek Dock Ayarları"); Width = 820; Height = 620; MinWidth = 640; MinHeight = 420; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = B("#10141F"); Foreground = Brushes.White; FontFamily = new FontFamily("Segoe UI"); FontSize = 13; UseLayoutRounding = true;
        SourceInitialized += delegate { int v = 1; Pencereler.DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle, 20, ref v, 4); };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) }); g.ColumnDefinitions.Add(new ColumnDefinition()); var sol = new Border { Background = B("#0B0E17"), Child = menu }; g.Children.Add(sol);
        var k = new ScrollViewer { Content = sayfa, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; Grid.SetColumn(k, 1); g.Children.Add(k); Content = g; Ac(Sayfalar[0]);
    }

    public void Ac(string ad)
    {
        Acik = ad; menu.Children.Clear();
        for (int i = 0; i < Sayfalar.Length; i++)
        {
            var s = Sayfalar[i]; var ic = new StackPanel { Orientation = Orientation.Horizontal, Width = 170 }; ic.Children.Add(new TextBlock { Text = Simgeler[i], FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 14, Width = 28, VerticalAlignment = VerticalAlignment.Center }); ic.Children.Add(new TextBlock { Text = s });
            var b = DockWindow.Flat("", 13); b.Content = ic; b.Height = 38; b.Margin = new Thickness(0, 0, 0, 4); b.Background = B(s == ad ? Mor : "#00FFFFFF"); b.Click += delegate { Ac(s); }; menu.Children.Add(b);
        }
        sayfa.Children.Clear(); sayfa.Children.Add(new TextBlock { Text = ad, FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 12) }); var a = d.ayar;
        if (ad == Sayfalar[0])
        {
            Kart(L.T("Renk ve saydamlık")); Renkler(L.T("Dock rengi"), new[] { "#121826", "#000000", "#2B2B2B", "#0B1F4B", "#2A1650", "#0E2F26", "#3A0F1B", "#F2F4F8" }, () => d.ayar.renk, v => { d.ayar.renk = v; });
            Kaydir(L.T("Opaklık"), L.T("0 tamamen saydam, 100 düz renk"), 0, 100, 1, "%", () => d.ayar.opaklik, v => d.ayar.opaklik = v); Secim(L.T("Yazı rengi"), new[] { L.T("Beyaz"), L.T("Siyah") }, new[] { "beyaz", "siyah" }, () => d.ayar.yazi, v => d.ayar.yazi = v);
            Renkler(L.T("Açık uygulama işareti"), new[] { "#FFFFFF", "#4CC2FF", "#35D0E0", "#7C5CFF", "#FF4FA3", "#FFB020", "#3DDC84", "#FF5252" }, () => d.ayar.vurgu, v => { d.ayar.vurgu = v; });
            Kart(L.T("Boyut ve şekil")); Kaydir(L.T("Simge boyutu"), L.T("Dock'un yüksekliği de buna göre değişir"), 22, 48, 1, " px", () => d.ayar.simge, v => d.ayar.simge = v); Kaydir(L.T("Köşe yuvarlaklığı"), null, 0, 30, 1, " px", () => d.ayar.kose, v => d.ayar.kose = v);
            Anahtar(L.T("Kenar çizgisi"), null, () => d.ayar.kenarlik, v => d.ayar.kenarlik = v); Anahtar(L.T("Ekranı boydan boya kapla"), L.T("Windows görev çubuğu gibi"), () => d.ayar.tamGenislik, v => d.ayar.tamGenislik = v);
        }
        else if (ad == Sayfalar[1])
        {
            Kart(L.T("Fare")); Anahtar(L.T("Üstüne gelince simge kalkıp büyüsün"), null, () => d.ayar.buyutme, v => d.ayar.buyutme = v); Kaydir(L.T("Büyüme miktarı"), null, 10, 100, 5, "%", () => d.ayar.buyutmeOrani, v => d.ayar.buyutmeOrani = v);
            Anahtar(L.T("Uygulama adını göster"), null, () => d.ayar.etiket, v => d.ayar.etiket = v); Anahtar(L.T("Pencere önizlemesi"), L.T("Açık uygulamanın üstünde durunca pencereleri küçük resimle göster"), () => d.ayar.onizleme, v => d.ayar.onizleme = v);
            Kart(L.T("Gizlenme")); Anahtar(L.T("Dock'u otomatik gizle"), L.T("Fareyi ekranın altına götürünce çıkar. Tam ekran oyunlarda her zaman gizlenir."), () => d.ayar.otoGizle, v => d.ayar.otoGizle = v);
        }
        else if (ad == Sayfalar[2])
        {
            Kart(L.T("Uygulamalar")); Anahtar(L.T("Açık uygulamalar"), L.T("Dock'ta simgesi olmayan açık pencereler de görünür (CMD, Dosya Gezgini, Chrome…)"), () => d.ayar.aciklar, v => d.ayar.aciklar = v); Anahtar(L.T("Uygulama ekle (+) düğmesi"), null, () => d.ayar.ekle, v => d.ayar.ekle = v);
            Dugme(L.T("Dock'a uygulama ekle…"), delegate { d.EkleSec(); });
            Kart(L.T("Düğmeler")); Anahtar(L.T("Başlat"), null, () => d.ayar.baslat, v => d.ayar.baslat = v); Anahtar(L.T("Masaüstünü göster"), null, () => d.ayar.masaustu, v => d.ayar.masaustu = v); Anahtar(L.T("Wi-Fi, Bluetooth ve pil"), L.T("Oka (^) basınca gizli simgelerin altında çıkar"), () => d.ayar.baglanti, v => d.ayar.baglanti = v); Anahtar(L.T("Gizli simgeler (^)"), null, () => d.ayar.gizliSimgeler, v => d.ayar.gizliSimgeler = v); Anahtar(L.T("Ses ve parlaklık"), null, () => d.ayar.ses, v => d.ayar.ses = v); Anahtar(L.T("Ayarlar (dişli)"), L.T("Kapalıyken ayarlar dock'a sağ tıklayınca açılır"), () => d.ayar.disli, v => d.ayar.disli = v);
        }
        else if (ad == Sayfalar[3])
        {
            Kart(L.T("Saat")); Anahtar(L.T("Şarkı veya video oynarken saat dock'a insin"), L.T("Ada şarkıyı gösterirken saat ve tarih dock'ta görünür, durunca geri döner"), () => d.ayar.saatMedyada, v => d.ayar.saatMedyada = v); Anahtar(L.T("Saat ve tarih hep dock'ta"), null, () => d.ayar.saat, v => d.ayar.saat = v); Anahtar(L.T("24 saat biçimi"), null, () => d.ayar.saat24, v => d.ayar.saat24 = v); Anahtar(L.T("Saniyeyi göster"), null, () => d.ayar.saniye, v => d.ayar.saniye = v);
            Kart(L.T("Hava durumu")); Anahtar(L.T("Hava durumu"), null, () => d.ayar.hava, v => d.ayar.hava = v); var kutu = new TextBox { Text = a.sehir, Background = B("#10141F"), Foreground = Brushes.White, CaretBrush = Brushes.White, BorderBrush = B("#3A4560"), Padding = new Thickness(8, 6, 8, 6), Width = 220 };
            var bul = DockWindow.Flat(L.T("Şehri ayarla"), 13); bul.Height = 32; bul.Padding = new Thickness(14, 0, 14, 0); bul.Width = 110; bul.Background = B(Mor); bul.Margin = new Thickness(8, 0, 0, 0); var sonuc = new TextBlock { Foreground = B("#A5B0C5"), FontSize = 12, Margin = new Thickness(0, 6, 0, 6) };
            RoutedEventHandler ara = async delegate { if (kutu.Text.Trim() == "") return; bul.IsEnabled = false; sonuc.Text = L.T("Aranıyor…"); sonuc.Text = await d.SehirBul(kutu.Text.Trim()); bul.IsEnabled = true; }; bul.Click += ara; kutu.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) ara(null, null); };
            var sat = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) }; sat.Children.Add(kutu); sat.Children.Add(bul); kart.Children.Add(sat); kart.Children.Add(sonuc);
            Kart(L.T("Sıcaklık")); Anahtar(L.T("İşlemci ve ekran kartı sıcaklığı"), L.T("Değerler PhoneBox'tan gelir"), () => d.ayar.sicaklik, v => d.ayar.sicaklik = v);
        }
        else if (ad == Sayfalar[4])
        {
            Kart(L.T("Dinamik ada")); Anahtar(L.T("Dinamik adayı göster"), L.T("Ekranın üst ortasında durur. Üstüne gelince büyür."), () => d.ayar.ada, v => d.ayar.ada = v); Anahtar(L.T("Tam boy pencerede küçülsün"), L.T("Sekmeleri kapatmasın diye ince bir çizgi olur. Fareyi ekranın en üstüne götürünce açılır."), () => d.ayar.adaKuculsun, v => d.ayar.adaKuculsun = v); Anahtar(L.T("Haber versin"), L.T("Şarkı, şarj, pil ve ses çıkışı değişince kısa süre büyür"), () => d.ayar.adaBildirim, v => d.ayar.adaBildirim = v);
            Kart(L.T("Ses ve parlaklık barı")); Anahtar(L.T("Sağda göster"), L.T("Ses ya da parlaklık değişince dock temasında belirir"), () => d.ayar.gosterge, v => d.ayar.gosterge = v); Anahtar(L.T("Windows'un kendi barını gizle"), L.T("Dock kapanınca geri gelir. Uçak modu gibi aynı yerde çıkan bildirimler de görünmeyebilir."), () => d.ayar.windowsBariGizle, v => d.ayar.windowsBariGizle = v);
        }
        else
        {
            Kart(L.T("Dil")); Secim("Dil / Language", new[] { L.T("Otomatik"), "Türkçe", "English" }, new[] { "", "tr", "en" }, () => d.ayar.dil, v => d.ayar.dil = v);
            kart.Children.Add(new TextBlock { Text = L.T("Dil değişikliği dock yeniden başlayınca uygulanır."), Foreground = B("#A5B0C5"), FontSize = 12, TextWrapping = TextWrapping.Wrap }); Dugme(L.T("Şimdi yeniden başlat"), delegate { d.YenidenBaslat(); });
            Kart("Windows"); Anahtar(L.T("Bilgisayar açılınca başlat"), null, () => d.OtomatikBaslat, v => d.OtomatikBaslat = v); Anahtar(L.T("Windows görev çubuğunu gizle"), L.T("Dock kapanınca görev çubuğu kendiliğinden geri gelir"), () => d.CubukGizli, v => d.CubukGizli = v);
            Kart("PhoneBox"); Anahtar(L.T("Duvar kağıdını telefona eşle"), L.T("Ördek Live Wallpaper'da seçtiğin duvar kağıdı telefondaki PhoneBox ekranına da gelir"), () => d.ayar.phoneboxEsle, v => { d.ayar.phoneboxEsle = v; d.DuvarEsle(); }); Kart("Dock"); Dugme(L.T("Ayarları sıfırla"), delegate { if (MessageBox.Show(this, L.T("Renk, boyut ve diğer ayarlar ilk haline dönsün mü? Sabitlediğin uygulamalar silinmez."), "Ördek Dock", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { d.Sifirla(); Ac(Acik); } });
            Dugme(L.T("Dock klasörünü aç"), delegate { System.Diagnostics.Process.Start("explorer.exe", "\"" + AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\') + "\""); }); Dugme(L.T("Dock'u kapat"), delegate { Application.Current.Shutdown(); });
        }
    }

    // ---------- ayar satirlari ----------
    void Kart(string ad) { kart = new StackPanel(); kart.Children.Add(new TextBlock { Text = ad, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) }); sayfa.Children.Add(new Border { Background = B("#1B2233"), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 14, 18, 12), Margin = new Thickness(0, 0, 0, 12), Child = kart }); }
    void Satir(string ad, string alt, FrameworkElement sag)
    {
        var p = new DockPanel { Margin = new Thickness(0, 7, 0, 7) }; sag.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(sag, Dock.Right); p.Children.Add(sag);
        var m = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) }; m.Children.Add(new TextBlock { Text = ad }); if (alt != null) m.Children.Add(new TextBlock { Text = alt, Foreground = B("#A5B0C5"), FontSize = 12, TextWrapping = TextWrapping.Wrap }); p.Children.Add(m); kart.Children.Add(p);
    }
    void Anahtar(string ad, string alt, Func<bool> oku, Action<bool> yaz)
    {
        var top = new Ellipse { Width = 18, Height = 18, Fill = Brushes.White, Margin = new Thickness(3) }; var k = new Border { Width = 46, Height = 24, CornerRadius = new CornerRadius(12), Child = top, Cursor = Cursors.Hand, Tag = ad };
        Action ciz = delegate { bool v = oku(); k.Background = B(v ? Mor : "#3A4560"); top.HorizontalAlignment = v ? HorizontalAlignment.Right : HorizontalAlignment.Left; }; ciz(); k.MouseLeftButtonUp += delegate { yaz(!oku()); d.Degisti(); ciz(); }; Satir(ad, alt, k);
    }
    void Kaydir(string ad, string alt, int enaz, int encok, int adim, string birim, Func<int> oku, Action<int> yaz)
    {
        var t = new TextBlock { Text = oku() + birim, Width = 50, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; var s = new Slider { Minimum = enaz, Maximum = encok, Value = oku(), TickFrequency = adim, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, Width = 210, VerticalAlignment = VerticalAlignment.Center, Tag = ad };
        s.ValueChanged += delegate { yaz((int)s.Value); t.Text = (int)s.Value + birim; d.Degisti(); }; var p = new StackPanel { Orientation = Orientation.Horizontal }; p.Children.Add(s); p.Children.Add(t); Satir(ad, alt, p);
    }
    void Secim(string ad, string[] adlar, string[] degerler, Func<string> oku, Action<string> yaz)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal }; Action ciz = null;
        for (int i = 0; i < adlar.Length; i++) { var v = degerler[i]; var b = DockWindow.Flat(adlar[i], 13); b.Height = 30; b.Width = 76; b.Margin = new Thickness(6, 0, 0, 0); b.Tag = v; b.Click += delegate { yaz(v); d.Degisti(); ciz(); }; p.Children.Add(b); }
        ciz = delegate { foreach (Button b in p.Children) b.Background = B((string)b.Tag == oku() ? Mor : "#2A3348"); }; ciz(); Satir(ad, null, p);
    }
    void Renkler(string ad, string[] hazir, Func<string> oku, Action<string> yaz)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal }; Action ciz = null; var l = new List<Border>();
        foreach (var r in hazir) { var v = r; var b = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = B(r), Margin = new Thickness(4, 0, 0, 0), BorderThickness = new Thickness(2), Cursor = Cursors.Hand, Tag = v, ToolTip = v }; b.MouseLeftButtonUp += delegate { yaz(v); d.Degisti(); ciz(); }; l.Add(b); p.Children.Add(b); }
        var o = DockWindow.Flat(L.T("Özel…"), 12); o.Height = 28; o.Width = 60; o.Margin = new Thickness(8, 0, 0, 0); p.Children.Add(o);
        o.Click += delegate { var c = (Color)ColorConverter.ConvertFromString(oku()); using (var w = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B) }) if (w.ShowDialog() == System.Windows.Forms.DialogResult.OK) { yaz("#" + w.Color.R.ToString("X2") + w.Color.G.ToString("X2") + w.Color.B.ToString("X2")); d.Degisti(); ciz(); } };
        ciz = delegate { foreach (var b in l) b.BorderBrush = string.Equals((string)b.Tag, oku(), StringComparison.OrdinalIgnoreCase) ? B(Mor) : B("#40FFFFFF"); o.Background = hazir.Contains(oku(), StringComparer.OrdinalIgnoreCase) ? B("#2A3348") : B(oku()); }; ciz(); Satir(ad, null, p);
    }
    void Dugme(string ad, Action a) { var b = DockWindow.Flat(ad, 13); b.Height = 34; b.Width = 210; b.HorizontalAlignment = HorizontalAlignment.Left; b.Background = B("#2A3348"); b.Margin = new Thickness(0, 6, 0, 4); b.Click += delegate { a(); }; kart.Children.Add(b); }
}

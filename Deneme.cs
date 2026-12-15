// Kendi kendini deneme: OrdekDock.exe --test <onek>. Yalnizca kendi actigi pencereleri kullanir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

partial class DockWindow
{
    StringBuilder kayit = new StringBuilder(); void Not(string s) { kayit.AppendLine(s); }
    static void SolTik(UIElement e) { e.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent }); }
    static void Bas(Button b) { b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
    static IEnumerable<T> Cocuk<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T) yield return (T)c; foreach (var x in Cocuk<T>(c)) yield return x; } }
    static void Ekran(string dosya, double x, double y, double w, double h) { using (var b = new System.Drawing.Bitmap((int)w, (int)h)) { using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen((int)x, (int)y, 0, 0, b.Size); b.Save(dosya); } }
    // Pencerede neresinde olursa olsun ogenin kendisini koyu zemin uzerine cizer (ustundeki baska pencereler girmez)
    static void IcResim(FrameworkElement e, string dosya) { int w = (int)Math.Ceiling(e.ActualWidth) + 20, h = (int)Math.Ceiling(e.ActualHeight) + 20; var v = new DrawingVisual(); using (var dc = v.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(40, 44, 52)), null, new Rect(0, 0, w, h)); dc.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.None }, null, new Rect(10, 10, e.ActualWidth, e.ActualHeight)); } var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(dosya)) p.Save(s); }
    static void Resimle(FrameworkElement e, string dosya) { var r = new RenderTargetBitmap((int)e.ActualWidth, (int)e.ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render(e); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(dosya)) p.Save(s); }
    Hucre Bul(string baslik) { return hucreler.FirstOrDefault(c => c.P.Any(p => p.Baslik.Contains(baslik))); }
    static void Izin() { Native.keybd_event(0x87, 0, 0, UIntPtr.Zero); Native.keybd_event(0x87, 0, 2, UIntPtr.Zero); }

    public async void Dene(string on, bool yalnizAda)
    {
        try { if (yalnizAda) await DeneAda(on); else await DeneIc(on); } catch (Exception e) { Not("HATA " + e); }
        File.WriteAllText(on + ".txt", kayit.ToString(), new UTF8Encoding(true)); Application.Current.Shutdown();
    }
    async Task DeneIc(string on)
    {
        await Task.Delay(5000); Shot(on + "1.png"); Not("acik pencere=" + acik.Count + " sabitte=" + sabitler.Sum(x => x.Value.Count) + " ayrica=" + digerleri.Sum(x => x.Value.Count));
        foreach (var c in hucreler) Not("  " + c.Ad + " pencere=" + c.P.Count + " [" + string.Join(", ", c.P.Select(p => p.Ad + (p.Terminal ? " terminal" : ""))) + "] simge=" + !(c.Gorsel is Border && ((Border)c.Gorsel).Background is SolidColorBrush));
        // iki tur terminal: Windows'un varsayilani ve klasik CMD penceresi
        Process.Start(new ProcessStartInfo("cmd.exe", "/c \"title DENEME-VARSAYILAN & ping -n 14 127.0.0.1 >nul\"") { UseShellExecute = true });
        Process.Start(new ProcessStartInfo("conhost.exe", "cmd.exe /c \"title DENEME-KLASIK1 & ping -n 45 127.0.0.1 >nul\"") { UseShellExecute = true }); await Task.Delay(2500);
        var v = Bul("DENEME-VARSAYILAN"); var k = Bul("DENEME-KLASIK1"); Not("varsayilan CMD dockta=" + (v != null) + (v != null ? " (" + v.Ad + ")" : "") + "  klasik CMD dockta=" + (k != null) + (k != null ? " (" + k.Ad + ")" : "")); Shot(on + "2.png"); if (k == null) return;
        bool tekti = k.P.Count == 1; var h = k.P.First(p => p.Baslik.Contains("KLASIK1")).H; if (Pencereler.Ondeki() != h) { Izin(); Pencereler.Getir(h); await Task.Delay(500); }
        if (tekti) { Not("onde=" + (Pencereler.Ondeki() == h)); SolTik(k.Kutu); await Task.Delay(700); Not("tik: kuculdu=" + Native.IsIconic(h)); int say = acik.Count(p => p.Yol == acik.First(x => x.H == h).Yol); Izin(); SolTik(Bul("KLASIK1").Kutu); await Task.Delay(900); Not("tik: geri geldi=" + !Native.IsIconic(h) + " onde=" + (Pencereler.Ondeki() == h) + " yeni pencere acilmadi=" + (acik.Count(p => p.Yol == acik.First(x => x.H == h).Yol) == say)); }
        Process.Start(new ProcessStartInfo("conhost.exe", "cmd.exe /c \"title DENEME-KLASIK2 & ping -n 40 127.0.0.1 >nul\"") { UseShellExecute = true }); await Task.Delay(1800);
        k = Bul("KLASIK1"); Not("ayni simgede pencere=" + k.P.Count); SolTik(k.Kutu); await Task.Delay(900); Not("cok pencere: onizleme=" + onizleme.IsVisible + " kart=" + onizleme.Kartlar.Count); double o = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11; Ekran(on + "3.png", onizleme.Left * o, onizleme.Top * o, onizleme.Width * o, onizleme.Height * o);
        Izin(); int i1 = k.P.FindIndex(p => p.Baslik.Contains("KLASIK1")); SolTik(onizleme.Kartlar[i1]); await Task.Delay(700); Not("karta tik: dogru pencere onde=" + (Pencereler.Ondeki() == h));
        k = Bul("KLASIK2"); onizleme.Goster(k); await Task.Delay(300); Bas(onizleme.Kapatlar[k.P.FindIndex(p => p.Baslik.Contains("KLASIK2"))]); await Task.Delay(1500); Not("carpiyla kapandi=" + (Bul("KLASIK2") == null)); onizleme.Kapan();
        Izin(); Bas(masaustuDugmesi); await Task.Delay(1300); var cls = new StringBuilder(64); Native.GetClassName(Native.GetForegroundWindow(), cls, 64); bool kucuk = Native.IsIconic(h); Not("masaustu: pencere gizlendi=" + kucuk + " onde=" + cls); Bas(masaustuDugmesi); await Task.Delay(1300); Not("masaustu tekrar: geri geldi=" + !Native.IsIconic(h));
        k = Bul("KLASIK1"); onizlemeBekle = DateTime.MinValue; double hx = k.Gorsel.TransformToAncestor(row).Transform(new Point(15, 0)).X; Magnify(new Point(hx, 20)); await Task.Delay(350); Not("uzerine gelince buyudu=" + (k.Olc.ScaleX > 1.05 && k.Kay.Y < -4) + " dogru simge=" + (uzerinde == k)); await Task.Delay(900); Not("uzerinde durunca onizleme=" + (onizleme.IsVisible && onizleme.Kimin == k)); Magnify(new Point(-9999, 0)); onizleme.Kapan();
        Pencereler.Kapat(h); await Task.Delay(1500); Not("kapaninca docktan gitti=" + (Bul("KLASIK1") == null));
        await DeneAyar(on);
    }
    // Ada ve barlar: gorunumler uydurma sarkiyla denenir, kullanicinin muzigine dokunulmaz; ses ve parlaklik eski degerine doner
    async Task DeneAda(string on)
    {
        await Task.Delay(4000); double o = Olcek; Not("ada acik=" + (ada != null && ada.IsVisible) + " hal=" + ada.Hal); var gercek = await Task.Run(() => Medya.Oku()); Not("medya okundu=" + (gercek != null) + (gercek != null ? " kapak=" + (gercek.Kapak != null) + " sure=" + gercek.Sure : ""));
        Action<string> cek = s => Ekran(on + s, ada.Left * o, 0, ada.Width * o, ada.Height * o); cek("ada0.png");
        Shot(on + "dock1.png"); var ilkH = hucreler.First(q => q.Sabit != null); Magnify(new Point(ilkH.Kutu.TranslatePoint(new Point(10, 0), row).X, 20)); await Task.Delay(500); Shot(on + "dock2.png"); Ekran(on + "dock-ekran.png", (Width / 2 - 400) * o, (Top + Height - 130) * o, 800 * o, 130 * o); Magnify(new Point(-9999, 0));
        string once = string.Join(",", items.Select(i => i.name)); Surukle(ilkH, ilkH.Kutu.ActualWidth * 1.1); await Task.Delay(400); Shot(on + "dock3.png"); Birak(); await Task.Delay(700); Not("surukle: " + once + " -> " + string.Join(",", items.Select(i => i.name)) + "  dosyada=" + json.Deserialize<List<Item>>(File.ReadAllText(ConfigPath, Encoding.UTF8))[1].name);
        ShowMenu(ItemMenu(hucreler.First(q => q.Sabit != null)), hucreler.First(q => q.Sabit != null).Kutu); await Task.Delay(600); Ekran(on + "menu.png", (Width / 2 - 400) * o, (Top + Height - 400) * o, 800 * o, 400 * o); Activate(); Keys(0x1B); await Task.Delay(300); Not("menu kapandi=" + !menuOpen);
        ada.Zorla = true; var eskiM = ada.M; int n = 0;
        ada.M = null; await Task.Delay(3200); Not("muzik yok: saat dockta=" + SaatDockta + " gorunur=" + clockBox.IsVisible); ada.M = new MedyaBilgi { Baslik = "Deneme", Caliyor = true }; await Task.Delay(1500); Not("muzik var: saat dockta=" + SaatDockta + " gorunur=" + clockBox.IsVisible + " yazi=" + clock.Text + " " + date.Text); Ekran(on + "saat.png", (Width / 2 - 400) * o, (Top + Height - 130) * o, 800 * o, 130 * o); ada.M = null; await Task.Delay(1200); bool erken = SaatDockta; await Task.Delay(2200); Not("muzik durdu: 1 sn sonra=" + erken + " sonra=" + SaatDockta + " gorunur=" + clockBox.IsVisible);
        var tp = hucreler.First(q => q.Kimlik == "tepsi"); Not("dockta wifi hucresi=" + hucreler.Any(q => q.Kimlik == "baglanti")); await OpenTray(tp.Kutu); await Task.Delay(400); Not("tepsi paneli=" + TepsiAcik + " windows simgeleri=" + TepsiMenusuAcik); Ekran(on + "tepsi.png", (Width / 2 - 400) * o, (Top + Height - 420) * o, 800 * o, 420 * o);
        Keys(0x1B); await Task.Delay(2200); if (TepsiMenusuAcik) { await Task.Run(() => PressChevron()); await Task.Delay(1800); } Not("menu kapaninca panel kapandi=" + !TepsiAcik);
        TepsiGoster(tp.Kutu); await Task.Delay(300); Bas(tepsi.Wifi); await Task.Delay(1200); Not("wifi tusu: panel kapandi=" + !TepsiAcik); Ekran(on + "wifi.png", SystemParameters.PrimaryScreenWidth * o - 520, SystemParameters.PrimaryScreenHeight * o - 720, 520, 720); Keys(0x1B); await Task.Delay(500);
        foreach (var h in new[] { AdaHal.Kucuk, AdaHal.Genis, AdaHal.Olay, AdaHal.Serit, AdaHal.Gizli }) foreach (var muzik in new[] { false, true })
        {
            if (muzik && h != AdaHal.Kucuk && h != AdaHal.Genis) continue; ada.M = muzik ? new MedyaBilgi { Baslik = "Sunset Drive, oldukça uzun bir adla", Sanatci = "Ördek Radio", Caliyor = true, Sure = 215, Konum = 72 } : null;
            if (h == AdaHal.Olay) ada.Bildir("\uE83E", "Şarj aleti takıldı", "Pil %80", 60000); ada.ZorlaHal = h; ada.Yaz(); ada.Boyutla(false); await Task.Delay(900); ada.Boyutla(false); await Task.Delay(400); cek("ada-" + (++n) + "-" + h + (muzik ? "-muzik" : "") + ".png"); Not(h + (muzik ? " muzik" : "") + " boyut=" + ada.Govde.ActualWidth.ToString("0") + "x" + ada.Govde.ActualHeight.ToString("0") + " opak=" + ada.Govde.Opacity);
        }
        // Nectar tarzi paneller: Muzik, Kontrol Merkezi, Takvim, Bilgi
        ada.M = new MedyaBilgi { Baslik = "Sunset Drive", Sanatci = "Ördek Radio", Caliyor = true, Sure = 215, Konum = 72 }; ada.ZorlaHal = AdaHal.Genis;
        for (int p = 0; p < 4; p++) { ada.PanelSec(p); ada.Yaz(); await Task.Delay(1500); ada.Boyutla(false); await Task.Delay(400); cek("ada-panel-" + p + ".png"); Not("panel " + p + " boyut=" + ada.Govde.ActualWidth.ToString("0") + "x" + ada.Govde.ActualHeight.ToString("0")); }
        ada.M = null; ada.PanelSec(0); await Task.Delay(900); Not("medya yokken muzik paneli istenince boyut=" + ada.Govde.ActualWidth.ToString("0") + "x" + ada.Govde.ActualHeight.ToString("0") + " (Bilgi olmali)"); ada.PanelSec(-1);
        ada.ZorlaHal = AdaHal.Kucuk; ada.Yaz(); ada.Boyutla(false); await Task.Delay(900); cek("ada-kucuk-hava.png"); IcResim((FrameworkElement)ada.Govde, on + "ada-kucuk-hava-ic.png"); ada.ZorlaHal = AdaHal.Genis; ada.PanelSec(1); await Task.Delay(1300); IcResim((FrameworkElement)ada.Govde, on + "ada-kontrol-ic.png"); ada.PanelSec(-1); ada.ZorlaHal = AdaHal.Kucuk; await Task.Delay(700); Not("kucuk hal hava kodu=" + HavaKod + " derece=" + HavaDerece);
        var r = new Random(7); for (int i = 0; i < 200; i++) { ada.ZorlaHal = (AdaHal)r.Next(5); ada.M = r.Next(2) == 0 ? null : new MedyaBilgi { Baslik = new string('a', r.Next(1, 60)), Caliyor = r.Next(2) == 0, Sure = r.Next(300) }; ada.Yaz(); await Task.Delay(r.Next(5, 70)); }
        ada.ZorlaHal = AdaHal.Kucuk; ada.M = null; await Task.Delay(900); Not("200 hizli gecisten sonra boyut=" + ada.Govde.ActualWidth.ToString("0") + "x" + ada.Govde.ActualHeight.ToString("0"));
        ada.M = eskiM; ada.Zorla = false;
        int v0; bool m0; var c = AnaSes.Bul(); c.Oku(out v0, out m0); Not("ses cikisi=" + c.Ad + " " + v0 + " sessiz=" + m0); Func<string> bar = () => "acik=" + gosterge.Acik + " yazi=" + gosterge.Yazi; Action<string> cekG = s => Ekran(on + s, gosterge.Left * o, gosterge.Top * o, gosterge.Width * o, gosterge.Height * o);
        byte ters = (byte)(v0 >= 2 ? 0xAE : 0xAF), duz = (byte)(v0 >= 2 ? 0xAF : 0xAE); Keys(ters); await Task.Delay(600); Not("ses tusu: " + bar()); cekG("bar-ses.png"); Ekran(on + "bar-windows.png", SystemParameters.PrimaryScreenWidth * o / 2 - 200, SystemParameters.PrimaryScreenHeight * o - 160, 400, 160); Keys(duz); await Task.Delay(400); Not("windows bari gizli=" + WindowsBari.Gizle(o)); AnaSes.Yaz(v0); await Task.Delay(2600); Not("ses bari kapandi=" + !gosterge.Acik + " pencere=" + gosterge.IsVisible);
        KabukHaberi(12, new IntPtr(10 << 16)); await Task.Delay(400); Not("deger degismeden tus: " + bar()); await Task.Delay(2400);
        int p0 = ParlaklikIzci.Oku(); Not("parlaklik=" + p0); if (p0 >= 0) { Parlaklik(p0 > 60 ? p0 - 20 : p0 + 20); await Task.Delay(900); Not("parlaklik: " + bar()); cekG("bar-parlaklik.png"); Parlaklik(p0); await Task.Delay(1200); Not("parlaklik geri=" + (ParlaklikIzci.Oku() == p0)); }
        ayar.ada = false; Degisti(); Not("ada kapatildi=" + (ada == null)); ayar.ada = true; ayar.windowsBariGizle = false; Degisti(); await Task.Delay(800); Not("ada yeniden acildi=" + (ada != null && ada.IsVisible) + " windows bari geri=" + !File.Exists(System.IO.Path.Combine(dir, "windows-bari-eski.txt")));
        AyarAc().Ac(L.T("Ada ve barlar")); await Task.Delay(500); Resimle((FrameworkElement)ayarPenceresi.Content, on + "ayar.png");
        // README icin: ayar sayfalarinin ekrandan gercek goruntusu (gecis animasyonu bitsin diye beklenir)
        ayarPenceresi.Topmost = true; ayarPenceresi.Activate(); var dpi = PresentationSource.FromVisual(ayarPenceresi).CompositionTarget.TransformToDevice.M11;
        foreach (var s in new[] { "Görünüm", "Ada ve barlar", "Sistem" }) { ayarPenceresi.Ac(L.T(s)); await Task.Delay(1500); Ekran(on + "ekran-ayar-" + s.Split(' ')[0] + ".png", ayarPenceresi.Left * dpi, ayarPenceresi.Top * dpi, ayarPenceresi.ActualWidth * dpi, ayarPenceresi.ActualHeight * dpi); }
        ayarPenceresi.Close();
    }
    static void Parlaklik(int v) { using (var a = new System.Management.ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE")) foreach (System.Management.ManagementObject m in a.Get()) m.InvokeMethod("WmiSetBrightness", new object[] { 0u, (byte)v }); }
    async Task DeneAyar(string on)
    {
        Bas(gearButton); await Task.Delay(800); Not("disli ayar penceresini acti=" + (ayarPenceresi != null)); var w = ayarPenceresi; var js = new System.Web.Script.Serialization.JavaScriptSerializer(); Func<string> o = () => js.Serialize(ayar); int n = 0, top = 0;
        foreach (var s in new[] { "Görünüm", "Davranış", "Dock'ta görünenler", "Saat ve hava", "Ada ve barlar", "Sistem" })
        {
            w.Ac(s); await Task.Delay(250); Resimle((FrameworkElement)w.Content, on + "-ayar" + (++n) + ".png"); if (s == "Sistem") break;
            foreach (var a in Cocuk<Border>(w.Sayfa).Where(x => x.Width == 46 && x.Child is Ellipse).ToList()) { top++; var once = o(); SolTik(a); var sonra = o(); await Task.Delay(60); SolTik(a); if (once == sonra || o() != once) Not("ANAHTAR BOZUK " + a.Tag); }
            foreach (var a in Cocuk<Slider>(w.Sayfa).ToList()) { top++; var once = o(); var eski = a.Value; a.Value = a.Maximum; if (o() == once) Not("KAYDIRICI BOZUK " + a.Tag); await Task.Delay(60); a.Value = eski; if (o() != once) Not("KAYDIRICI GERI DONMEDI " + a.Tag); }
        }
        Not("denenen ayar=" + top); var ilk = o();
        ayar.renk = "#F2F4F8"; ayar.yazi = "siyah"; ayar.opaklik = 45; ayar.simge = 40; ayar.vurgu = "#7C5CFF"; Degisti(); await Task.Delay(700); Shot(on + "4.png"); Not("dosyaya yazildi=" + (js.Serialize(Ayar.Oku()) == o()));
        ayar.renk = "#2A1650"; ayar.yazi = "beyaz"; ayar.opaklik = 100; ayar.simge = 30; ayar.tamGenislik = true; Degisti(); await Task.Delay(400); Magnify(new Point(100, 20)); Shot(on + "5.png"); Magnify(new Point(-9999, 0));
        Not(await SehirBul("Ankara")); Not(weather.Text); Sifirla(); await Task.Delay(1500); Not("sifirlandi=" + (o() == js.Serialize(new Ayar())) + " " + weather.Text);
        ayar.otoGizle = true; AutoHide(); Not("oto gizle: gizlendi=" + !shown); ayar.otoGizle = false; AutoHide(); Not("oto gizle kapali: gorunuyor=" + shown); w.Close(); double? s0 = AnaSes.Oku(); Not("ses okundu=" + s0); if (s0.HasValue) { AnaSes.Yaz((int)s0.Value); Not("ses yazma ayni kaldi=" + (AnaSes.Oku() == s0)); } OpenPanel(bar); await Task.Delay(700); Not("ses paneli acildi=" + panel.IsOpen); Resimle((FrameworkElement)panel.Child, on + "6.png"); panel.IsOpen = false;
    }
}
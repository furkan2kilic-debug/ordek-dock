// Dock'un gorunumu: kenara oturan kavisli cam govde, simgeler, yay animasyonlari, surukleyip siralama, menuler.
// Olcu ve oranlar Nectar dock'undan (github.com/kua8/Nectar) alinmistir; kod bu uygulama icin yazilmistir.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

// Gercek yay hareketi: sertlik, sonum, kutle
class Yay : EasingFunctionBase
{
    static DependencyProperty D(string ad) { return DependencyProperty.Register(ad, typeof(double), typeof(Yay), new PropertyMetadata(1.0)); }
    public static readonly DependencyProperty KP = D("K"), CP = D("C"), MP = D("M"), SP = D("Sn");
    public Yay() { EasingMode = EasingMode.EaseIn; }
    protected override Freezable CreateInstanceCore() { return new Yay(); }
    protected override double EaseInCore(double u)
    {
        if (u >= 1) return 1; double k = (double)GetValue(KP), c = (double)GetValue(CP), m = (double)GetValue(MP), t = u * (double)GetValue(SP), w = Math.Sqrt(k / m), z = c / (2 * Math.Sqrt(k * m));
        if (z < 1) { double d = w * Math.Sqrt(1 - z * z); return 1 - Math.Exp(-z * w * t) * (Math.Cos(d * t) + z * w / d * Math.Sin(d * t)); }
        double q = Math.Sqrt(Math.Max(1e-6, z * z - 1)), a = -w * (z - q), b = -w * (z + q); return 1 - (b * Math.Exp(a * t) - a * Math.Exp(b * t)) / (b - a);
    }
    public static DoubleAnimation Yap(double hedef, double k, double c, double m, double sn, double? bas = null, double bekle = 0)
    {
        var y = new Yay(); y.SetValue(KP, k); y.SetValue(CP, c); y.SetValue(MP, m); y.SetValue(SP, sn); return new DoubleAnimation { From = bas, To = hedef, Duration = TimeSpan.FromSeconds(sn), EasingFunction = y, BeginTime = TimeSpan.FromSeconds(bekle) };
    }
    public static DoubleAnimation Simge(double v) { return Yap(v, 500, 38, 1, .35); }
    public static DoubleAnimation Govde(double v) { return Yap(v, 250, 28, .8, .5); }
    public static DoubleAnimation Dizilim(double v, double? bas = null) { return Yap(v, 300, 35, 1, .45, bas); }
}

// Ekran kenarina kavislerle baglanan cam govde. Kavisler kutunun disina tasar.
class Yuzey : FrameworkElement
{
    public bool Ustte; public double Kavis = 13, Kose = 18; public Brush Dolgu = Brushes.Black, Cizgi;
    static readonly Brush parlaAlt = Dondur(new RadialGradientBrush(Color.FromArgb(46, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) { Center = new Point(.5, -.15), GradientOrigin = new Point(.5, -.15), RadiusX = .66, RadiusY = .77 });
    static readonly Brush derinAlt = Dondur(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(15, 255, 255, 255), 0), new GradientStop(Color.FromArgb(0, 255, 255, 255), .45) }, new Point(0, 1), new Point(0, 0)));
    static readonly Brush parlaUst = Dondur(new RadialGradientBrush(Color.FromArgb(46, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) { Center = new Point(.5, 1.15), GradientOrigin = new Point(.5, 1.15), RadiusX = .66, RadiusY = .77 });
    static readonly Brush derinUst = Dondur(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(15, 255, 255, 255), 0), new GradientStop(Color.FromArgb(0, 255, 255, 255), .45) }, new Point(0, 0), new Point(0, 1)));
    public static Brush Isik { get { return parlaAlt; } }
    static Brush Dondur(Brush b) { b.Freeze(); return b; }

    Geometry Sekil(double i)
    {
        double w = ActualWidth, h = ActualHeight, f = Math.Min(Kavis, h / 2), r = Math.Max(0, Math.Min(Kose, Math.Min(w / 2, h - f))), a = Math.Max(0, r - i); var g = new StreamGeometry(); Func<double, double, Point> P = (x, y) => new Point(x, Ustte ? h - y : y);
        SweepDirection sag = Ustte ? SweepDirection.Counterclockwise : SweepDirection.Clockwise, sol = Ustte ? SweepDirection.Clockwise : SweepDirection.Counterclockwise;
        using (var c = g.Open())
        {
            c.BeginFigure(P(f > 0 ? -f : i, h), i == 0, i == 0); if (f > 0) c.ArcTo(P(i, h - f), new Size(f, f), 0, false, sol, true, true); c.LineTo(P(i, r), true, true); c.ArcTo(P(r, i), new Size(a, a), 0, false, sag, true, true);
            c.LineTo(P(w - r, i), true, true); c.ArcTo(P(w - i, r), new Size(a, a), 0, false, sag, true, true); c.LineTo(P(w - i, h - f), true, true); if (f > 0) c.ArcTo(P(w + f, h), new Size(f, f), 0, false, sol, true, true);
        }
        g.Freeze(); return g;
    }
    protected override void OnRender(DrawingContext d)
    {
        if (ActualWidth < 2 || ActualHeight < 2) return; var s = Sekil(0); d.DrawGeometry(Dolgu, null, s);
        d.DrawGeometry(Ustte ? parlaUst : parlaAlt, null, s); d.DrawGeometry(Ustte ? derinUst : derinAlt, null, s);
        if (Cizgi != null) d.DrawGeometry(null, new Pen(Cizgi, 1), Sekil(.5));
    }
}

static class MenuTema
{
    public static void Yukle()
    {
        Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style x:Key='{x:Type ContextMenu}' TargetType='ContextMenu'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='HasDropShadow' Value='False'/><Setter Property='FontFamily' Value='Segoe UI'/><Setter Property='FontSize' Value='13'/><Setter Property='FontWeight' Value='Medium'/><Setter Property='Foreground' Value='White'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'><Border Background='#F51A1A1E' BorderBrush='#26FFFFFF' BorderThickness='1' CornerRadius='12' Padding='6' MinWidth='160'><StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='{x:Type MenuItem}' TargetType='MenuItem'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='Foreground' Value='White'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'><Border x:Name='b' Background='Transparent' CornerRadius='6' Padding='12,7,12,8'><DockPanel><TextBlock x:Name='t' DockPanel.Dock='Right' Text='&#xE73E;' FontFamily='Segoe MDL2 Assets' FontSize='11' Margin='14,2,0,0' VerticalAlignment='Center' Visibility='Collapsed'/><ContentPresenter ContentSource='Header' RecognizesAccessKey='True'/></DockPanel></Border>
 <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#1FFFFFFF'/></Trigger><MultiTrigger><MultiTrigger.Conditions><Condition Property='IsHighlighted' Value='True'/><Condition Property='Tag' Value='kapat'/></MultiTrigger.Conditions><Setter TargetName='b' Property='Background' Value='#EF4444'/></MultiTrigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.35'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'><Border Height='1' Background='#1FFFFFFF' Margin='8,4'/></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>"));
    }
}

partial class DockWindow
{
    Button masaustuDugmesi; double barHedef = double.NaN; readonly TranslateTransform kokKay = new TranslateTransform(); Hucre aday, surukle; double basX; int yeniYer;

    void Render()
    {
        var eski = new Dictionary<string, double>(); foreach (var c in hucreler) eski[c.Kimlik] = Merkez(c); bool ilk = eski.Count == 0;
        row.Children.Clear(); hucreler.Clear(); uzerinde = null;
        if (ayar.baslat) AddCell(new Hucre { Kimlik = "baslat", Ad = L.T("Başlat"), Is = delegate { Keys(0x5B); } }, BaslatSimgesi(), null);
        foreach (var x in items) { var it = x; var c = new Hucre { Kimlik = "s" + it.GetHashCode(), Sabit = it, Ad = it.name }; AddCell(c, Resim(Onbellekten(it)), delegate { ShowMenu(ItemMenu(c), c.Kutu); }); }
        if (ayar.aciklar && sira.Count > 0)
        {
            if (items.Count > 0) Cizgi();
            foreach (var k in sira)
            {
                List<Pencere> l; if (!digerleri.TryGetValue(k, out l) || l.Count == 0) continue;
                var c = new Hucre { Kimlik = "a" + k, Anahtar = k, Ad = UygulamaAdi(l[0]), P = l }; AddCell(c, Resim(AcikSimgesi(l[0])), delegate { ShowMenu(AcikMenu(c), c.Kutu); });
            }
        }
        if (ayar.ekle) AddCell(new Hucre { Kimlik = "ekle", Ad = L.T("Uygulama ekle"), Is = Browse }, new Border { CornerRadius = new CornerRadius(10), Background = Yazi(26), Child = new TextBlock { Text = "", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = Base * .45, Foreground = Yazi(230), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }, null);
        if (ayar.saat || saatDockta || ayar.hava || ayar.sicaklik || ayar.ses || ayar.disli) { Cizgi(); row.Children.Add(info); }
        if (ayar.gizliSimgeler) // masaustu cubugunun hemen solunda
        {
            var ok = new Canvas { Width = 24, Height = 24 }; ok.Children.Add(new Polyline { Points = new PointCollection { new Point(6, 15), new Point(12, 9), new Point(18, 15) }, Stroke = Yazi(230), StrokeThickness = 2.6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
            var t = new Hucre { Kimlik = "tepsi", Ad = ayar.baglanti ? L.T("Wi-Fi, Bluetooth, pil ve simgeler") : L.T("Gizli simgeler") }; t.Is = delegate { if (!trayWasOpen) { var x = OpenTray(t.Kutu); } else if (tepsi != null) tepsi.Kapan(); }; AddCell(t, new Viewbox { Child = ok }, null); t.Gorsel.Width = t.Gorsel.Height = Base * .8; t.Kutu.PreviewMouseLeftButtonDown += delegate { trayWasOpen = TepsiAcik || (DateTime.Now - traySeen).TotalMilliseconds < 350; };
        }
        if (ayar.masaustu) // en sagda ince cubuk
        {
            var md = Flat("", 10, 3.5); md.Background = Yazi(41); md.Width = 7; md.Height = BarH - 28; md.Margin = new Thickness(ayar.gizliSimgeler ? 4 : 14, 0, 8, 0); md.VerticalAlignment = VerticalAlignment.Center; md.ToolTip = Tip(L.T("Masaüstünü göster"));
            md.MouseEnter += delegate { md.Opacity = 1; md.Background = Yazi(115); }; md.MouseLeave += delegate { md.Background = Yazi(41); }; md.Click += delegate { onizleme.Kapan(); MasaustuGoster(); }; masaustuDugmesi = md; row.Children.Add(md);
        }
        SizeBar(); Isaretle(); int n = 0;
        foreach (var c in hucreler)
        {
            double e; if (eski.TryGetValue(c.Kimlik, out e)) { double fark = e - Merkez(c); if (Math.Abs(fark) > .5) c.Yer.BeginAnimation(TranslateTransform.XProperty, Yay.Dizilim(0, fark)); }
            else // yeni simge yerinde buyuyerek belirir
            {
                double bekle = ilk ? .15 + n * .02 : .05; var b = Yay.Yap(1, 400, 25, 1, .5, 0, bekle); c.Pop.ScaleX = c.Pop.ScaleY = 0; c.Pop.BeginAnimation(ScaleTransform.ScaleXProperty, b); c.Pop.BeginAnimation(ScaleTransform.ScaleYProperty, b);
            }
            n++;
        }
        if (IsMouseOver) Magnify(Mouse.GetPosition(row));
    }
    double Merkez(Hucre c) { return c.Kutu.TranslatePoint(new Point(c.Kutu.ActualWidth / 2, 0), (UIElement)Content).X; }

    static FrameworkElement BaslatSimgesi()
    {
        var f = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#4CC2FF"), (Color)ColorConverter.ConvertFromString("#0A6EE0"), new Point(0, 0), new Point(1, 1)); f.Freeze();
        var g = new Canvas { Width = 512, Height = 512 }; for (int i = 0; i < 4; i++) { var r = new Rectangle { Width = 186, Height = 186, RadiusX = 46, RadiusY = 46, Fill = f }; Canvas.SetLeft(r, i % 2 == 0 ? 64 : 262); Canvas.SetTop(r, i < 2 ? 64 : 262); g.Children.Add(r); } return new Viewbox { Child = g };
    }
    void Cizgi() { row.Children.Add(new Border { Width = 1, Height = BarH - 28, Background = Yazi(38), Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }); }
    static Border Resim(ImageSource s) { var b = new Border { Background = s == null ? B("#33808080") : new ImageBrush(s) { Stretch = Stretch.Uniform } }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality); return b; }
    ImageSource Onbellekten(Item it) { var k = it.icon + "|" + it.cmd; ImageSource s; if (!simgeBellegi.TryGetValue(k, out s)) simgeBellegi[k] = s = LoadIcon(it); return s; }

    void AddCell(Hucre c, FrameworkElement gorsel, Action menu)
    {
        gorsel.Width = gorsel.Height = Base; gorsel.HorizontalAlignment = HorizontalAlignment.Center; gorsel.VerticalAlignment = VerticalAlignment.Center; c.Gorsel = gorsel;
        c.Olc = new ScaleTransform(1, 1); c.Kay = new TranslateTransform(); gorsel.RenderTransformOrigin = new Point(.5, .5); gorsel.RenderTransform = new TransformGroup { Children = { c.Olc, c.Kay } };
        var renk = (Color)ColorConverter.ConvertFromString(ayar.vurgu); c.Nokta = new Border { Width = 14, Height = 3, CornerRadius = new CornerRadius(1.5), Background = B(ayar.vurgu), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 1), Opacity = 0, Effect = new DropShadowEffect { Color = renk, BlurRadius = 5, ShadowDepth = 0, Opacity = .9 } };
        c.Uyari = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = B("#FF453A"), BorderBrush = B("#59000000"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 5, 0), Visibility = Visibility.Collapsed };
        c.Pop = new ScaleTransform(1, 1); c.Yer = new TranslateTransform(); var cell = new Grid { Width = Base + 6 + Gap, Height = BarH, Background = Brushes.Transparent, Cursor = Cursors.Hand, RenderTransformOrigin = new Point(.5, .5), RenderTransform = new TransformGroup { Children = { c.Pop, c.Yer } } }; c.Kutu = cell;
        cell.Children.Add(gorsel); cell.Children.Add(c.Nokta); cell.Children.Add(c.Uyari);
        cell.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { Hal(c, 2); if (c.Sabit != null) { aday = c; basX = e.GetPosition(row).X; cell.CaptureMouse(); } };
        cell.MouseMove += delegate(object s, MouseEventArgs e) { if (aday == c && e.LeftButton == MouseButtonState.Pressed) { double dx = e.GetPosition(row).X - basX; if (surukle == c || Math.Abs(dx) > 6) Surukle(c, dx); } };
        cell.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; aday = null; if (surukle == c) { Birak(); cell.ReleaseMouseCapture(); return; } cell.ReleaseMouseCapture(); Hal(c, uzerinde == c ? 1 : 0); if (c.Is != null) c.Is(); else Tikla(c); };
        cell.LostMouseCapture += delegate { aday = null; if (surukle == c) Birak(); };
        cell.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (menu != null) menu(); else ShowMenu(DockMenu(), cell); };
        cell.MouseDown += delegate(object s, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Middle && c.Is == null) { e.Handled = true; YeniAc(c); } };
        hucreler.Add(c); row.Children.Add(cell);
    }

    // Uclardaki hucrelerin yarim boslugu ic boslukla birlestirilir: iki yanda 8 kalir
    void SizeBar()
    {
        row.UpdateLayout(); double w = ayar.tamGenislik ? Width : row.ActualWidth > 0 ? row.ActualWidth + 4 : double.NaN; bar.Kavis = ayar.tamGenislik ? 0 : 13; if (double.IsNaN(w) || Math.Abs(w - barHedef) < .5) return;
        bool ilk = double.IsNaN(barHedef) || !IsLoaded; barHedef = w; if (ilk) { bar.BeginAnimation(WidthProperty, null); bar.Width = w; } else { bar.Width = bar.ActualWidth; bar.BeginAnimation(WidthProperty, Yay.Govde(w)); }
    }

    // 0 bos, 1 fare ustunde, 2 basili, 3 surukleniyor
    void Hal(Hucre c, int hal)
    {
        if (c.Durum == hal) return; c.Durum = hal; double o = hal == 0 ? 1 : hal == 2 ? .95 : ayar.buyutme ? 1 + ayar.buyutmeOrani / 100.0 : 1, y = hal == 0 ? 0 : hal == 3 ? -10 : ayar.buyutme ? -5 : 0;
        c.Olc.BeginAnimation(ScaleTransform.ScaleXProperty, Yay.Simge(o)); c.Olc.BeginAnimation(ScaleTransform.ScaleYProperty, Yay.Simge(o)); c.Kay.BeginAnimation(TranslateTransform.YProperty, Yay.Simge(y)); c.Gorsel.Opacity = hal == 3 ? .8 : 1;
    }

    // Farenin altindaki simge kalkar
    void Magnify(Point p)
    {
        Hucre yakin = null; if (surukle != null) return;
        if (p.X > -9000 && p.Y > -30) foreach (var c in hucreler) { double x = c.Kutu.TranslatePoint(new Point(0, 0), row).X; if (p.X >= x && p.X < x + c.Kutu.ActualWidth) { yakin = c; break; } }
        if (yakin != uzerinde) { if (uzerinde != null) Hal(uzerinde, 0); uzerinde = yakin; uzerindeZaman = DateTime.Now; if (yakin != null) Hal(yakin, 1); }
        if (yakin != null && ayar.etiket && !(onizleme != null && onizleme.IsVisible))
        {
            if (labelText.Text != yakin.Ad) labelText.Text = yakin.Ad; label.Measure(new Size(400, 60)); Canvas.SetLeft(label, Math.Round(Merkez(yakin) - label.DesiredSize.Width / 2)); Canvas.SetTop(label, WinH - BarH - 8 - label.DesiredSize.Height);
            if (label.Visibility != Visibility.Visible) { label.Visibility = Visibility.Visible; label.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))); }
        }
        else label.Visibility = Visibility.Hidden;
    }

    // ---------- surukleyip siralama ----------
    void Surukle(Hucre c, double dx)
    {
        if (surukle == null) { surukle = c; label.Visibility = Visibility.Hidden; onizleme.Kapan(); Panel.SetZIndex(c.Kutu, 10); Hal(c, 3); } c.Yer.BeginAnimation(TranslateTransform.XProperty, null); c.Yer.X = dx;
        var l = hucreler.Where(x => x.Sabit != null).ToList(); int i = l.IndexOf(c); double w = c.Kutu.ActualWidth; yeniYer = Math.Max(0, Math.Min(l.Count - 1, i + (int)Math.Round(dx / w)));
        for (int j = 0; j < l.Count; j++) { if (j == i) continue; double h = j > i && j <= yeniYer ? -w : j < i && j >= yeniYer ? w : 0; if (l[j].Hedef != h) { l[j].Hedef = h; l[j].Yer.BeginAnimation(TranslateTransform.XProperty, Yay.Dizilim(h)); } }
    }
    void Birak()
    {
        var c = surukle; if (c == null) return; surukle = null; int i = items.IndexOf(c.Sabit); uzerinde = null;
        if (i >= 0 && yeniYer != i) { items.RemoveAt(i); items.Insert(Math.Min(yeniYer, items.Count), c.Sabit); Save(); } else { dizilim = null; Esle(); }
    }
}

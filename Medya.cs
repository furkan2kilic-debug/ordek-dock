// Calan medya: Windows'un kendi medya oturumundan okunur (Spotify, Chrome, YouTube…). Ek program gerekmez.
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;

class MedyaBilgi
{
    public string Baslik = "", Sanatci = ""; public bool Caliyor; public double Konum, Sure; public DateTime Zaman = DateTime.UtcNow; public ImageSource Kapak;
    public string Kimlik { get { return Baslik + "\n" + Sanatci; } }
    public double Simdi { get { var k = Konum + (Caliyor ? (DateTime.UtcNow - Zaman).TotalSeconds : 0); return Math.Max(0, Math.Min(Sure, k)); } }
}

static class Medya
{
    static GlobalSystemMediaTransportControlsSessionManager yonetici; static string kapakKimligi; static ImageSource kapak; static int kapakDeneme;

    // Yanit vermeyen bir oynatici adayi kilitleyemesin
    static async Task<T> Sureli<T>(IAsyncOperation<T> o)
    {
        var bitis = DateTime.UtcNow.AddSeconds(3); while (o.Status == AsyncStatus.Started) { if (DateTime.UtcNow > bitis) { o.Cancel(); throw new TimeoutException(); } await Task.Delay(15).ConfigureAwait(false); } return o.GetResults();
    }

    static async Task<GlobalSystemMediaTransportControlsSession> Oturum()
    {
        if (yonetici == null) yonetici = await Sureli(GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).ConfigureAwait(false);
        return yonetici.GetCurrentSession();
    }

    // Oturum yoksa ya da okunamazsa null
    public static async Task<MedyaBilgi> Oku()
    {
        try
        {
            var o = await Oturum().ConfigureAwait(false); if (o == null) return null;
            var p = await Sureli(o.TryGetMediaPropertiesAsync()).ConfigureAwait(false); if (p == null || string.IsNullOrWhiteSpace(p.Title)) return null;
            var m = new MedyaBilgi { Baslik = p.Title.Trim(), Sanatci = (p.Artist ?? "").Trim(), Caliyor = o.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing };
            var z = o.GetTimelineProperties(); m.Sure = (z.EndTime - z.StartTime).TotalSeconds; m.Konum = (z.Position - z.StartTime).TotalSeconds; if (z.LastUpdatedTime.Year > 2000) m.Zaman = z.LastUpdatedTime.UtcDateTime;
            // Tarayicilar kapagi sarki adindan biraz sonra verir: ilk okumalarda yeniden bakilir
            if (m.Kimlik != kapakKimligi) { kapakKimligi = m.Kimlik; kapak = null; kapakDeneme = 0; }
            if (kapakDeneme < 4) { kapakDeneme++; if (p.Thumbnail != null) kapak = await KapakOku(p.Thumbnail).ConfigureAwait(false) ?? kapak; }
            m.Kapak = kapak; return m;
        }
        catch (Exception) { yonetici = null; return null; }
    }

    static async Task<ImageSource> KapakOku(Windows.Storage.Streams.IRandomAccessStreamReference r)
    {
        try
        {
            using (var a = await Sureli(r.OpenReadAsync()).ConfigureAwait(false)) using (var o = new Windows.Storage.Streams.DataReader(a.GetInputStreamAt(0)))
            {
                if (a.Size == 0 || a.Size > 20000000) return null; uint n = await Sureli(o.LoadAsync((uint)a.Size)).ConfigureAwait(false); var v = new byte[n]; o.ReadBytes(v);
                using (var m = new MemoryStream(v)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelHeight = 200; b.StreamSource = m; b.EndInit(); b.Freeze(); return b; }
            }
        }
        catch (Exception) { return null; }
    }

    public static async Task Komut(string k)
    {
        try
        {
            var o = await Oturum().ConfigureAwait(false); if (o == null) return;
            if (k == "onceki") await Sureli(o.TrySkipPreviousAsync()).ConfigureAwait(false); else if (k == "sonraki") await Sureli(o.TrySkipNextAsync()).ConfigureAwait(false); else await Sureli(o.TryTogglePlayPauseAsync()).ConfigureAwait(false);
        }
        catch (Exception) { yonetici = null; }
    }
}

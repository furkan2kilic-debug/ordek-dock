// Wi-Fi ve Bluetooth radyolari: Windows'un kendi Radios API'si ile okunur ve acilip kapatilir (ek program gerekmez).
using System;
using System.Threading.Tasks;
using Windows.Devices.Radios;
using Windows.Foundation;

static class Radyo
{
    // Yanit vermeyen bir cagri adayi kilitleyemesin
    static async Task<T> Bekle<T>(IAsyncOperation<T> o)
    {
        var bitis = DateTime.UtcNow.AddSeconds(4); while (o.Status == AsyncStatus.Started) { if (DateTime.UtcNow > bitis) { o.Cancel(); throw new TimeoutException(); } await Task.Delay(15).ConfigureAwait(false); }
        return o.GetResults();
    }

    static async Task<Radio> Bul(RadioKind tur)
    {
        var liste = await Bekle(Radio.GetRadiosAsync()).ConfigureAwait(false);
        foreach (var r in liste) if (r.Kind == tur) return r;
        return null;
    }

    // Acik mi; radyo yoksa ya da okunamazsa null
    public static async Task<bool?> Durum(bool wifi)
    {
        try { var r = await Bul(wifi ? RadioKind.WiFi : RadioKind.Bluetooth).ConfigureAwait(false); return r == null ? (bool?)null : r.State == RadioState.On; }
        catch (Exception) { return null; }
    }

    // Basarili olursa true
    public static async Task<bool> Ayarla(bool wifi, bool ac)
    {
        try
        {
            if (await Bekle(Radio.RequestAccessAsync()).ConfigureAwait(false) != RadioAccessStatus.Allowed) return false; // izin yoksa hic deneme
            var r = await Bul(wifi ? RadioKind.WiFi : RadioKind.Bluetooth).ConfigureAwait(false); if (r == null) return false;
            return await Bekle(r.SetStateAsync(ac ? RadioState.On : RadioState.Off)).ConfigureAwait(false) == RadioAccessStatus.Allowed;
        }
        catch (Exception) { return false; }
    }
}

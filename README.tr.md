<p align="center">
  <img src="docs/logo.png" width="128" alt="Ördek Dock logosu">
</p>

<h1 align="center">Ördek Dock</h1>

<p align="center">
  Windows 10/11 için macOS tarzı dock ve dinamik ada
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Platform">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/lisans-MIT-2ea44f" alt="MIT lisansı">
  <img src="https://img.shields.io/badge/diller-T%C3%BCrk%C3%A7e%20%7C%20English-orange" alt="Türkçe | English">
</p>

<p align="center">
  <a href="README.md">🇬🇧 English</a> · <b>Türkçe</b>
</p>

---

## Ekran görüntüleri

<p align="center">
  <img src="docs/dock-autohide.gif" width="880" alt="Büyütülmüş pencere dock'u örtünce dock saklanır, ince bir çizgi kalır, fare alta gidince geri gelir"><br>
  <sub>Büyütülmüş pencereler ekranın en altına uzanır; dock kenara çekilip ince bir çizgi bırakır</sub>
</p>

<table>
  <tr>
    <td align="center"><img src="docs/island-music.png" alt="Müzik paneli"><br><sub>Ada – çalan şarkı</sub></td>
    <td align="center"><img src="docs/island-control.png" alt="Denetim Merkezi paneli"><br><sub>Ada – Denetim Merkezi</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/island-calendar.png" alt="Takvim paneli"><br><sub>Ada – takvim</sub></td>
    <td align="center"><img src="docs/dock.png" alt="Dock"><br><sub>Dock</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/volume-bar.png" alt="Ses çubuğu"><br><sub>Dock'un temasında ses çubuğu</sub></td>
  </tr>
</table>

<p align="center">
  <img src="docs/settings.png" width="720" alt="Ayarlar penceresi"><br>
  <sub>Ayarlar</sub>
</p>

<sub>Görüntüler programın İngilizce arayüzünden alındı; Türkçe arayüz aynı düzende.</sub>

## Özellikler

**🧲 Dock**
- Sabitlenmiş uygulamalar ve açık pencereler (CMD, Dosya Gezgini ve ayrı Chrome pencereleri dahil)
- Üstüne gelince yaylı animasyonla büyüyen simgeler, sürükleyerek sıralama
- Canlı pencere önizlemeleri (DWM küçük resimleri)
- Otomatik gizleme; tam ekran oyunlarda her zaman gizli
- Büyütülmüş pencereler ekranın en altına kadar uzanır: dock kenara çekilip ince bir çizgi bırakır, fareyi ekranın altına götürünce geri gelir
- Renk, saydamlık, boyut, köşe yuvarlaklığı ve kenarlık ayarları, ekranı boydan boya kaplayan "görev çubuğu" modu
- İstersen Windows görev çubuğunu gizler; dock kapanınca kendiliğinden geri gelir

**🕒 Sağ taraf**
- Saat ve tarih (12/24 saat, isteğe bağlı saniye)
- Open-Meteo'dan hava durumu ve şehir arama, isteğe bağlı CPU/GPU sıcaklığı
- Ses ve parlaklık düğmeleri
- Gizli tepsi simgeleri, Wi-Fi, Bluetooth, pil ve ses çıkışı seçici (hoparlör, kulaklık…) için "^" paneli

**🏝️ Dinamik ada**
- Ekranın üst ortasında çentik biçiminde durur; küçükken hava durumu, saat ve pili gösterir
- Üstüne gelince büyür; paneller arasında fare tekerleği ya da sayfa noktalarıyla geçersin:
  - **Müzik**: çalan şarkı, kapak, ilerleme; Windows medya denetimleriyle oynat/duraklat/ileri/geri
  - **Denetim Merkezi**: Wi-Fi ve Bluetooth anahtarları, ses ve parlaklık kaydırıcıları
  - **Takvim**: pazartesiyle başlayan ay görünümü
  - **Bilgi**: büyük saat ve tarih, hava durumu, sıcaklıklar, pil durumu
- Şarkı değişince, şarj aleti takılıp çıkınca, pil azalınca ve ses çıkışı değişince kısa bildirim
- Tam ekran yapılmış pencerelerin üstünde ince bir çizgiye küçülebilir

**🔊 Ekran çubukları**
- Dock'un temasında ses ve parlaklık çubuğu; Windows'un kendi açılır penceresini gizleyebilir

**📱 Ördek Live Wallpaper ve PhoneBox ile uyumlu**
- [Ördek Live Wallpaper](https://github.com/furkan2kilic-debug/ordek-live-wallpaper)'ın duvar kağıdı değişince dock onu **PhoneBox**'ın telefon ekranına gönderir (Ayarlar → PhoneBox); telefon masaüstüyle aynı görünür. Ayrıntılar o reponun [PhoneBox bölümünde](https://github.com/furkan2kilic-debug/ordek-live-wallpaper/blob/main/README.tr.md#phonebox-eşleme).

## Kurulum

1. [Son sürümden](https://github.com/furkan2kilic-debug/ordek-dock/releases/latest) **`OrdekDock-v2.0.2-win-x64.zip`** dosyasını indir.
2. İstediğin bir klasöre çıkar (örneğin `Belgeler\Ordek Dock`). Ayarlar bu klasöre kaydedilir.
3. `OrdekDock.exe`'yi çalıştır. İlk açılışta dock, bilgisayarda bulduğu tarayıcıları sabitler; başka uygulamaları kısayollarını üstüne sürükleyerek ekleyebilirsin.

Windows 10 ya da 11 gerekir (.NET Framework 4.8 Windows'ta zaten var). Exe dijital olarak imzalı olmadığı için Windows SmartScreen ilk açılışta uyarabilir: **Ek bilgi → Yine de çalıştır**'a tıkla.

Windows açılınca başlaması için dock'a sağ tıkla ve **Bilgisayar açılınca başlat**'ı işaretle.

## Kaynaktan derleme

Ördek Dock, C# 5 (WPF, .NET Framework 4.8) ile yazıldı ve Windows'la birlikte gelen derleyiciyle (`csc.exe`) derlenir. Visual Studio ya da SDK kurman gerekmez.

```powershell
git clone https://github.com/furkan2kilic-debug/ordek-dock.git
cd ordek-dock
powershell -ExecutionPolicy Bypass -File derle.ps1
.\OrdekDock.exe
```

Derleme betiği `Dil.cs` dosyasını da `sozluk.tsv`'den üretir.

## Kullanım

- **Ayarlar**: dock'un sağındaki dişliye tıkla ya da dock'a sağ tıkla → **Dock ayarları…**
- **Uygulama ekle**: bir kısayolu dock'a sürükle ya da sağ tıkla → **Uygulama ekle…**
- **Kendi kendini test**: `OrdekDock.exe --test-ada <önek>` ayrı bir deneme kopyası açar, adanın bütün hallerini dolaşır, rapor ve ekran görüntüleri yazar.

## Dil

Türkçe ve İngilizce hazır gelir. **Ayarlar → Sistem → Dil** bölümünden değiştirebilirsin; **Otomatik** Windows'un dilini izler. Değişiklik program yeniden başlayınca uygulanır (bunun için bir düğme var).

Kaynakta bütün arayüz metinleri Türkçe yazılır ve `L.T("...")` ile sarılır. Çeviriler `sozluk.tsv` dosyasında, her metin için bir `Türkçe<TAB>English` satırı olarak durur: yeni bir metni çevirmek için bir satır eklemen yeter.

## Gizlilik

- Telemetri, hesap ya da reklam yok.
- Tek ağ isteği hava durumu ve şehir arama için [Open-Meteo](https://open-meteo.com)'ya gider.
- Ayarlar exe'nin yanındaki `ayarlar.json` ve `dock.json` dosyalarında kalır.

## Teşekkürler

Dinamik adanın görünümü [Nectar](https://github.com/kua8/Nectar)'dan esinlenildi. Nectar'ın kodu kullanılmadı; Ördek Dock sıfırdan yazıldı.

Hava durumu verisi: [Open-Meteo](https://open-meteo.com).

Duvar kağıdının eşlendiği telefon ekranı için **PhoneBox**'a teşekkürler. Bu proje PhoneBox ya da Nectar ile bağlantılı değildir.

## Lisans

[MIT](LICENSE)

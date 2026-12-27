<p align="center"><img width="100%" src="galeri/Kavis.png" alt="Kavis — Masaüstün, senin ritminde. Windows x64 için Dock, Çentik ve Revolver."></p>

<p align="center">
  <b><a href="https://github.com/mangasogluhub/Kavis/releases">Windows için indir</a></b>　 ·　 <a href="#galeri">Galeri</a>　 ·　 <a href="OKU.txt">Kullanım kılavuzu</a>　 ·　 <a href="https://github.com/mangasogluhub/Kavis/issues/new/choose">Hata bildir</a>
</p>

## Bir şarkı aç. Sonra masaüstüne bak.

Kavis, müziğin basını, orta ve tiz frekanslarını ekranın kenarlarına taşır. Dock’u istediğin gibi düzenle, bildirimlerini çentikte gör ve uygulamalarını fareyi ekranın öbür ucuna götürmeden aç.

<p align="center"><img src="galeri/Kavis-Dock-0.9.png" width="100%" alt="Kavis 0.9 arşivinden tek sıra Dock"></p>

### Üç hareketle başla

| | |
|:---|:---|
| **Dock** | Boş alana sağ tıkla. **Dock’u düzenle** ile saati, müziği ve uygulamalarını istediğin sıraya taşı. |
| **Çentik** | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>K</kbd> ile ayarları aç. **Çentik** bölümünden müzik tepkisini ve bildirimleri seç. |
| **Revolver** | Ayarlarda etkinleştir. <kbd>Alt</kbd> + **sağ tık** basılıyken imleci hedefine götür ve bırak. İptal için <kbd>Esc</kbd>. |

## Galeri

**Tasarım arşivi** · Dock ve kenar ışıkları 0.9, diğer görseller 1.0 sürümünden. 1.4.3’te bazı menüler değişti. Ayrıntıları görmek için görsellere tıkla.

| Saat tasarımları | Studio Light |
|:---|:---|
| [![Saat stilleri](galeri/Kavis-Saat-1.0.png)](galeri/Kavis-Saat-1.0.png) | [![Studio Light ayarları](galeri/Kavis-Studio-1.0.png)](galeri/Kavis-Studio-1.0.png) |
| **Kenar ışıkları** | **Işık dokuları** |
| [![On ışık modu](galeri/Kavis-Isiklar-0.9.png)](galeri/Kavis-Isiklar-0.9.png) | [![Net, İpek, Duman ve Hayalet](galeri/Kavis-Doku-1.0.png)](galeri/Kavis-Doku-1.0.png) |

Windows x64 · .NET Framework 4.8 · Türkçe · [MIT](LICENSE.txt)

## İlk kez kullanıyorsan

1. [Releases](https://github.com/mangasogluhub/Kavis/releases) bölümünde v1.4.3 yayımlandığında **Kavis-1.4.3-win-x64.zip** dosyasını indir. **Source code** arşivleri yalnızca kaynak kodunu içerir.
2. Önceki sürümü kapat. Mevcut ayarlarını korumak için `%LOCALAPPDATA%\Kavis` klasörünü yedekle. ZIP’i yeni bir klasöre çıkar ve `Kavis.exe` dosyasını çalıştır.
3. İlk açılışta Windows görev çubuğunu görünür bırakabilirsin. **Ctrl + Alt + K** ile ayarları aç.

> **Ön sürüm** · 1.4.3 imzasızdır. SmartScreen uyarısı görebilirsin. Kaynağı doğrulamadan çalıştırma ve Windows korumasını kapatma. Windows 10 22H2 ve Windows 11 üzerinde bu paketin masaüstü testleri henüz tamamlanmadı. [Test kapsamı](TEST.txt)


[Kurulum, kısayollar ve kaldırma](OKU.txt) · [Katkı ve test](CONTRIBUTING.md)

## İzinler ve veriler

- Görev çubuğunu gizleme, Windows tuşu, bildirim erişimi ve dosya taraması isteğe bağlıdır. Görev çubuğu geri gelmezse Kavis’i kapatıp taşınabilir paketteki `Windows-Cubugunu-Geri-Getir.cmd` dosyasını çalıştır.
- Dosya dizini yerelde ad ve yol bilgisi saklar. Ayar yedekleri özel notlar ve yollar içerebilir. Bunları herkese açık hata bildirimlerine ekleme.
- Müzik ışıkları sistem ses çıkışını kullanır. Çevrimiçi şarkı sözlerine izin verirsen sanatçı ve parça adı lrclib.net hizmetine gönderilir.
- **Temizle** aracına elle eklediğin klasörlerin içeriği kalıcı olarak silinebilir. Önemli dosyaları barındıran klasörleri seçme.

## Kaynaktan derleme

Windows x64 üzerinde .NET Framework 4.8, WPF ve Windows sistem meta verileri gerekir. Depo kökünde Komut İstemi’ni aç.

```bat
call Kaynak\build.cmd
```

Çıktı `Kaynak\Kavis.exe` olur. Derleme betiği sistemdeki C# derleyicisini kullanır. Kurtarma betiğini kullanacaksan EXE ile aynı klasöre kopyala. Yerel derlemenin özeti dağıtılan dosyadan farklı olabilir.

## Katkı

[C# kaynakları](Kaynak) · [Katkı rehberi](CONTRIBUTING.md) · [MIT lisansı](LICENSE.txt)

Mangasoglu ve Kavis katkıcıları tarafından geliştiriliyor.

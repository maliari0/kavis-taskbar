<p align="center"><img width="100%" src="galeri/Kavis.png" alt="Kavis — MAKSAT VATANDAŞA HİZMET"></p>

<p align="center">
  <b><a href="https://github.com/mangasogluhub/Kavis/releases">Windows sürümleri</a></b>　 ·　 <a href="#galeri">Galeri</a>　 ·　 <a href="OKU.txt">Kullanım kılavuzu</a>　 ·　 <a href="https://github.com/mangasogluhub/Kavis/issues/new/choose">Hata bildir</a>
</p>

<p align="center">Windows x64　·　C#　·　WPF　·　.NET Framework 4.8　·　Türkçe　·　MIT</p>

> [!NOTE]
> Bu depo, [mangasogluhub/Kavis](https://github.com/mangasogluhub/Kavis) projesinin bir **fork**’udur. Kavis’i Mangasoglu ve Kavis katkıcıları geliştirdi. Buradaki eklemeler 1.4.3 sürümünün üzerine yapıldı. Aşağıdaki indirme bağlantıları özgün projeye aittir ve bu eklemeleri içermez. Eklemeleri denemek için [kaynaktan derle](#kaynaktan-derleme).

## Bu fork’ta eklenenler

| Özellik | Nerede |
|---|---|
| **Açık pencereler ekranı** · Pencereler canlı kartlar olarak dizilir, dock kullanılabilir kalır. Yazınca arama açılır. | Dock’a sağ tık veya **Ayarlar → Dock → Windows tuşu** |
| **Pencereyi diğer ekrana taşıma** · Kartı tutup öbür ekrana bırak. | Açık pencereler ekranı |
| **Ekran köşesi** · Fareyi köşeye götürünce açık pencereler görünür. Kapalı gelir. | **Ayarlar → Dock → Ekran köşesi** |
| **Alt + Tab** · Bütün pencereler Kavis kartlarıyla görünür. Tam ekran oyunlarda Windows’unki çalışır. Kapalı gelir. | **Ayarlar → Dock → Alt + Tab** |
| **Win + V** · Windows pano geçmişi Kavis panelinde: ara, seç, yapıştır. Kavis kopyalananları ayrıca saklamaz. Kapalı gelir. | **Ayarlar → Dock → Win + V** |
| **Bellek tasarrufu** · Ekran kartı yerine işlemciyle çizer, bellek kullanımını yaklaşık yarıya indirir. | **Ayarlar → Dock → Bellek tasarrufu** |
| **Her ekranda dock** · Her ekranın kendi düzeni ve ölçeği olabilir. İstemediğin ekranda dock’u ve Windows çubuğunu kapatabilirsin. | **Ayarlar → Dock** |
| **Dock ölçeği** · Dock’un tamamını %50–130 arasında küçült veya büyüt. | **Ayarlar → Dock** veya <kbd>Ctrl</kbd> + tekerlek |
| **Duvar kâğıdına uyan renk** · Dock rengini duvar kâğıdından alır. | **Ayarlar → Dock → Duvar kâğıdı** |
| **Müzik kutusunda ses** · Tekerlek, çalan uygulamanın sesini değiştirir. | Dock’taki müzik kutusu |

Ayrıca çentik ışığı daha az kaynak kullanır, dock düğmesine ikinci tıklama açtığı paneli kapatır ve kendi dosyasında simgesi olmayan Store uygulamaları gerçek simgesiyle görünür.

Eklemeler Windows 11’de iki ekranla denendi. Windows 10’da denenmedi.

Kavis, **C#** ile yazılmış, **WPF** tabanlı bir masaüstü uygulamasıdır. Windows masaüstünü çalışma biçimine göre düzenlemene yardımcı olur. Uygulamalarını Dock’a sabitle, imlecin etrafındaki Revolver menüsünden kısayol çalıştır veya bir şarkı açıp ekranın kenarlarını müziğe bırak.

![Kavis 0.9 arşivinden tek sıra Dock](galeri/Kavis-Dock-0.9.png)

## Windows uyumluluğu

| Sistem | Test durumu |
|---|---|
| **Windows 11** | Kavis, geliştiricisi tarafından Windows 11’de test edildi. |
| **Windows 10 22H2** | Bu sürümle uyumluluk hedefleniyor. Henüz Windows 10’da test edilmedi. |

## İlk açılış

![ZIP’i indir, tümünü ayıkla ve Kavis.exe’yi aç](galeri/Baslangic.png)

[v1.4.3 sürüm sayfasında](https://github.com/mangasogluhub/Kavis/releases/tag/v1.4.3) **Assets → Kavis-1.4.3-win-x64.zip** dosyasını seç. GitHub’ın otomatik oluşturduğu **Source code** arşivlerinde EXE bulunmaz.

1. Önceki Kavis’i kapat. Güncelliyorsan `%LOCALAPPDATA%\Kavis` klasörünü yedekle.
2. ZIP’in tamamını yeni bir klasöre çıkar. **Kavis.exe** dosyasını aç. Kurulum gerekmez. Kurtarma betiğini EXE’nin yanında tut.
3. İlk denemede Windows görev çubuğunu görünür bırakabilirsin. Arama kısayolunu seç. Ayarlar için <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>K</kbd> kullan.

> [!IMPORTANT]
> 1.4.3 imzasız bir ön sürüm. SmartScreen uyarısı görebilirsin. Kaynağı doğrulamadan çalıştırma ve Windows korumasını kapatma. [Test kapsamı](TEST.txt)

<details>
<summary><b>İndirdiğim ZIP’i nasıl kontrol ederim?</b></summary>

ZIP’i ve SHA256SUMS.txt dosyasını aynı klasöre indir. Bu klasörde PowerShell açıp aşağıdaki komutları çalıştır.

```powershell
(Get-FileHash .\Kavis-1.4.3-win-x64.zip -Algorithm SHA256).Hash
Get-Content .\SHA256SUMS.txt
```

İki satırdaki 64 karakterlik değerleri karşılaştır. Büyük ve küçük harf farkını yok sayabilirsin. Değerler farklıysa dosyayı çalıştırma. Bu kontrol dosya bütünlüğünü sınar. Yayıncı imzası yerine geçmez.

</details>

## Galeri

**Görseller hakkında** · Dock şeridi ve kenar efektleri 0.9 sürümünden. Saat, Studio Light, Denetim ve doku görüntüleri 1.0 arşivinden. Diğer çizimler 1.4.3 özelliklerini anlatan temsili rehberlerdir. Güncel menüler farklı görünebilir.

### Dock ve saat

![Dock hizası ve bölüm sırası için temsili menü](galeri/Dock.png)

Dock’un boş yerine sağ tıkla ve **Dock’u düzenle** seçeneğini aç. Üstteki **Ekle** rafından bir öğeyi sürükleyip bırak. Örneğin saati sola, uygulamaları ortaya ve denetimi sağa koy. Düzenine isim verip kaydet.

| Yapmak istediğin | Hareket |
|---|---|
| Boyutu değiştir | **Bitti** dedikten sonra ayracı yukarı veya aşağı sürükle. |
| Program sabitle | EXE veya LNK dosyasını Dock’un boş yerine bırak. |
| Yeni pencere iste | Uygulama simgesine orta tuşla tıkla. |
| Gizli simgelere ulaş | Sistem bölümündeki yukarı oka bas. Windows çubuğu geçici olarak açılır. Fare üzerindeyken açık kalır. |
| Belgeyi açık uygulamaya taşı | Belgeyi simgenin üstünde beklet. Pencere öne gelince içine bırak. |
| Dosyayı sakla | Raf simgesine bırak. Raftan kaldırmak asıl dosyayı silmez. |

| Saat tasarımları | Studio Light |
|:---|:---|
| ![Saat seçenekleri](galeri/Kavis-Saat-1.0.png) | ![Studio Light ayarları](galeri/Kavis-Studio-1.0.png) |
| **Ayarlar → Saat** bölümünde analog veya dijital tasarımı seç. Rengi, saniyeyi ve tarihi ayarla. | **Ayarlar → Studio Light** bölümünde yüzünü aydınlatmak için renk sıcaklığını ve genişliği değiştir. Çekim için **Tam ekranda açık kalsın** seçeneğini kullan. |

### Revolver

![Revolver kısayol halkasının temsili kullanımı](galeri/Revolver.png)

**Ayarlar → Revolver** anahtarını aç. Varsayılan harekette <kbd>Alt</kbd> ve sağ fare tuşunu basılı tut, imleci bir yuvaya götür ve bırak. <kbd>Esc</kbd> ile vazgeç. Basılı tutmak istemiyorsan **Tıkla ve seç** modunu dene.

- **Program ekle** · Halka ve makrolar bölümünde bir yuva seç. **Uygulama → Listeden seç** ile programı ara. Aynı adlı sonuçlarda dosya yoluna bak. Listede bulamazsan **Gözat** düğmesini kullan.
- **Profiller** · Kurgu programında farklı, masaüstünde farklı bir halka kullanabilirsin. Profili programın EXE adına bağla. Tek veya çift halkada her halka için 4, 6, 8, 10 ya da 12 yuva seçebilirsin.
- **Makro örneği** · Bir yuvayı Makro yap. Sırayla kurgu programını aç, üç saniye bekle, proje klasörünü aç ve Studio Light’ı etkinleştir. Bekleme sırasında Esc kalan adımları iptal eder. Açılan programlar açık kalır.

### Çentik ve müzik

![Bas, orta ve tiz tepkilerini açıklayan temsili çentik](galeri/Centik.png)

**Ayarlar → Çentik → Üst kenara yapıştır** ile çentiği ekran sınırına taşı. Saat ve tarihi ayrı ayrı açabilirsin. İmleci üzerinde bekletince müzik kontrolleri görünür. Tıklayınca oynatıcı açılır. Tekrar tıkla veya Esc ile daralt.

Kavis, varsayılan ses çıkışındaki bas, orta ve tiz enerjisini ölçer. Orta bant vokal dışındaki sesleri de içerir. Frekans verisi alınamazsa çıkış seviyesini kullanmayı dener. Mikrofonu açmaz ve sesi diske kaydetmez.

| Kenar ışıkları | Işık dokuları |
|:---|:---|
| ![On farklı kenar efekti](galeri/Kavis-Isiklar-0.9.png) | ![Net, İpek, Duman ve Hayalet dokuları](galeri/Kavis-Doku-1.0.png) |
| **Işıklar** menüsünde 10 efekt var. Yalnız üst kenar için Dalga veya Kanatlar’ı dene. | Yumuşak bir görünüm için Duman veya Hayalet’i seç. Çentiğin kendi ışıkları ayrıca ayarlanır. |

### Arama ve bildirimler

| ![Arama menüsü rehberi](galeri/Arama.png) | ![Bildirim ayarları rehberi](galeri/Bildirimler.png) |
|:---|:---|
| **Ayarlar → Arama** ile dosya taramasına izin ver. Proje klasörünü seçip **Yenile** ile dizini güncelle. Kısayol başka bir uygulamayla çakışırsa **Kısayollar** sekmesinden değiştir. | **Ayarlar → Bildirimler → İzin iste** ile başla. Windows erişim vermezse deneysel **Görünen bildirimleri yansıt** seçeneğini dene. Bazı bildirimler algılanmayabilir. |

**Çentikte bildirim görmek için** çentiği aç ve **Çentik → Bildirimler → Gösterim** altında Çentik’i seç. Genel bildirim ayarlarında **İkisi** seçeneğiyle ışığı da etkinleştir. Uygulamaya özel ayarlar önceliklidir. **Test et** bir örnek gösterir. Windows erişimini doğrulamak için gerçek bildirim gerekir.

### Denetim ve medya

<img src="galeri/Kavis-Denetim-1.0.png" width="175" align="right" alt="Kavis 1.0 denetim menüsü">

Dock’taki iki anahtar simgesinden Denetim’i aç. Ses ve parlaklığı sürükleyerek veya fare tekerleğiyle ayarla.

- **Ses** · Hoparlöre tıklayarak sessize al. **Denetim ve medya** bölümünde uygulama seslerini ve çıkış cihazını seç.
- **Bağlantı** · Wi-Fi simgesi bağlantıyı değiştirmeyi dener. Yanındaki ok Windows’un ağ panelini açar.
- **Parlaklık** · Desteklenen ekranlarda donanım parlaklığı kullanılır. Donanım erişimi yoksa yazılımsal karartma uygulanır.
- **Şarkı sözleri** · Zamanlı LRC dosyası açabilirsin. Medya denetimlerinin kapsamı kullandığın oynatıcıya bağlıdır.

<br clear="right">

### Çekim, masaüstü ve bakım

**Çekim modu** için Dock’a sağ tıkla. Kavis kendi bildirimlerini susturur, masaüstü simgelerini gizler ve ekranın uyanık kalmasını ister. Windows bildirimlerinin de susacağı garanti edilmez. Kayda girmeden önce kontrol et.

**Masaüstü araçları** bölümünde saat, tarih, not, odak ve su araçlarına ulaşabilirsin.

**Temizle** simgesi veya işlemci ve bellek göstergesi paneli açar. Klasörlerin tahmini boyutunu incele, istemediklerini kapat. Bellek listesi yüksek kullanım gösteren beş uygulamayı alt işlemleriyle gruplar. Kapatmadan önce çalışmanı kaydet.

> [!WARNING]
> Varsayılan Temp temizliği kullanımdaki dosyaları ve son 24 saatte oluşturulan ya da değiştirilenleri atlar. **Elle eklenen etkin klasörlerde 24 saat kuralı yoktur.** Temizle düğmesine bastığında içerik kalıcı olarak silinebilir.

## Kurtarma ve kaldırma

1. **Ayarlar → Genel** bölümünde otomatik başlangıcı kapat. İstersen ayarlarını yedekle.
2. Dock’a sağ tıkla, **Windows çubuğunu geri getir** seçeneğini kullan ve Kavis’ten çık. Gerekirse EXE’nin yanındaki `Windows-Cubugunu-Geri-Getir.cmd` dosyasını çalıştır.
3. Çıkardığın uygulama klasörünü kaldır. `%LOCALAPPDATA%\Kavis` içindeki yerel verileri silersen notları ve ayarları da kaybedersin.

## İzinler ve veriler

- Görev çubuğunu gizleme, Windows tuşu, bildirim erişimi ve dosya taraması isteğe bağlıdır. Görev çubuğu geri gelmezse Kavis’i kapatıp taşınabilir paketteki `Windows-Cubugunu-Geri-Getir.cmd` dosyasını çalıştır.
- Dosya dizini yerelde ad ve yol bilgisi saklar. Ayar yedekleri özel notlar ve yollar içerebilir. Bunları herkese açık hata bildirimlerine ekleme.
- Müzik ışıkları sistem ses çıkışını kullanır. Çevrimiçi şarkı sözlerine izin verirsen sanatçı ve parça adı lrclib.net hizmetine gönderilir.

## Kaynaktan derleme

Windows x64 üzerinde .NET Framework 4.8, WPF ve Windows sistem meta verileri gerekir. Depo kökünde Komut İstemi’ni aç.

```bat
call Kaynak\build.cmd
```

Çıktı `Kaynak\Kavis.exe` olur. Derleme betiği sistemdeki C# derleyicisini kullanır. Kurtarma betiğini kullanacaksan EXE ile aynı klasöre kopyala. Yerel derlemenin özeti dağıtılan dosyadan farklı olabilir.

## Katkı

[C# kaynakları](Kaynak) · [Katkı rehberi](CONTRIBUTING.md) · [MIT lisansı](LICENSE.txt)

Mangasoglu ve Kavis katkıcıları tarafından geliştiriliyor.

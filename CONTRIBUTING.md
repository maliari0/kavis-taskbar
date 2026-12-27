# Kavis’e katkı

Hata için Issues bölümündeki şablonu kullan. Sürümü, Windows derlemeni, ekran ölçeğini ve sorunu tekrarlayan en kısa adımları paylaş. Kişisel dosyaları, bildirimleri ve günlükleri paylaşmadan önce ayıkla.

Her değişiklik için ayrı dal aç. Mevcut ayarlarla uyumluluğu koru. Pull request açıklamasında neyi değiştirdiğini, hangi ortamda sınadığını ve deneyemediğin durumları yaz.

## Windows kontrolü

Önce README’deki adımlarla derle. Açık çalışmalarını kaydet ve Kavis’i kapat. Testler masaüstüyle etkileşir. Ayrı bir Windows test hesabında, yeni ve yazılabilir bir klasörde yalnızca derlediğin Kavis.exe ile PowerShell’den çalıştır.

```powershell
Start-Process .\Kavis.exe -ArgumentList '--test' -Wait
Get-Content .\test.log
```

Günlükte COMPLETED satırını, hataları ve SKIP kayıtlarını kontrol et. Atlanan kontrolleri başarılı sayma. Test hesabının verilerini depoya ekleme. GitHub Actions yalnızca derlemeyi ve dosya sürümünü denetler.

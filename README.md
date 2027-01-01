# Street Kings

48 karakterli, 4'e 4 sokak futbolu oyunu. Android uygulamasıdır; Unity ya da lisans gerekmez. İnternetsiz oynanır.

## APK ve AAB'yi indirme
1. **Actions** sekmesinde en üstteki yeşil **APK ve AAB Derle** çalışmasını açın.
2. Sayfanın altındaki **Artifacts** bölümünden `StreetKings-apk` dosyasını indirin.
3. İnen ZIP'i açıp içindeki `StreetKings.apk` dosyasını kurun. Telefon sorarsa "bilinmeyen kaynak" iznini verin.

Dosyalar GitHub'da 90 gün kalır. Yenisini üretmek için **Run workflow** düğmesine basın.

## Kontroller
| | Top sizdeyken | Top rakipteyken |
|---|---|---|
| Sol joystick | Koşma yönü | Koşma yönü |
| Şut | Basılı tutunca güçlenir | Kayarak müdahale |
| Pas | Pas | Müdahale |
| Çalım | Yöne ve duruma göre çalım | |
| Depar | Hızlanma | Hızlanma |
| Güç | Dolunca özel güç | |

## Play Store
Varsayılan çıktı test anahtarıyla imzalanır. APK telefona kurulur, fakat Play Store bu AAB'yi kabul etmez. Kendi anahtarınız için Settings > Secrets and variables > Actions bölümüne `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEY_ALIAS` ve `ANDROID_KEY_PASS` ekleyin. Repo herkese açıktır; anahtarı ya da şifreyi dosyalara yazmayın.

Test anahtarı GitHub önbelleğinde durur ve uzun süre kullanılmazsa silinebilir. O zaman yeni APK'yı kurmadan önce eskisini kaldırmanız gerekir.

## Bilinen sınırlar
- Düşmeler hazır animasyondur; serbest fizik (ragdoll) yoktur.
- Karakterler doku yerine köşe renkleriyle boyanır; 4K doku yoktur. Maçta sadeleştirilmiş modeller kullanılır.

## Klasörler
- `oyun/`: oyunun kaynağı (three.js) ve karakter, animasyon, ses dosyaları
- `app/`: Android uygulaması
- `unity/`: önceki Unity projesi, arşiv olarak duruyor

Yazı tipi: Barlow Condensed (SIL OFL 1.1, `oyun/www/f/OFL.txt`).

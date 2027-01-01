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

## Market, online maç ve liderlik
- **Market:** maç oynayarak kazanılan jetonla top, saha, gol efekti ve sevinç alınır. Gerçek para yoktur. Jetonlar telefonda durur; uygulama silinirse gider.
- **Online:** rakip arama ya da 4 haneli oda koduyla arkadaşla maç. Maçı iki oyuncudan birinin telefonu hesaplar.
- **Liderlik:** rakip aramayla oynanan maçlar puan verir, oda maçları vermez. Aynı iki oyuncu günde en çok 3 puanlı maç yapabilir.

Online maç ve liderlik için bir sunucu gerekir (aşağıda). `oyun/www/sunucu.json` içindeki adres boşken uygulama bu ekranlarda henüz açık olmadığını yazar.

### Sunucuyu kurma (Ubuntu/Debian VPS)
```
curl -fsSL https://raw.githubusercontent.com/feritbycn/sokak/main/oyun/sunucu/kur.sh -o kur.sh
sudo bash kur.sh
```
Alan adı gerekmez. Kendi alan adınız varsa `sudo bash kur.sh oyun.siteniz.com` yazın. Betik sonunda `wss://...` ile başlayan adresi verir. O adresi `oyun/www/sunucu.json` dosyasına yazıp gönderince GitHub yeni APK'yı üretir.

80 ya da 443 portunda başka bir program (nginx gibi) varsa betik ona dokunmadan durur. O zaman `/opt/streetkings/sunucu.cjs` dosyasını elle servis yapın ve o programdan WebSocket isteklerini `127.0.0.1:8787` adresine yönlendirin; `X-Forwarded-For` başlığını da iletin.

Oyuncu kayıtları `/var/lib/streetkings/oyuncular.json` içindedir; yedeğini alın.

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

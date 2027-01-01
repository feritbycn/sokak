# Street Kings – 3D karakter ve animasyon paketi

## Kurulum
1. ZIP'i açın. Unity Hub > Add project from disk ile `StreetKings_Unity` klasörünü seçin (Unity 2022.3 LTS veya Unity 6).
2. Açılışta "Şimdi kur" deyin. Pencere gelmezse: **Street Kings > Projeyi Kur (hepsi)**.
3. Bitince Console'da doğrulama sonucu çıkar; kopyası proje kökündeki `StreetKingsDogrulama.txt` dosyasındadır.
4. `Assets/Scenes/CharacterSelect` sahnesini açıp Play'e basın.

Animator Controller, malzeme, prefab ve sahne dosyaları bu kurulum adımında üretilir; ZIP'te hazır gelmez.

### Mevcut oyununuza ekleme
Önce oyununuzu yedekleyin. `Assets` içindeki klasörleri projenizin `Assets` klasörüne kopyalayın, sonra menüden kurun. Kodlar `StreetKings` ad alanındadır. Aynı adlı dosyanız varsa üzerine yazmayın. URP ve Built-in kullanımı otomatik algılanır. Yalnızca eski "Input Manager" ile çalışır: Player Settings > Active Input Handling "Both" veya "Old" olmalı.

## Kontroller
Dokunmatik: joystick, ŞUT (basılı tut: güç), PAS, ÇALIM, GÜÇ, DEPAR, SAVUN. Topa sahip değilken PAS müdahale, ŞUT kayarak müdahale yapar. SAVUN + ŞUT falso, SAVUN + PAS havadan pas.
Klavye: WASD, J, K, L, I, Shift, Space, Q.

## Test araçları
- **Street Kings > Doğrula**: 48 avatar, LOD, malzeme ve boş Motion denetimi.
- **Street Kings > Kendi kendine oynayan test maçı**: 90 saniye sonra FPS, temassız vuruş, ayak kilidi ve iç içe geçme raporu yazar. Aynı rapor Android'de de `persistentDataPath/StreetKingsRapor.txt` olarak oluşur.

## Kaynaklar
`AnimasyonKaynaklari` hareketlerin Blender/Python kaynağıdır. Karakterler sizin ZIP'inizden, hareketler ve dokular bu proje için üretildi; dış animasyon kullanılmadı.

## GitHub'da APK ve AAB üretme
Actions > **APK ve AAB Derle**. Önce Settings > Secrets and variables > Actions bölümüne şunları ekleyin:
- `UNITY_LICENSE` (`.ulf` dosyasının içeriği), `UNITY_EMAIL`, `UNITY_PASSWORD`
- Play Store için ayrıca: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASS`

Bu sırları hiçbir dosyaya yazmayın; repo herkese açıktır. İmza anahtarı yoksa çıktı test anahtarıyla imzalanır: telefona kurulur, Play Store kabul etmez.

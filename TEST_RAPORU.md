# Test raporu

İşaretler: **[x]** burada ölçüldü ve geçti · **[~]** yazıldı, bir kısmı ölçüldü, Unity'de denenmedi · **[ ]** yapılmadı

| Durum | Madde | Dayanak |
|---|---|---|
| [~] | 48 karakter oyuna aktarıldı | 48 FBX üretildi, geri içe alındı: her birinde 4 LOD ve 26 kemik. Unity içe aktarımı ve Humanoid avatar denenmedi. Sizin oyununuza eklenmedi, çünkü proje gelmedi. |
| [~] | Bütün karakterler animasyon oynatabiliyor | 48 karakterin son FBX'i Blender'da 10 farklı hareketi oynattı. Unity Humanoid aktarımı denenmedi. |
| [~] | T-Pose/A-Pose kalmıyor | 181 klip dolu; boş klip yok. Controller Unity'de kurulunca "Doğrula" boş Motion arar. |
| [x] | Ayaklar kaymıyor (klip düzeyi) | Bilinçli kayma klipleri dışında en fazla 2,0 cm. Oyun içi değer `MatchProbe` ile ölçülmeli. |
| [~] | Top karaktere yapışmıyor | Top hiçbir kodda alt nesne yapılmıyor; temaslar arasında serbest Rigidbody. Maçta denenmedi. |
| [~] | Temas etmeden şut yok | Kod, temas anında uzaklık 17 cm'den büyükse vuruşu iptal ediyor. 4.320 motor testinde planlanan temas noktası topla örtüştü. Maçta denenmedi. |
| [x] | Dizler doğal bükülüyor | 181 klipte ters bükülme 0. |
| [x] | Çalımlar gerçek hareketlerle | 23 çalımın hepsi iskelet hareketi. Blender önizlemesinde tek tek bakıldı. |
| [~] | Futbolcular iç içe geçmiyor | Kapsül çarpışması ve ayrışma kodu var. Kol ve bacak seviyesinde geçişler olabilir. Denenmedi. |
| [~] | Kaleci gerçek kurtarış yapıyor | El topa ulaşmazsa kurtarış sayılmıyor. Maçta denenmedi. |
| [x] | Özel güçlerin ayrı animasyonu var | 5 ayrı klip. Efekt ve kamera kodu Unity'de görülmedi. |
| [~] | Gol sevinçleri çalışıyor | 14 klip hazır, akış kodu yazıldı, maçta denenmedi. |
| [~] | Geçişlerde sıçrama yok | Klip içleri ölçüldü: döngü sonu farkı 2 dereceden az. 4 klipte (uçarak kafa, alt köşe sağ/sol, ikinci hamle) kısa hızlı kol hareketi var. Klipler arası geçiş Unity'de bakılmalı. |
| [~] | Parçalar ayrılmıyor | 48 karakterde ağırlık toplamları eksiksiz. Önizlemelerde ayrılma görülmedi. |
| [ ] | Mevcut oyun özellikleri korunuyor | Oyun projesi gelmediği için kontrol edilemedi. |
| [ ] | Android performansı | Cihaz ve Unity yok. `MatchProbe` cihazda FPS raporu yazar. |

## Diğer ölçümler
- 181 FBX geri okundu, kaynakla en büyük fark 0,06 mm.
- C# kodu Unity API'sinin elle yazılmış bir taklidine karşı derlendi. Gerçek Unity derlemesi değildir; API farkı çıkabilir.
- Aynı taklitle IK, top tahmini ve hareket motoru çalıştırıldı, geçti.
- Son FBX'lerde 48 karakter × 10 hareket yüzey düzeyinde ölçüldü. Zemin altına girme: koşu, şut ve takla 1 cm'den az, kayarak müdahale en fazla 1,5 cm, röveşata en fazla 2,5 cm. **Kalan kusur:** kaleci yan düşüşünde omuz ortalama 2,8 cm, en fazla 4,9 cm (Ren) zemine giriyor.

## İstenenden farklı olanlar
- **Animation Rigging paketi** kullanılmadı; IK kendi kodumuzla yapılıyor.
- **Root Motion** Animator'dan değil, kliplerden çıkarılan yörünge verisinden uygulanıyor. Böylece çift yer değiştirme olmuyor.
- **Parmaklar:** modellerin elleri tek parça eldiven biçiminde. Parmaklar için tek kemik ve ayrı başparmak kemiği eklendi; beş parmak yok.
- **Yüz:** yüz topolojisi yeniden modellenmedi. LOD0'da yumuşatma ve ten dokusu eklendi, mimik yok.
- **4K dokular** beş malzeme türü için ortak ve döşenebilir. Karakter başına özel 4K doku yok. Android'de 2K'ya iner.
- **Animasyonlar** elle tanımlanmış anahtar pozlar ve prosedürel koşudur; hareket yakalama değildir.
- Oyuncu hız/güç değerleri beden ölçüsü ve mevkiden türetilmiş başlangıç değerleridir.
- Özel güç sistemi yenidir; sizdeki mevcut sistemle birleştirilmedi.

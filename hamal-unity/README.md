# HAMAL

Nakliyeci olduğun bir fizik oyunu: eşyayı kamyonetten iki elinle alır, dar apartman merdiveninden çıkarır, dairedeki yerine koyarsın. Unity 6 (6000.0) ile yazıldı.

## Açma

1. Unity Hub → **Add project from disk** → bu `hamal-unity` klasörü. Sürüm sorarsa bir Unity 6 (6000.0 LTS) seç.
2. Üst menüden **Hamal → Oynat**. Sahneye elle bir şey koymak gerekmez.
3. Sürüm almak için: **Hamal → Windows sürümü al** ya da **Android APK al**.

## Kontroller

| | |
|---|---|
| Yürü / koş | WASD / Shift (elinde eşya varken Shift yavaşlatır) |
| Tut | Tutulacak yere bak, E (ilk el); öbür yere bak, yine E (ikinci el, kaldırır). Vazgeçmek için S |
| Kapıyı, pencereyi aç / kapat | Elin boşken bak, E |
| Eğilerek yavaşça bırak | E (bir kez; eğilirken ikinci basış eşyayı düşürür) |
| Dinlen | G (eşyayla da, merdivende de) |
| Eşyayı kaldır / indir | Boşluk / sol Ctrl ya da tekerlek |
| Eşyayı çevir | Sağ tık + fare; Q R Z X C çeyrek tur, T düzelt |
| Eşyayla dönme | Fare yalnızca kamerayı çevirir; adam W ile ilerlerken baktığın yöne döner |
| Omzuna ya da sırtına al | B (koli, sandalye, tabure, komodin, mikrodalga omza; çamaşır makinesi sırta); bırakmak için E |
| Başını uzat (birinci şahıs) | Sol Alt + fare |
| Çırağı çağır | F (elinde eşya varsa önce onu yerine koyar; ikinci F: olduğu yere bırakıp gelir) |
| Usta ile çırak arasında geç | Tab (eşyayı ikiniz tutarken de olur) |
| Yerdeki eşyayı it | Elin boşken eşyaya doğru yürümeyi sürdür |
| Birinci / üçüncü şahıs | V |
| Serbest kamera | K; WASD uçar, Boşluk / Ctrl yükselip alçalır, Shift hızlanır, H yazıları gizler |
| Ek görevi geri çevir | N |
| Duraklat | Esc |

Dokunmatik ekranda aynı işlevler ekran düğmeleriyle çalışır.

## İçinde ne var

- **Gerçek taşıma:** her el eşyaya ayrı kuvvet uygular. Ağır eşya sarkar, sürünür, elden kayar; dayanıklılık yüke göre tükenir. Çırak öbür uçtan tutunca yük bölünür.
- **Tutma noktaları:** her eşyanın 24 duruşu için elin gerçekten kavrayabileceği kenar, alt yüz ve kulplar modelden önceden bulunur (`Resources/Grips.bytes`).
- **Tutma yerini seç:** bakılan eşyada tutulabilecek yerler nokta olarak görünür. Sağdaki yeri sağ el, soldakini sol el tutar; ikinci el için yalnızca yetişilen yerler kalır. Düz, çıkıntısız yüzeyden tutulmaz. İkinci el seçilirken adamın yanından bakan küçük bir görüntü elin tam nereyi kavrayacağını gösterir.
- **Saksı:** yalnızca saksı kısmından tutulur, yapraklarından tutulmaz; dalların yüze geldiği ve baş aşağı duruşlar atlanır.
- **Kapı ve pencereler:** apartman kapısı kendiliğinden açılmaz; oyuncu açar, kapatana kadar açık kalır. Çırak kapalı kapının önünde bekler. Dairenin dört penceresi ve merdiven pencereleri içeriden tek tek açılır; açık pencereden eşya düşmez. Komşu dairelerin pencereleri sabittir.
- **Yol tarifi:** çırak (ya da çırağı yönetirken usta) eşya takılacaksa "az sağa", "az geri" diye seslenir. Duvara sıkıştırılırsa kızar.
- **Çalışkan çırak:** sen ağır eşyayla uğraşırken küçük eşyaları kendisi yerine taşır.
- **Kolay teslim:** eşyayı yeşil yerin yaklaşık bir metre yakınına bırakmak yeter; yönü ne olursa olsun kendisi yerleşir.
- **Ek görevler:** 2. günden sonra ev sahibi evdeki bir eşyayı başka odaya taşımanı ister, ayrıca öder.
- **Bölüm seç (deneme):** ana menüde 12 bölümün hepsi açıktır; burada oynamak kaydı değiştirmez.
- **Denge:** taşıyan kişi eşya ağırlaştıkça sırtını geriye yaslar; sırtta taşırken öne eğilir.
- **Bel ağrısı:** ağır yük taşırken beli ağrır ve yavaşlar; eli boşken ağrımaz, kalan ağrı çabuk geçer. Dinlenmeden de gidilebilir.
- **Bel zorlanması uyarısı:** oyun, ellerin o anda uyguladığı kuvvetten bele binen yükü hesaplar (ağırlık, eşyanın gövdeden uzaklığı, eğilme, merdiven, bükülme, sıkışan eşyayı zorlama, yorgunluk). Güvenli sınır aşılınca adamın belinde işaret yanar; solda nedeni ve ne yapılacağı yazar. Yardım eden çırağın da beli zorlanır. Omuz, sırt ve ikinci kişi yükü gerçekten azaltır. Hesap `Core/Strain.cs` içindedir.
- **Ev sahipleri:** her işte beş kadından biri evdedir: Elif aceleci, Pelin pazarlıkçı, Ayla duygusal, Nermin titiz, Müzeyyen sıcakkanlı. Hamalı dairenin iç kapısında karşılar, odayı önden gidip gösterir, uzaktan izler, ara sıra yaklaşır, büyük eşyada kapıyı tutar ve yoldan çekilir. Eşya konunca beğenir ya da "biraz sola" der; temiz işte sarılıp su veya tatlı verir (güç gelir, bel ağrısı azalır). Duvara yaklaşınca gerilir, çiziği eğilip inceler, düşen eşyada önce "iyi misin?" diye sorar.
- **Ev sahibinin hafızası:** ilk çizikte uyarır, üçüncüde sabrı taşar; öfkesi zamanla geçer. Replikler `Core/HostLines.cs` içindedir (kadın başına 22 olay, olay başına 6 İngilizce replik); kararlar `HostBrain.cs`, duygular `HostMind.cs`, duruşlar `Acting.cs`.
- **Pazarlık:** iş sonunda gün boyu yaşananları sayar (çizik, düşme, duvar, kırılan) ve ücreti ona göre kırmaya çalışır: kabul et, orta yolu bul ya da diret. Tertemiz günde tam öder; yalnızca Pelin yine de şansını dener.
- **Hasar:** sert düşen koli gerçekten ezilir; temas uyarısı değen tarafı ve ne yapılacağını yazar.
- **Her işte yeni bina:** kat, daire planı, merdiven ve eşya listesi üretilir; her eşyanın o binadan geçtiği önceden denetlenir.
- **Döşeli evler:** günün üç işinden biri dayalı döşeli bir evdedir (teklifte "Furnished / Döşeli ev"): koltuk, televizyon, yatak, gardırop, yemek masası, buzdolabı, banyo eşyası, tablolar. Eşyalar yerinden oynamaz, çarpınca zarar yazılır; yeşil yerlerin önü ve yollar açık kalır, taşınan eşyanın aynısı evde bulunmaz. Yerleşim `Core/Furnisher.cs`, modeller `Core/HomeModels.cs`.
- **Pişen yemek:** her gün bir evde ocakta yemek vardır ("Cooking / Yemek pişiyor"): kuru fasulye, mercimek çorbası, köfte ya da menemen. Tencere buhar, tava duman çıkarır, mutfakta pus birikir; mutfak penceresi açılınca dağılır (`Core/Cooking.cs`, `Runtime/Stove.cs`).
- **Şirket:** iş teklifleri, eşya hasarı kesintisi, ün, 8 dalda geliştirme.
- **Zorluklar:** gece, yağmur, acele iş, kedi, elektrik kesintisi, evden taşıma.
- **İnsanlar:** iskeletli hazır model; eller tuttuğu yüzeye, ayaklar basamağa uzanır; göz kırpma ve zorlanma ifadesi var.
- Oyun dili İngilizcedir; ayarlardan Türkçe seçilebilir. Otomatik kayıt.

## Unity açmadan denetim

```bash
cd "Tools~/CoreTests" && dotnet run
```
Yalnızca ev sahibi (replikler, duygular, duruşlar, benzetilmiş taşınma günleri):

```bash
cd "Tools~/CoreTests" && dotnet run -- host
```
Yalnızca eşya fiziği ve bel yükü (her eşyanın yük tablosunu da yazar):

```bash
cd "Tools~/CoreTests" && dotnet run -- back
```
Yalnızca döşeli evler ve pişen yemek:

```bash
cd "Tools~/CoreTests" && dotnet run -- home
```
Tutma noktalarını yeniden bulmak (eşya modeli değişince):

```bash
cd "Tools~/CoreTests" && dotnet run -- grips
```
Yalnızca bir eşya için (ötekiler olduğu gibi kalır):

```bash
cd "Tools~/CoreTests" && dotnet run -- grips plant
```
```bash
python3 "Tools~/ShaderCheck/check.py" "<Unity>/Editor/Data/CGIncludes"
```
```bash
cd "Tools~/Preview" && npm install && ./look.sh street entry night
```

Döşeli evi ve ocağı görmek için: `EV=box,books YEMEK=3 ./look.sh living bedroom ocak` (EV: taşınan eşyalar, YEMEK: 1-4).

Sonuncusu oyunun ağlarını tarayıcıda çizer; `Goruntuler~` içindeki resimler bundan alındı. Unity'nin ışığıyla birebir aynı değildir.

## Kaynaklar

İnsan modeli, kıyafet ve dokular MakeHuman'dan (CC0), npm'deki `ara3d-data` 1.4.0 paketi aracılığıyla alındı ve `Tools~/Humans/build.py` ile işlendi. Kanepe, koltuk, sandalye, sehpa, raf, saksı, tablo gibi hazır eşya modelleri Poly Haven'dan (CC0), npm'deki `fitout-assets` 1.2.0 paketi aracılığıyla alındı ve `Tools~/Models/build.mjs` ile işlendi. Diğer bütün modeller, desenler ve sesler kodla üretilir.

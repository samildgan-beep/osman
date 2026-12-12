# Ay Kılıcı (10 sn, pixel art aksiyon, 9:16)

**Hikâye:** Ay ışığından güç alan bir şövalye, içi ateşle çatlamış taş bir devi yener.
**Teknik:** Bir piksel 4x4 (270x480 ızgara, 1080x1920 çıktı), 30 fps. Önceki videonun piksellerinin yarısı boyutunda.
**Renk mantığı:** İyi taraf ay ışığı (soluk beyaz ve camgöbeği kılıç), kötü taraf köz (devin turuncu çatlakları ve gözleri). Gökyüzü gece mavisi, ufukta toz kehribarı.
**İmza öğe:** Ay ışığıyla dolan kılıç ve onun gökten bıraktığı dalış izi.

| Zaman | Kamera | Aksiyon | Ses |
|---|---|---|---|
| 0:00–1:5 | Alt açı, geniş; dev kadrajdan taşıyor | Devin gözleri ve çatlakları yanıyor. Kahraman yukarıdan düşüp toz kaldırarak iniyor. | Alçak uğultu, iniş darbesi |
| 1:5–3:5 | Yan, geniş | Dev yumruğunu kaldırıp yere vuruyor. Kahraman hayalet izler bırakarak kaçıyor. Zemin çatlıyor, moloz uçuşuyor. | Taş gıcırtısı, büyük darbe, moloz |
| 3:5–5:5 | Takip eden kamera, yukarı pan | Kahraman koşup yumruğa sıçrıyor, devin kolundan omzuna tırmanıyor. Kafaya 3 kılıç darbesi: kıvılcımlar, beyaz vuruş anları, kopan taşlar. | Taşta ayak sesleri, 3 metal çınlama |
| 5:5–7:0 | Yakın çekim (portre) | Kahramanın yüzü ve dev ay. Aydan kılıca ışık akıyor, kılıç parlıyor, gözde bir ışıltı. | Neredeyse sessiz, yükselen şarj tonu |
| 7:0–8:5 | Yukarı tilt, ardından dalış | Gökyüzüne sıçrayış, tepede kılıç havada, ardından aşağı dalış. Ekran bir kare beyaz parlıyor, şok dalgası çıkıyor, çatlaklar bütün devi sarıyor. | Sıçrayış, dalış, en büyük darbe ve çatırtı |
| 8:5–10:0 | Geniş | Dev yüzlerce taş parçasına ayrılıp çöküyor, toz bulutu kalkıyor. Kahraman yere inip doğruluyor. Son kareler sakin. | Gürleme, her parçanın yere düşme sesi, sessizlik |

## Yapay zekâ video araçları için promptlar (EN)

1. `16-bit pixel art, low-angle wide shot, colossal stone golem with glowing ember cracks and burning eyes towering at night under a full moon, small armored knight with red cape drops from the sky and lands in a burst of dust, crisp pixels, no anti-aliasing, vertical 9:16`
2. `16-bit pixel art, side view, stone golem raises its giant fist and slams the ground, knight dashes away leaving cyan afterimages, cracking stone floor, flying debris, screen shake, vertical 9:16`
3. `16-bit pixel art, tracking shot, knight sprints up the golem's slanted stone arm and leaps to its head, three fast sword slashes with white smear arcs and sparks, stone chips flying, vertical 9:16`
4. `16-bit pixel art, close-up portrait of a knight in a steel helmet with red plume, huge full moon behind, moonlight particles stream into an upright sword that starts to glow pale cyan, eye glint, wind, vertical 9:16`
5. `16-bit pixel art, knight leaps high into the night sky, then dives straight down with the glowing sword leaving a moonlight streak, impact on the golem's head with a white flash and shockwave ring, glowing cracks spread across the golem, vertical 9:16`
6. `16-bit pixel art, wide shot, the golem shatters into hundreds of stone blocks that rain down, dust cloud, knight lands and rises in front of the rubble, moon above, calm ending, vertical 9:16`

## Yeniden üretmek

```
python3 render.py ay_kilici.mp4       # tam video
python3 render.py --png 64 150 238    # tek kareler
```

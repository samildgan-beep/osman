# Vaazlarım

Türkçe ve Arapça karışık vaaz metinlerini erkek sesiyle, baştan sona okuyan
iOS ve Android uygulaması.

- Word (.docx, .doc), .txt dosyası ya da yapıştırılan metin; web sitesinde PDF de
- İstenen sayfadan ya da paragraftan başlatma
- 1×, 1,25×, 1,5×, 1,75×, 2× hız
- Vaaz üslubuyla yaklaşık süre tahmini
- Arka planda ve kilit ekranında çalma, kaldığı yeri hatırlama
- İnternetsiz çalışır; metinler telefondan çıkmaz

## Web sitesi

`docs/` klasörü, aynı işi tarayıcıda yapan sitedir. GitHub Pages ile yayınlanır:
Settings > Pages > Deploy from a branch > `claude/zealous-rubin-qv3xnn`, `/docs`.

Ses modeli ilk çalmada Hugging Face'ten indirilip tarayıcıda saklanır; vaaz
metinleri cihazdan çıkmaz. PDF'leri pdf.js okur (`tool/pdf_js_al.mjs`,
`docs/pdf-oku.js`; test: `node --test test/web/*.mjs`). `lib/text/` değişirse `tool/web_derle.sh` çalıştırın.

## Derleme

```sh
tool/ses_indir.sh        # ses modeli, bir kez (~145 MB)
flutter test
flutter build apk --release --split-per-abi
flutter build ipa        # Mac ve Apple geliştirici hesabı gerekir
```

Her gönderimde GitHub Actions iki sürümü de derler (Actions sekmesi, Artifacts).
iOS çıktısı imzasızdır; telefona kurmadan önce imzalanması gerekir.

## Ses

[Supertonic 3](https://huggingface.co/Supertone/supertonic-3), "M2" sesi;
[sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx) ile telefonda çalışır.
Modelin lisansı (OpenRAIL-M): `assets/voice/LICENSE`. Sesi değiştirmek için
`lib/speech/supertonic_speech.dart` içindeki `_voice` ve `_version` değerleri.

## Sitedeki doğal ses

Sitede beş ses var. **Doğal M2**, **Rodrigo**, **Thaddeus** ve **Arjun** ZONOS3-Mini modelini kullanır (Zyphra; model Apache-2.0, tarayıcı motoru MIT), WebGPU ister ve
ilk seferde bir kez yaklaşık 495 MB iner. WebGPU olmayan ya da belleği yetmeyen telefonlarda **Hafif M2** (Supertonic 3, 145 MB)
kullanılır; seçim ekranı nedenini yazar. Motorun kaynağı `tool/dogal_ses.ts`; `docs/dogal/ses-dogal.js` dosyasını `tool/dogal_derle.sh` üretir.
`docs/dogal/*.i16` okuyucuların örnek ses kodları (modelin kendi hazır sesleri), `m2.f32` M2 sesinin kimliğidir.

`docs/dogal/model/` bu modelin küçültülmüş hâlidir (921 MB yerine 495 MB). `tool/ses_kucult.py`,
[ZONOS3-Mini](https://huggingface.co/Zyphra/ZONOS3-Mini) deposunun `web/backbone` ve `web/zac` klasörlerinden
(8843977 sürümü) üretir; `tool/dogal_yukle.ts` tarayıcıda açar. Lisans: `docs/dogal/LICENSE` (motor), Apache-2.0 (model).

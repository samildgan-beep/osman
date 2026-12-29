# Zaman Rehberi

Video, yazı ve topluluk sitesi. Node.js 22.13 veya üstüyle çalışır; başka hiçbir paket kurmaz.

## Bilgisayarında aç

1. `baslat.bat` dosyasına çift tıkla. Tarayıcıda kurulum sayfası açılır.
2. Adını, e-postanı ve şifreni yaz. İlk hesap yönetici olur, sonra kurulum sayfası kapanır.
3. Siteyi kapatmak için siyah pencerede `Ctrl+C`.

Sayfa kendiliğinden açılmazsa pencerede yazan adresi tarayıcıya yapıştır. Adresteki kod, senden önce kimsenin yönetici olamaması içindir.

Bu hâliyle siteyi yalnızca sen görürsün. Üyelerin gelmesi için yayına alman gerekir (aşağıda).

## Günlük kullanım

Sağ üstteki profilinden **Yönetim paneli**ne gir.

| Yapmak istediğin | Yer |
| --- | --- |
| Video eklemek | Videolar → Video ekle → YouTube bağlantısını yapıştır |
| Kanaldaki yenileri toplu almak | Videolar → Kanaldan yeni videoları çek (taslak olarak gelir) |
| Yeni videoların kendiliğinden yayınlanması | Ayarlar → YouTube kanalı (başta kapalı) |
| "Sırada" görünen bir bölümü yayına almak | Videolar → bölümü aç → bağlantıyı yapıştır, durumu Yayında yap |
| Yazı yazmak, zamanlamak | Yazılar → Yazı yaz |
| Canlı yayın, buluşma duyurmak | Etkinlikler |
| Özlü sözleri eklemek, silmek, yerini değiştirmek | Sözler |
| Referans cümlelerini onaylamak, dışarıdan eklemek | Referanslar |
| Şikâyetlere bakmak | Şikâyetler |
| Moderatör atamak, engellemek, üye onaylamak | Üyeler |
| Topluluk başlıklarını, seri aşamalarını değiştirmek | Kategoriler |
| Hakkında, kurallar, gizlilik metinleri | Sayfalar |
| Kayıt biçimi (açık, onaylı, kapalı), topluluğu üyelere özel yapmak | Ayarlar |

## Bekle ve Gör oyunu

Sitede `/oyun` adresinde. `public/oyun/index.html` dosyasına çift tıklayınca site kapalıyken de açılır. Üye olmadan oynayanın ilerlemesi kendi tarayıcısında, üyeninki sitede saklanır. Oyundaki **Kaydol** düğmesi sitenin üyelik sayfasını açar; o ana kadarki ilerleme yeni hesaba taşınır. Kimin hangi adımda kaldığını Panel → Üyeler listesinde ve indirdiğin CSV dosyasında görürsün.

Bir adımda tam ekrandan en çok iki kez çıkılabilir. Üçüncüde oyun nedenini söyler ve o adım baştan başlar.

Adımlar sırayla açılır: 1. adım 1 dakika, 60. adım 60 dakikadır. Sahnelere hızlıca bakmak için yönetici olarak giriş yapıp adresin sonuna `?inceleme` ekle; bütün adımlar açılır, her biri 15 saniye sürer, sonuç kaydedilmez. Süreleri değiştirmek için `public/oyun/oyun.js` başındaki `dakika` satırını düzenle.

**Bilgisayara kurmak:** `public/indir/Bekle-ve-Gor-Kurulum.exe` dosyasına çift tıkla ya da sitede `/oyun` sayfasındaki **Oyunu bilgisayarına kur** bağlantısını kullan (yalnızca Windows). Yönetici izni istemez, internetsiz çalışır. Dosya imzasız olduğu için Windows "bilgisayarınızı korudu" uyarısı gösterebilir: **Ek bilgi → Yine de çalıştır**. Kurulan oyunun ilerlemesi o bilgisayarda kalır, site hesabına yazılmaz. Kaldırmak için Ayarlar → Uygulamalar. Oyunun dosyalarını değiştirirsen `node kurulum/yap.mjs` ile kurulumu yeniden üret, sonra siteyi yeniden başlat.

## Telefona kurmak

Site aynı zamanda kurulabilir bir uygulamadır (PWA). Yayına alıp HTTPS adresini telefonda açınca `/uygulama` sayfası Android ve iPhone için kurulumu anlatır; Android'de **Uygulamayı kur** düğmesi de çıkar. `http://localhost:3000` yalnızca bu bilgisayarda çalışır, telefona kurmak için HTTPS adresi şarttır.

İnternetsiz çalışanlar: Odak sayacı, 4.000 hafta, Bekle ve Gör. Topluluk, videolar ve yazılar bağlantı ister. Üyeye özel hiçbir sayfa telefonda saklanmaz. Üye internetsiz oynarsa ilerlemesi bağlantı gelince hesabına eklenir; internetsiz tamamlanan odak blokları haftaya eklenmez.

## İnternette yayınlamak

Gerekenler: bir alan adı ve **kalıcı diski olan** bir sunucu. Site verisini tek bir dosyada tutar; diski kalıcı olmayan ya da yalnızca durağan sayfa sunan hizmetlerde üyeler ve paylaşımlar kaybolur.

1. Dosyaları sunucuya koy. `data` klasörünü yalnızca bilgisayarında girdiğin içerik ve üyelerle devam etmek istiyorsan taşı.
2. `.env.example` dosyasını `.env` adıyla kopyala, şunları yaz:

   ```
   HOST=0.0.0.0
   BASE_URL=https://alanadin.com
   TRUST_PROXY=1
   DATA_DIR=/kalici/disk/yolu
   ```

3. `node server.js` ile başlat, ya da Docker kullan:

   ```
   docker build -t zaman-rehberi .
   docker run -d --restart unless-stopped -p 127.0.0.1:3000:3000 -v zaman-veri:/veri -e BASE_URL=https://alanadin.com zaman-rehberi
   ```

4. Önüne HTTPS koy. Barındırma firması bunu kendisi yapmıyorsa Caddy ile iki satır yeter:

   ```
   alanadin.com {
     reverse_proxy 127.0.0.1:3000
   }
   ```

5. Sunucunun günlüğünde yazan kurulum adresini aç ve yönetici hesabını oluştur.

`TRUST_PROXY=1` yalnızca site bir vekilin arkasındaysa yazılmalı. Siteyi tek kopya çalıştır; aynı veri klasörünü iki kopya paylaşmamalı.

### Yayından önce

- [ ] Panel → Sayfalar → **Gizlilik ve KVKK**: metin taslak. Veri sorumlusunun adını yaz, bir hukukçuya okut, yönetici notunu sil.
- [ ] Panel → Ayarlar: iletişim e-postası ve sosyal hesaplar doğru mu?
- [ ] `.env` içine SMTP bilgilerini yaz (465 numaralı kapı). Yoksa şifresini unutan üyeye bağlantıyı Üyeler bölümünden sen oluşturursun ve yeni üyelerin e-postası doğrulanmaz.
- [ ] Google Search Console'a `https://alanadin.com/sitemap.xml` adresini ekle.

## Yedek

Veritabanı her gün `data/yedek` içine kopyalanır, son 7 kopya kalır. Bunlar aynı diskte durduğu için ara sıra Panel → Ayarlar → **Yedeği şimdi indir** ile bir kopyayı başka yere al. Yüklenen görseller `data/yukleme` klasöründedir, onu ayrıca kopyala.

Dosyayı elle kopyalayacaksan önce siteyi kapat, sonra `data` klasörünün tamamını al. Site açıkken yazılanlar `zaman.db` dosyasına dakikada bir aktarılır.

Geri yüklemek için siteyi kapat, `data` içindeki `zaman.db`, `zaman.db-wal` ve `zaman.db-shm` dosyalarını başka yere taşı, yedeği `data/zaman.db` adıyla koy, siteyi aç.

## Yönetici şifresini unutursan

Bu klasörde bir komut penceresi açıp şunu çalıştır, yazdığı adrese git:

```
node sifre.js eposta@adresin.com
```

## Geliştirici notu

`server.js` girişi, `routes/` sayfalar, `lib/` altyapı, `public/` tasarım ve tarayıcı kodu, `seed/` ilk açılışta yüklenen içerik. `seed/` dosyaları yalnızca boş veritabanına yazılır; sonradan değiştirmek siteyi etkilemez, içeriği panelden düzenle. Testler: `npm test`.

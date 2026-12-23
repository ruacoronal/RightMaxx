# RightMaxx

[English](README.md)

Sağ tık menüsüne tek bir **RightMaxx** alt menüsü ekler: 645 komut, seçtiğin şeye göre değişir. Windows'un kendi öğelerine dokunmaz.

![RightMaxx menüsü: açık temada Türkçe, koyu temada İngilizce](onizleme.png)

## Kurulum

[Son sürümden](../../releases/latest) `RightMaxx-Setup.exe` dosyasını indirip çalıştır. 64 bit Windows 10/11 gerekir (ARM desteklenmez).
Yönetici izni istemez, `%USERPROFILE%\RightMaxx` içine kurar. Yeni sürümü de aynı şekilde kurarsın; düzenlediğin menü yedeklenir.

Dosya dijital olarak imzalı değil. Bu yüzden Windows ilk açılışta "Windows kişisel bilgisayarınızı korudu" uyarısı gösterebilir.

**Kaldır:** Windows Ayarlar > Uygulamalar > Yüklü uygulamalar > RightMaxx. Yedeklerin ve düzenlediğin menü silinmez.

**Sessiz kurulum:** `RightMaxx-Setup.exe /sessiz [/hedef=klasör]`, kaldırmak için `/kaldir /sessiz`.

### Kaynaktan derleme

[Rust](https://rustup.rs) gerekir (`x86_64-pc-windows-gnu` araç zinciriyle denendi). C# derleyicisi Windows ile gelir.

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
.\cikti\RightMaxx-Setup.exe
```

## Kullanım

- **Dil:** Windows'un dili Türkçeyse Türkçe, değilse İngilizce açılır. RightMaxx > Dil / Language ile elle de seçilir.
- **Renk:** kutular ve menü kenarlığı Windows'un vurgu rengini alır. Her kategorinin kendi rengi için `menu.txt` içinde `@renk windows` satırını `@renk kategori` yap.
- **Kendi komutunu ekle:** RightMaxx > Bu menüyü düzenle. Kaydettiğin an geçerli olur.
- **Son kullandıkların:** son komutlardan o seçime uyan dördü en üstte durur. Listeyi sıfırlamak için `veri\son.txt` dosyasını sil.
- **Geliştirme:** çeviriler `dil` klasöründe. Testler: `test` klasörü (`onizleme.py` menünün görüntüsünü çeker).

Windows 11'in kısa sağ tık menüsü açıksa RightMaxx "Daha fazla seçenek göster" altında çıkar.

Bazı komutlar yalnız ilgili program kuruluysa görünür (ffmpeg, Ghostscript, 7-Zip, Git, Office, Node, Docker...).
Office dönüştürmeleri Word, Excel ya da PowerPoint'i görünmez açtığı için 10-60 saniye sürebilir.

Dönüştürmeler özgün dosyanın üzerine yazmaz, yanına yenisini koyar. Metin dosyaları yerinde değişir; önceki halleri
`RightMaxx\veri\yedek` içinde durur. Taşıma ve adlandırma "geri al" ile döner.

## Lisans

[MIT](LICENSE)

## Komutlar

### Resim

- **Dönüştür**
  - PNG
  - JPG
  - WebP
  - JPEG XL
  - AVIF
  - BMP
  - GIF
  - TIFF
  - ICO (çok boyutlu simge)
- **Boyutlandır**
  - 2 kat büyüt
  - %75
  - %50
  - %25
  - En fazla 3840 px
  - En fazla 1920 px
  - En fazla 1280 px
  - En fazla 800 px
  - Küçük resim (256 px)
  - Özel...
- **Sosyal medya ölçüsü**
  - Kare gönderi (1080x1080)
  - Dikey gönderi (1080x1350)
  - Hikâye / Reels (1080x1920)
  - YouTube kapağı (1280x720)
  - Paylaşım görseli (1200x630)
  - Kapak fotoğrafı (1500x500)
  - Bulanık zeminle kareye tamamla
  - Bulanık zeminle 9:16 yap
  - Bulanık zeminle 16:9 yap
- **Döndür ve çevir**
  - Sağa 90°
  - Sola 90°
  - 180°
  - Yatay çevir
  - Dikey çevir
- **Kırp**
  - Kare (ortadan)
  - 16:9
  - 9:16 (hikâye)
  - 4:5 (gönderi)
  - Kenar boşluklarını kırp
  - Kareye tamamla (beyaz zemin)
  - 3 parçaya böl (yan yana)
  - 4 parçaya böl (2x2)
  - 9 parçaya böl (3x3)
- **Efekt**
  - Otomatik düzelt (renk ve ışık)
  - Taranmış belge gibi yap
  - Keskinleştir
  - Renkleri canlandır
  - Siyah beyaz
  - Sepya
  - Negatif
  - Parlaklık artır
  - Kontrast artır
  - Bulanıklaştır
  - Sıcak tonlar
  - Soğuk tonlar
  - Kenarları karart (vinyet)
  - Mozaikle
  - Köşeleri yuvarlat
  - Çerçeve ekle
  - Polaroid çerçeve
  - Gölge ekle
  - Beyaz zemini saydam yap
- Sıkıştır (kalite 80)
- Güçlü sıkıştır (kalite 60)
- Hedef boyuta indir (KB)...
- PNG küçült (256 renk)

*Birleştir ve üret*

- Filigran yaz...
- Logo ekle...
- Yan yana birleştir
- Alt alta birleştir
- Kolaj (ızgara) yap
- Tek PDF yap
- Resimlerden GIF animasyonu
- Favicon seti üret (16-512 px)

*Oku ve incele*

- İçindeki yazıyı panoya al (OCR)
- İçindeki yazıyı .txt yap (OCR)
- Baskın renkleri kopyala
- Renk paleti resmi yap
- QR kodu oku
- İki resmin farkını göster
- EXIF/konum bilgisini temizle
- Resim bilgileri
- Masaüstü arka planı yap

### Video

- **Dönüştür**
  - MP4 (H.264, her yerde açılır)
  - MP4 (ekran kartıyla, hızlı)
  - MP4 (H.265, küçük dosya)
  - WebM
  - MKV (yeniden kodlamadan)
  - GIF
  - GIF: seçtiğin aralık...
  - Hareketli WebP
- **Sıkıştır**
  - Hafif
  - Orta
  - Güçlü
  - 16 MB altı (WhatsApp)
  - 25 MB altı (e-posta)
  - Hedef boyut (MB)...
- **Çözünürlük**
  - 1080p
  - 720p
  - 480p
  - Dikey 9:16 (ortadan kırp)
  - Dikey 9:16 (bulanık zemin)
  - Siyah kenarları kırp
  - 30 fps yap
  - 60 fps'e akıcılaştır (yavaş)
- **Hız**
  - 0.5x
  - 1.5x
  - 2x
  - 4x
- **Döndür**
  - Sağa 90°
  - Sola 90°
  - 180°
- **Görüntüyü iyileştir**
  - Titreşimi gider
  - Gürültüyü azalt
  - Aydınlat
  - Renkleri canlandır
  - Keskinleştir
  - Siyah beyaz

*Kes ve birleştir*

- Kes (başlangıç - bitiş)...
- Birleştir
- Eşit parçalara böl...
- **Saniyeye göre böl**
  - 30 saniyelik parçalar
  - 60 saniyelik parçalar
  - Özel...
- Tersten oynat
- Bumerang yap
- Döngüye al...
- Yazı ekle...
- Logo ekle...

*Ses*

- Sesi çıkar: MP3
- Sesi çıkar: WAV
- Sessiz yap
- Ses düzeyini eşitle
- Sesi değiştir...

*Kare ve altyazı*

- Kapak karesi al (JPG)
- Son kareyi al (JPG)
- Her sahneden kare al
- Her saniyeden kare al
- Önizleme tablosu (4x4)
- Altyazıyı göm (aynı adlı .srt)
- Altyazıyı iz olarak ekle (.srt)
- Altyazıyı .srt olarak çıkar
- Etiket ve konum bilgisini sil
- Video bilgileri

### Ses

- MP3 (320 kbps)
- MP3 (128 kbps, küçük)
- WAV
- FLAC
- M4A (AAC)
- OGG
- Opus
- Zil sesi yap (30 sn, .m4r)

*Düzenle*

- Kes (başlangıç - bitiş)...
- Birleştir
- Eşit parçalara böl...
- Sessizliklerden böl
- **Temizle ve güçlendir**
  - Gürültüyü azalt
  - Konuşmayı netleştir
  - Bası güçlendir
  - Tizi güçlendir
  - Vokali kıs (karaoke)
- **Hız ve perde**
  - 0.75x
  - 1.25x
  - 1.5x
  - 2x
  - Perdeyi 2 yarım ton yükselt
  - Perdeyi 2 yarım ton indir
  - Tersten çal
- Ses düzeyini eşitle
- Sesi yükselt (+6 dB)
- Baştaki/sondaki sessizliği at
- Tek kanala (mono) indir
- Yumuşak giriş/çıkış ekle

*Etiket ve görsel*

- Etiketleri yaz (başlık, sanatçı)...
- Etikete göre adlandır
- Kapak resmini çıkar
- Etiketleri sil
- Ses dalgası resmi
- Spektrum resmi
- Dalgalı video yap
- Ses bilgileri

### PDF

- Birleştir
- Sayfalara ayır
- Sayfa aralığı çıkar...
- Sayfa sil...
- Her N sayfada bir böl...
- **Sayfa düzeni**
  - Sağa döndür
  - Sola döndür
  - Baş aşağı çevir
  - Sırayı ters çevir
  - Yalnız tek sayfalar
  - Yalnız çift sayfalar
  - Hepsini A4 yap
  - Yaprağa 2 sayfa
  - Yaprağa 4 sayfa
- Sayfa numarası ekle
- Filigran yaz...

*Küçült*

- Sıkıştır (dengeli)
- Sıkıştır (en küçük)
- Gri tonlamaya çevir

*Dönüştür*

- PNG sayfalar
- JPG sayfalar
- Metne çevir (.txt)
- Tek uzun resim yap
- Taranmış PDF'yi oku (OCR)

*Parola*

- Parola koy...
- Parolayı kaldır (parolayı bilerek)...
- PDF bilgileri

### Office

- PDF yap
- Metnini çıkar (.txt)
- İçindeki resimleri çıkar
- Belgeleri birleştir

*Dönüştür*

- Yeni biçime çevir (.docx, .xlsx, .pptx)
- HTML sayfası yap
- Sayfaları CSV yap
- Slaytları PNG yap

*Bilgi*

- Belge bilgileri
- Yazan ve kurum bilgisini sil

### Metin

- **Kodlama ve satır sonu**
  - UTF-8 yap
  - UTF-8 (BOM) yap
  - Windows-1254 yap
  - Satır sonu: Windows (CRLF)
  - Satır sonu: Unix (LF)
  - Sekme → 4 boşluk
- **Satır işlemleri**
  - A-Z sırala
  - Z-A sırala
  - Yinelenen satırları sil
  - Boş satırları sil
  - Satır sonu boşluklarını sil
  - Satırları ters çevir
  - Satır numarası ekle
  - Karıştır
  - Her satırın başına ekle...
  - Her satırın sonuna ekle...
- **Harf ve karakter**
  - BÜYÜK HARF
  - küçük harf
  - Her Kelime Büyük
  - Türkçe karakterleri sadeleştir
  - Fazla boşlukları sil
  - Satırları URL için kodla
  - URL kodunu çöz
  - HTML için kaçışla
  - HTML kaçışlarını çöz
- **İçinden çıkar**
  - E-posta adresleri
  - Web adresleri
  - Telefon numaraları
  - IP adresleri
  - Hata satırları
  - En sık geçen kelimeler
- Bul ve değiştir...
- Regex ile değiştir...
- Metin içinde ara...
- İstatistik (satır/kelime/harf)

*Dosya*

- Tek dosyada birleştir
- Satır sayısına göre böl...
- İki dosyanın farkını göster

*Veri biçimleri*

- JSON: güzelleştir
- JSON: küçült
- JSON: doğrula
- JSON → CSV
- CSV → JSON
- JSON → YAML
- CSV → Markdown tablosu
- CSV: Excel'de düzgün açılsın
- CSV: sütun özeti
- XML: güzelleştir
- Markdown → HTML
- Base64 çöz

### Arşiv

- Buraya çıkar
- Kendi klasörüne çıkar
- Şuraya çıkar...
- Parolalı çıkar...
- Çıkar ve arşivi çöpe at
- İçeriğini listele
- Bozuk mu, sına

### Çalıştır

- Terminalde çalıştır

### Burada aç

- Terminal
- Terminal (yönetici)
- PowerShell
- Komut İstemi
- Git Bash
- WSL

*Düzenleyicide aç*

- VS Code ile aç
- Notepad++ ile aç
- VS Code'da farkını göster
- Not Defteri ile aç
- Tarayıcıda aç
- Onaltılık (hex) görüntüle

*Konum*

- Yeni pencerede aç
- Dosyanın konumunu göster
- Kısayolun hedefine git
- Everything ile burada ara

*Program*

- Yönetici olarak çalıştır
- Başka kullanıcı olarak çalıştır
- Argümanla çalıştır...

### Kopyala

- Tam yol
- Tam yol (tırnaklı)
- Dosya adı
- Uzantısız ad
- Bulunduğu klasörün yolu

*Yol biçimleri*

- Yol: eğik çizgi (C:/...)
- Yol: WSL (/mnt/c/...)
- Yol: kaçışlı (C:\\...)
- Yol: file:/// adresi
- Markdown bağlantısı
- HTML bağlantısı

*İçerik*

- Dosya içeriği (metin)
- Görselin kendisi
- Base64
- Data URI

*Liste olarak*

- Ad + boyut + tarih listesi
- JSON dizisi olarak
- Klasör ağacı
- Klasördeki adların listesi

### Yeni oluştur

- Bugünün tarihli klasörü
- Numaralı klasör serisi...
- Listeden klasörler (panodan)
- Yıl/ay klasörleri (12 ay)
- İç içe klasör yolu...

*Panodan*

- Panodaki metinden dosya
- Panodaki görselden PNG
- Panodaki adresten kısayol
- Panodaki metinden QR kod
- Wi-Fi paylaşım QR kodu...

*Dosya*

- Boş dosya...
- Metin (.txt)
- Markdown (.md)
- HTML sayfası
- JSON
- CSV
- Python betiği
- PowerShell betiği
- Kabuk betiği (.sh)
- Toplu iş (.bat)
- .gitignore
- README.md
- **Diğer dosyalar**
  - XML
  - YAML
  - CSS
  - JavaScript
  - TypeScript
  - SQL
  - SVG
  - .env
  - .editorconfig
  - Dockerfile
  - compose.yml
  - MIT lisansı

*Proje iskeleti*

- Proje iskeleti: web
- Proje iskeleti: Python
- Proje iskeleti: Node.js
- Proje iskeleti: tarayıcı eklentisi

### Pano ve üret

- **Panodaki metin**
  - Biçimsiz metne çevir
  - BÜYÜK HARF
  - küçük harf
  - Her Kelime Büyük
  - Türkçe karakterleri sadeleştir
  - Web uyumlu yap (slug)
  - Boşlukları temizle
  - Fazla boşlukları sil
  - Tek satır yap
  - Tırnaklı liste yap ('a', 'b')
  - Satırları A-Z sırala
  - Yinelenen satırları sil
- **Panodaki kod**
  - JSON güzelleştir
  - XML güzelleştir
  - URL için kodla
  - URL kodunu çöz
  - Base64 yap
  - Base64 çöz
  - HTML için kaçışla
  - HTML kaçışlarını çöz
- Bağlantıdan izleme eklerini sil
- Sayıları topla
- Karakter ve kelime say
- Görseldeki yazıyı oku (OCR)
- Panoyu temizle

*Üret ve kopyala*

- Güçlü parola (20 karakter)
- Güçlü parola (uzunluğu seç)...
- UUID
- Bugünün tarihi
- Tarih ve saat (ISO)
- Unix zamanı
- Lorem ipsum...

### Taşı ve düzenle

- Seçilenleri yeni klasöre al...
- Her dosyayı kendi klasörüne koy
- Üst klasöre çıkar

*Taşı ve kopyala*

- Şuraya taşı...
- Şuraya kopyala...
- Masaüstüne taşı
- Masaüstüne kopyala
- Belgelere taşı
- İndirilenlere taşı

*Yedek ve bağlantı*

- Çoğalt
- Tarihli yedek al
- Klasörü yedekle (yalnız değişenler)...
- Klasör yapısını kopyala (dosyasız)
- Masaüstüne kısayol
- Sembolik bağ oluştur...
- Sabit bağ (hardlink) oluştur...
- Klasör bağı (junction) oluştur...

*Klasörü toparla*

- İçindekileri türe göre ayır
- İçindekileri uzantıya göre ayır
- İçindekileri aya göre ayır
- İçindekileri baş harfe göre ayır
- İçindekileri boyuta göre ayır
- Eşit sayıda klasörlere böl...
- Eski dosyaları ayır...
- Alt klasörlerdeki dosyaları buraya topla
- Boş alt klasörleri sil
- Yinelenen dosyaları çöpe at...
- Son taşıma/adlandırmayı geri al

### Yeniden adlandır

- Bul ve değiştir...
- Regex ile değiştir...
- Başına ekle...
- Sonuna ekle...
- Sıra numarası ver...
- Uzantıyı değiştir...
- Panodaki listeyle adlandır

*Yazım*

- küçük harf
- BÜYÜK HARF
- Her Kelime Büyük
- Boşluk → alt çizgi
- Boşluk → tire
- Alt çizgi/tire → boşluk
- Baştan karakter sil...
- Sondan karakter sil...
- Sayıları eşit haneli yap (1 → 01)
- Türkçe karakterleri sadeleştir
- Web uyumlu ad (slug)
- "Kopya", "(1)" gibi ekleri temizle

*Otomatik ad*

- Başına değiştirilme tarihi
- Fotoğraf çekim tarihine göre
- Klasör adını başa ekle
- Tarih sırasına göre numarala
- Çözünürlüğü sona ekle
- İçerik özetiyle adlandır
- Rastgele ad
- Son adlandırmayı geri al

### Sıkıştır

- ZIP yap
- 7z yap (en küçük)
- TAR.GZ yap
- Her öğeyi ayrı ZIP yap
- Parolalı 7z...
- Parçalı arşiv (MB)...
- Tarihli yedek ZIP

### Güvenlik ve özet

- SHA-256 kopyala
- MD5 kopyala
- SHA-1 kopyala
- SHA-512 kopyala
- Tüm özetleri göster
- Panodaki özetle karşılaştır
- .sha256 dosyası oluştur
- Özet dosyasını doğrula
- İki dosya aynı mı?

*Şifrele ve sil*

- Şifrele (AES-256)...
- Şifreyi çöz...
- Kurtarılamaz biçimde sil...

*Denetle*

- Defender ile tara
- İnternet engelini kaldır
- Dijital imzayı göster
- Gerçek dosya türünü bul
- İçindeki yazıları göster
- İnternete çıkışını engelle
- Koyduğum internet engelini kaldır
- VirusTotal'da özeti ara (yalnız özet gider)

### Öznitelik ve izin

- Gizle / göster
- Salt okunur aç / kapat
- Klasör içindekiler dahil salt okunuru kaldır

*Tarih*

- Tarihi şimdi yap
- Tarihi elle ayarla...
- Oluşturulma = değiştirilme

*İzinler*

- İzinleri göster
- Sahipliği al (yönetici)
- İzinleri sıfırla (yönetici)

### Analiz

- Toplam boyut
- Alt klasör boyutları
- En büyük 50 dosya
- Uzantı dağılımı
- Son değişen 50 dosya
- Bir yıldır değişmeyenler
- Aylara göre dağılım
- Yinelenen dosyaları bul
- Benzer resimleri bul
- Boş dosya ve klasörler
- Uzun yollar (240+ karakter)
- Bozuk kısayollar

*Değişikliği izle*

- Klasörün durumunu kaydet
- Kayıttan beri ne değişti?

*Karşılaştır ve ara*

- İki klasörü karşılaştır
- Dosyayı kim kullanıyor?
- Kod satırı say
- TODO / FIXME notları
- İçinde metin ara...

*Listeyi dosyaya yaz*

- Dosya listesi: CSV
- Dosya listesi: HTML
- Klasör ağacı: TXT

### Git

- Durum
- Fark (değişiklikler)
- Geçmiş (son 50)
- Bu dosyanın geçmişi
- Satırları kim yazmış? (blame)
- **Daha fazla geçmiş**
  - Dal grafiği
  - Bugünkü commitler
  - Katkı yapanlar
  - Kod parçasını geçmişte ara...
  - Birleştirilmiş dallar
  - Depo boyutu

*Kaydet ve eşitle*

- Çek (pull)
- Gönder (push)
- Uzaktakileri getir (fetch)
- Tümünü kaydet (commit)...
- Yeni dal...
- Dal değiştir...
- Etiket oluştur...
- Dalları listele
- Değişiklikleri rafa kaldır (stash)
- Raftan geri al (stash pop)
- Son commit'i geri al (dosyalar kalır)
- .gitignore'a ekle
- Uzak depoyu tarayıcıda aç
- GitHub Desktop'ta aç
- Değişiklikleri .patch yap
- Kaynağı ZIP yap

### Geliştirici

- Git deposu başlat
- Panodaki adresten git clone

*npm*

- npm install
- npm start
- npm run dev
- npm run build
- npm test
- npm outdated
- npm audit
- Yeni Vite projesi
- npm betiklerini listele

*Python*

- Python sanal ortamı kur (.venv)
- pip install -r requirements.txt
- pip freeze > requirements.txt
- pytest

*Rust ve .NET*

- cargo run
- cargo build --release
- cargo test
- dotnet run
- dotnet build
- dotnet test

*Docker*

- docker compose up
- docker compose down
- docker compose logs
- docker ps

*Klasör*

- Bu portu kim kullanıyor?...
- .env.example yap (değerler silinir)
- Bu klasörü yerelde yayınla (yalnız bu bilgisayar)
- Bu klasörü ağda paylaş (HTTP)
- node_modules klasörlerini çöpe at
- Derleme artıklarını çöpe at (bin, obj, dist...)

### Sistem

- **Görünüm**
  - Gizli dosyaları aç / kapat
  - Uzantıları aç / kapat
  - Koyu / açık tema
  - Masaüstü simgelerini aç / kapat
- **Araçlar**
  - Görev Yöneticisi
  - Aygıt Yöneticisi
  - Hizmetler
  - Disk Yönetimi
  - Olay Görüntüleyicisi
  - Kayıt Defteri
  - Sistem Bilgisi
  - Kaynak İzleyicisi
  - Ortam Değişkenleri
  - Denetim Masası
  - Tüm Ayarlar (God Mode)
  - Hesap Makinesi
  - Ekran alıntısı
  - Görev Zamanlayıcı
  - Güvenlik Duvarı
  - Performans İzleyicisi
  - DirectX Tanılama
  - Ses Karıştırıcı
  - Program Kaldır
  - Uzak Masaüstü
  - Ekran Klavyesi
  - Büyüteç
  - Karakter Eşlem
  - Hosts dosyası (yönetici)
- **Klasörler**
  - Başlangıç
  - AppData (Roaming)
  - AppData (Local)
  - Program Files
  - Yazı tipleri
  - Yüklü uygulamalar
  - Gönder menüsü
  - Son kullanılanlar
  - İndirilenler
- **Ayarlar**
  - Ekran
  - Ses
  - Ağ
    - Açık portlar ve bağlantılar
    - Ping at...
    - Yolu izle (tracert)...
  - Bluetooth
  - Uygulamalar
  - Başlangıç uygulamaları
  - Depolama
  - Güç
  - Windows Update
  - Kişiselleştirme
  - Vurgu rengi
  - Bildirimler
  - Yazıcılar
  - Fare
  - Klavye ve yazma
  - Dil ve bölge
  - Varsayılan uygulamalar
  - Pano
  - VPN
  - Hakkında
- **Ağ**
  - Yerel IP'yi kopyala
  - Dış IP'yi kopyala (ipify.org'a sorar)
  - Ağ özeti
  - DNS önbelleğini temizle
  - Kayıtlı Wi-Fi ağları
- **Bakım**
  - Geri Dönüşüm Kutusu'nu boşalt...
  - Geçici dosyaları temizle (7 günden eski)...
  - Disk doluluk özeti
  - Bilgisayar özeti
  - Belleği en çok kullananlar
  - Yüklü programlar
  - Açılışta çalışanlar
  - Pil raporu
  - Güncellemeleri listele (winget)
  - Bütün programları güncelle...
  - Sistem dosyalarını denetle (SFC)...
  - Windows'u onar (DISM)...
  - C: diskini denetle...
  - Explorer'ı yeniden başlat...
- **Güç**
  - Kilitle
  - Ekranı kapat
  - Uyut
  - 2 saat uyanık tut
  - Uyanık tut (dakika)...
  - Süreli kapat (dakika)...
  - Süreli kapatmayı iptal et
  - Yeniden başlat...
  - BIOS/UEFI'ye yeniden başlat...
  - Gelişmiş başlangıç...
  - Kapat...

### Dil / Language

- Otomatik (Windows dili)
- Türkçe
- English

- Bu menüyü düzenle

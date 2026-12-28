# 🎬 SinePerde

**Sinema bilet satış ve koltuk takip otomasyonu.** SinePerde; sinema salonları için film, seans, salon ve koltuk yönetimi yapan; bilet satışını görsel bir koltuk haritası üzerinden gerçekleştiren bir **Windows Forms masaüstü uygulamasıdır**. Uygulamada yapay zekâ destekli bir film öneri asistanı da bulunur.

| | |
|---|---|
| **Ders** | Nesne Tabanlı Programlama (2. Sınıf) — Dönem Projesi |
| **Proje türü** | Bireysel |
| **Geliştiren** | Ebrar Sude Yıldırım — 250541104 |
| **Uygulama adı** | SinePerde |
| **Durum** | ✅ Tamamlandı |

---

## 📌 Projenin Amacı

Bu projenin amacı, Nesne Tabanlı Programlama dersinde öğrenilen kavramları (sınıflar, kapsülleme, kalıtım, çok biçimlilik, arayüzler, generic yapılar, istisna yönetimi) gerçek bir masaüstü uygulamasında bir araya getirmektir.

Uygulama bir sinema işletmesinin günlük ihtiyaçlarını karşılar:
- Vizyondaki filmlerin ve seansların yönetilmesi
- Salonların koltuk planlarının tutulması
- Müşteriye koltuk haritası üzerinden bilet satılması ve aynı koltuğun iki kez satılmasının engellenmesi
- Satış ve doluluk raporlarının alınması
- Müşteriye yapay zekâ ile film önerilmesi

---

## ✨ Özellikler

### 🌙 Görünüm
- **Açılış ekranı:** uygulama açılırken veritabanı arka planda hazırlanır; bu sırada logo büyüyerek belirir, ilerleme çubuğu dolar ve durum mesajları ("Koltuklar diziliyor…") gösterilir
- **Sinematik arka plan:** müşteri ekranında koyu zemin üzerinde mor/bordo ışık halkaları, projektör huzmesi ve soluk film şeridi (GDI+ ile çizilir, önbelleğe alınır)
- **Film vitrini:** müşteri ekranının üstünde öne çıkan filmler bulanık afiş zemini, oyuncular, konu ve *Bilet Al* düğmesiyle birkaç saniyede bir yumuşak geçişle döner
- **Modül başlık bantları:** yönetim ekranlarının her biri ikonlu, renk geçişli ortak bir başlık bandıyla açılır
- Varsayılan olarak **koyu tema** (DevExpress WXI – Darkness); Görünüm menüsünden açık temalara geçilebilir, özel çizimler (kartlar, afişler, kiosk) seçilen temaya kendiliğinden uyum sağlar
- **Film bilgileri:** yönetmen, oyuncular ve konu özeti; müşteri ekranında seans seçiminde afişin yanında gösterilir
- **Yerel afiş klasörü:** proje klasöründeki `Afisler/` klasörüne film adıyla (ör. `kara-sovalye.jpg`) konan resimler açılışta afişi olmayan filmlere otomatik eklenir. Bu klasör `.gitignore` ile repoya gönderilmez (afişler hak sahiplerine aittir)
- **Film afişleri:** Filmler → Düzenle → *Resim Seç...* ile her filme afiş resmi yüklenebilir (otomatik küçültülüp yerel veritabanında saklanır; veritabanı dosyası repoya gönderilmez). Afişi olmayan filmler türüne göre renklendirilmiş, kodla çizilen kartlarla gösterilir

### 🔐 Giriş Ekranı ve Yetkilendirme
- Uygulama sinema temalı bir **giriş ekranı** ile açılır (kullanıcı adı + şifre)
- Şifreler veritabanında açık metin olarak değil, **tuzlu PBKDF2-SHA256 özeti** olarak saklanır
- **5 hatalı denemede hesap 5 dakika kilitlenir**; kalan deneme hakkı gösterilir
- Şifreyi göster/gizle, Caps Lock uyarısı, "beni hatırla" (yalnızca kullanıcı adı saklanır), hatalı girişte pencere sallanır
- Giriş ekranının solunda sinema salonu temalı afiş: perde, **bu hafta vizyondaki filmlerin afişleri** ve koltuk sıraları; sağda canlı saat ve saate göre selamlama
- **Rol bazlı yetki:** *Yönetici* tüm ekranları kullanır; *Gişe Görevlisi* yalnızca Ana Sayfa, Bilet Satışı, Müşteriler ve Yapay Zekâ Asistanı'nı görür
- Ribbon'dan **Şifre Değiştir** ve **Çıkış Yap** (giriş ekranına döner); girişte hoş geldin bildirimi ve son giriş zamanı
- **Kullanıcılar** ekranı (yönetici): kullanıcı ekleme/düzenleme, aktif/pasif yapma, kilit açma. Sistemde her zaman en az bir aktif yönetici kalır

| Kullanıcı adı | Şifre | Rol |
|---|---|---|
| `admin` | `admin123` | Yönetici |
| `gise` | `gise123` | Gişe Görevlisi |

> İlk açılışta bu iki deneme hesabı otomatik oluşturulur. Giriş ekranının altındaki bağlantılara tıklayarak alanları otomatik doldurabilirsiniz.

### 🏠 Ana Sayfa (gösterge paneli)
- Saate göre selamlama yapan renkli **karşılama bandı**, sıradaki seans kutusu ve "Bilet Sat" kısayolu
- **Vizyondaki filmler** şeridi: türe göre renklendirilmiş, kodla çizilmiş film afişleri (puan, yaş rozeti, sıradaki seans saati)
- Günün özet kartları: seans sayısı, satılan bilet, ciro, doluluk, vizyondaki film, müşteri sayısı
- Son 7 günün ciro grafiği ve bilet türü dağılımı
- Bugünün seansları ve doluluk oranları

### 🎞️ Filmler
- Ekleme, listeleme, güncelleme, silme (CRUD)
- Tür, süre, yaş sınırı, yönetmen, vizyon tarihi, puan, özet
- Vizyondan kalkan filmler gri, yakında vizyona girecekler mavi görünür
- Seansı olan film silinemez; arama, Excel ve PDF'e aktarma

### 🏛️ Salonlar ve Koltuklar
- Salon tipi (Standart, VIP, IMAX, 3D), sıra ve koltuk sayısı
- Koltuk planı otomatik üretilir: arka sıra VIP, ön sıranın uçları engelli koltuğu
- Kaydetmeden önce canlı koltuk planı önizlemesi
- Bilet satılmış salonun koltuk planı değiştirilemez

### 🕒 Seanslar
- Günlere göre seans listesi, "Tüm günler" görünümünde güne göre gruplama
- **Çakışma kontrolü:** aynı salonda, film süresi + 10 dk temizlik süresi boyunca başka seans açılamaz
- Geçmiş tarihe ve vizyon tarihinden önceye seans eklenemez
- Salon tipine göre önerilen fiyat, otomatik hesaplanan bitiş saati

### 🛒 Müşteri Modu (Online Bilet)
- Üst banttaki **Asistana Sor** düğmesiyle açılan **yapay zekâ film asistanı**: müşteri ne izlemek istediğini yazar (ya da hazır sorulardan birini seçer), asistan öneri yapar; önerilen filmler için **"bilet al"** düğmeleri çıkar ve doğrudan o filmin seans seçimine gidilir
- Her koltuk için ayrı bilet türü seçilir (ör. kendisi için **Tam**, arkadaşı için **Öğrenci**); toplam ve tür özeti anında güncellenir
- Giriş ekranındaki **"Müşteri olarak devam et"** ile şifresiz açılır; yönetim ekranlarına erişilemez
- 5 adımlı akış, üstte adım göstergesiyle: **Film → Seans → Koltuk → Ödeme → Bilet**
- Film afişlerinden seçim, gün ve seans kartları, salon koltuk haritası (dolu koltukların sahibi gösterilmez)
- Ödeme ekranı: sipariş özeti, iletişim bilgileri, yazıldıkça güncellenen **kredi kartı önizlemesi**
- Kart doğrulama: **Luhn algoritması**, son kullanma tarihi, CVV; sonu `0002` olan kart "bakiye yetersiz" ile reddedilir
- Ödeme `IOdemeServisi` arayüzü üzerinden yapılır (projede `SimuleOdemeServisi`; gerçek para çekilmez, kart bilgisi saklanmaz). Koltuk o sırada başkasına satılırsa ödeme otomatik iade edilir
- Beklenen durumlar (eksik bilgi, hatalı kart, banka reddi, koltuğun az önce satılması) **istisna fırlatmaz**; `KontrolSonucu` / `OdemeSonucu` nesneleriyle bildirilir, ekran akışı hiç kesilmez
- Müşteri telefon numarasıyla bulunur ya da otomatik kaydedilir; sonunda barkodlu **bilet görselleri** gösterilir
- Test kartı: `4242 4242 4242 4242`, ileri bir tarih (ör. `12/29`), herhangi 3 haneli CVV

### 🎟️ Bilet Satışı
- **Karışık bilet türleri:** bir satışta her koltuk için ayrı tür seçilebilir (ör. 2 Tam + 1 Öğrenci); "tümünü şu türe çevir" kısayolu
- Adım adım satış: **gün → film → seans → koltuk**; üstteki film kutusunda o gün oynayan filmler ve seans sayıları listelenir
- Ana sayfadaki bir film afişine tıklayınca satış ekranı o film ve satışa açık ilk seans günüyle açılır
- Sinema salonu görünümünde **özel çizilmiş koltuk haritası** (perde, sıra harfleri, koridor)
- Boş / dolu / seçili / VIP / engelli koltuklar farklı renklerde; üzerine gelince fiyat bilgisi
- Tek seferde en fazla 10 koltuk; bilet türü (Tam, Öğrenci, Çocuk, Engelli) ve müşteri seçimi
- VIP salonu dışındaki VIP koltuklarda %25 fark
- Dolu koltuğa tıklayınca bilet bilgisi ve **bilet iptali** (iade tutarıyla)
- Seans başladıktan 15 dakika sonra satış otomatik kapanır

### 👥 Müşteriler
- Müşteri kaydı; telefon otomatik `05XX XXX XX XX` biçimine getirilir
- Seçili müşterinin bilet geçmişi ve toplam harcaması
- Doğum tarihine göre çocuk bileti yaş kontrolü

### 🏷️ Kampanyalar
- Yönetici **Kampanyalar** ekranından kampanya ekler, düzenler, aktif/pasif yapar, siler
- Üç kampanya türü: **gün indirimi** (ör. her Salı %30), **matine indirimi** (ör. 14:00 öncesi %20), **X al Y öde** (ör. 4 al 3 öde – en ucuz bilet bedava)
- Başlangıç / bitiş tarihi (süresiz olabilir); form, seçilen türe göre yalnızca gerekli alanları açar ve kuralı canlı gösterir
- Satışta kampanyalar birleşmez; **müşteri için en avantajlı kampanya otomatik uygulanır** (gişe ekranı ve müşteri modu). İndirim, ara toplam ve kampanya adı sepette, ödeme özetinde ve satış fişinde gösterilir; her biletin kampanya adı veritabanına kaydedilir
- Müşteri ekranında o gün geçerli kampanyalar film seçiminde duyurulur
- İlk açılışta üç örnek kampanya oluşturulur: *Salı İndirimi*, *Matine İndirimi*, *4 Al 3 Öde*

### 📊 Raporlar
- Günlük satış, film gelirleri, salon doluluğu, bilet türü dağılımı
- Her raporda grafik + tablo + alt toplamlar
- **Excel'e aktar, PDF'e aktar, yazdır / baskı önizleme**

### 🤖 Yapay Zekâ Asistanı
- Gişe görevlisi müşterinin isteğini doğal dille yazar (ör. *"Bu akşam çocuklarla izleyebileceğimiz kısa bir film"*)
- Asistan yalnızca **vizyondaki ve önümüzdeki 3 günde seansı olan** filmlerden, gerekçesi ve uygun seans saatiyle öneri yapar
- İki motor:
  - **Google Gemini** (appsettings.json'a API anahtarı girilirse)
  - **Çevrimdışı kural tabanlı motor** (anahtar yoksa ya da internet yoksa otomatik devreye girer)

### 🎨 Diğer
- DevExpress Ribbon menü + sol gezinme menüsü
- **Görünüm** sekmesinden tema ve renk paleti değiştirme
- Bütün hatalar yakalanır; kullanıcıya anlaşılır Türkçe mesaj gösterilir, uygulama çökmez
- İlk açılışta örnek verilerle dolu veritabanı otomatik oluşturulur

---

## 🛠️ Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil | C# |
| Geliştirme ortamı | Visual Studio 2026 |
| Çatı | .NET 10, Windows Forms |
| Arayüz bileşenleri | DevExpress WinForms v26.1 — RibbonControl, AccordionControl, GridControl, ChartControl, LookUpEdit, DateEdit, SpinEdit, XtraTabControl, SplitContainerControl, DXErrorProvider, XtraMessageBox, Printing |
| Veritabanı | SQLite (dosya tabanlı) |
| Veri erişimi | Entity Framework Core 10 |
| Yapay zekâ | Google Gemini API (REST, `HttpClient`) + çevrimdışı kural tabanlı motor |
| Sürüm kontrolü | Git & GitHub |

> **Neden SQLite?** Proje, Apple Silicon bir Mac üzerinde sanal makinede çalışan Windows 11 (ARM64) ile geliştirilmiştir. SQL Server bu mimaride kurulamadığı için, föyde izin verilen veritabanlarından biri olan ve kurulum gerektirmeyen SQLite tercih edilmiştir.

---

## 🗂️ Proje Yapısı (Katmanlı Mimari)

```
SinemaBiletSistemi/
├── SinemaBiletSistemi.Entities/      # Varlık katmanı
│   ├── BaseEntity.cs                 #   ortak ata sınıf (Id, OlusturmaTarihi)
│   ├── Film, Salon, Koltuk, Seans, Musteri, Bilet, Kullanici
│   ├── Enumlar.cs                    #   FilmTuru, YasSiniri, SalonTipi, KoltukTipi, BiletTuru, KullaniciRolu
│   └── KoltukPlaniUretici.cs         #   salon koltuk planı üretimi
├── SinemaBiletSistemi.DataAccess/    # Veri erişim katmanı
│   ├── SinemaDbContext.cs            #   EF Core: tablolar, ilişkiler, benzersiz indeksler
│   └── Repositories/                 #   IRepository<T>, GenericRepository<T>, UnitOfWork
├── SinemaBiletSistemi.Business/      # İş mantığı katmanı
│   ├── Servisler/                    #   Film, Salon, Seans, Bilet, Musteri, Rapor, Kullanici servisleri
│   ├── Guvenlik/                     #   şifre özetleme (PBKDF2), oturum ve rol yetkileri
│   ├── BiletTipleri.cs               #   soyut BiletTipi + Tam/Öğrenci/Çocuk/Engelli
│   ├── YapayZeka/                    #   IOneriServisi, Gemini ve kural tabanlı motorlar
│   ├── DogrulamaHatasi.cs            #   özel istisna sınıfı
│   └── OrnekVeriOlusturucu.cs        #   ilk açılış örnek verileri
└── SinemaBiletSistemi.UI/            # Arayüz katmanı (DevExpress)
    ├── MainForm.cs                   #   Ribbon + gezinme menüsü + durum çubuğu
    ├── Forms/GirisFormu.cs           #   giriş ekranı
    ├── Modules/                      #   her modülün ekranı (ModulTemel'den türer)
    ├── Forms/                        #   ekleme/düzenleme pencereleri (DuzenlemeFormuTemel'den türer)
    ├── Controls/                     #   KoltukHaritasiControl, KpiKarti, GirisAfisi (özel çizim kontrolleri)
    └── Helpers/                      #   grid, grafik, mesaj yardımcıları
```

Bağımlılık yönü: **UI → Business → DataAccess → Entities**. Arayüz katmanı veritabanına doğrudan erişmez; her işlem servisler üzerinden yapılır.

---

## 🗄️ Veritabanı Tasarımı

| Tablo | Açıklama |
|---|---|
| `Filmler` | Film bilgileri |
| `Salonlar` | Salon adı, tipi, sıra ve koltuk sayısı |
| `Koltuklar` | Salona bağlı koltuklar (sıra harfi, numara, tip) |
| `Seanslar` | Film + salon + başlangıç zamanı + fiyat |
| `Musteriler` | Müşteri bilgileri |
| `Biletler` | Seans + koltuk + müşteri + bilet türü + ödenen tutar + bilet kodu |
| `Kullanicilar` | Personel hesapları: kullanıcı adı, rol, şifre özeti + tuzu, aktiflik, son giriş, kilit bilgisi |
| `Kampanyalar` | İndirim kampanyaları: tür, oran / gün / saat / al-öde adetleri, geçerlilik tarihleri, aktiflik |

**İlişkiler ve kısıtlar:**
- Salon **1–N** Koltuk (salon silinince koltukları da silinir)
- Film **1–N** Seans, Salon **1–N** Seans (seansı olan film/salon silinemez)
- Seans **1–N** Bilet, Koltuk **1–N** Bilet
- Müşteri **1–N** Bilet (müşteri silinirse bilet "misafir" satış olarak kalır)
- `Biletler (SeansId, KoltukId)` **benzersiz indeks** → bir seansta bir koltuk yalnızca bir kez satılabilir
- `Koltuklar (SalonId, SiraHarfi, Numara)`, `Salonlar (Ad)`, `Musteriler (Telefon)`, `Kullanicilar (KullaniciAdi)` benzersiz
- Programın yeni sürümünde eklenen tablolar, eski veritabanında yoksa veriler silinmeden otomatik eklenir

---

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler
- Windows 10/11 (x64 ya da ARM64)
- Visual Studio 2026 (**.NET masaüstü geliştirme** iş yükü ile)
- DevExpress WinForms v26.1 (deneme ya da lisanslı sürüm)

> SQLite dosya tabanlı olduğu için ayrı bir veritabanı sunucusu kurmaya gerek yoktur.

### Adımlar

1. **Repoyu klonlayın:**
   ```bash
   git clone https://github.com/ebrarsude/SinemaBiletSistemi.git
   ```

2. **Çözümü açın:** `SinemaBiletSistemi.sln` dosyasını Visual Studio 2026 ile açın.

3. **Çalıştırın:** `SinemaBiletSistemi.UI` başlangıç projesi olarak seçiliyken **F5**'e basın.
   Giriş ekranında `admin` / `admin123` ile giriş yapın.
   İlk çalıştırmada `sinema.db` veritabanı tablolarıyla birlikte otomatik oluşturulur ve örnek verilerle (12 film, 4 salon, 2 haftalık seans, 15 müşteri, satılmış biletler) doldurulur.

4. *(İsteğe bağlı)* **Gemini yapay zekâsını etkinleştirin:**
   - [Google AI Studio](https://aistudio.google.com/apikey) üzerinden ücretsiz bir API anahtarı alın.
   - `appsettings.example.json` dosyasını kopyalayıp adını `appsettings.json` yapın ve anahtarınızı `ApiKey` alanına yazın.
   - Uygulamayı yeniden derleyip çalıştırın; durum çubuğunda "Yapay zekâ: Google Gemini" yazacaktır.

   > ⚠️ `appsettings.json` dosyası `.gitignore` ile repo dışında tutulur; API anahtarı hiçbir zaman GitHub'a yüklenmez. Anahtar girilmezse asistan çevrimdışı motorla çalışmaya devam eder.

### Kurulum dosyası (SinePerde_Kurulum.exe)

Visual Studio kurmadan programı yüklemek için kurulum dosyası kullanılır.

**⬇️ İndir:** [SinePerde_Kurulum.exe – Releases v1.0](https://github.com/ebrarsude/SinemaBiletSistemi/releases/tag/v1.0) (bilgisayarda [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) yüklü olmalıdır)

Kendiniz üretmek için [Inno Setup 6](https://jrsoftware.org/isdl.php) kurulu olmalı; ardından proje klasöründe şunu çalıştırın:

```powershell
powershell -ExecutionPolicy Bypass -File kurulum\kurulum-olustur.ps1
```

Betik projeyi .NET gerektirmeyecek şekilde yayımlar ve `kurulum\cikti\SinePerde_Kurulum.exe` dosyasını üretir. Program yönetici izni istemeden kullanıcının kendi klasörüne kurulur.

**Veritabanını sıfırlamak için:** Uygulama kapalıyken `SinemaBiletSistemi.UI\bin\Debug\net10.0-windows\sinema.db` dosyasını silin; bir sonraki açılışta yeniden oluşturulur.

---

## 🧩 Kullanılan OOP Kavramları

| Kavram | Projede kullanıldığı yer |
|---|---|
| **Sınıflar ve nesneler** | `Film`, `Salon`, `Koltuk`, `Seans`, `Bilet`, `Musteri` varlık sınıfları; her ekran ve servis bir sınıftır |
| **Kapsülleme** | İş kuralları servislerde gizlidir (ör. `SeansServisi.CakismaKontrolu` private); `KoltukHaritasiControl` seçimi dışarıya yalnızca okunabilir koleksiyon olarak verir; şifre özeti ve tuzu yalnızca `KullaniciServisi` içinde üretilir, `Oturum` bilgisi dışarıdan değiştirilemez (`private set`) |
| **Kalıtım** | `BaseEntity` → tüm varlıklar; `ModulTemel` → 10 modül ekranı; `DuzenlemeFormuTemel` → 7 düzenleme penceresi; `KampanyaKurali` → `YuzdeIndirimKurali` → `GunIndirimiKurali` / `MatineIndirimiKurali`, `AlOdeKurali`; `DogrulamaHatasi : Exception` |
| **Çok biçimlilik** | Soyut `BiletTipi` sınıfı; `TamBilet`, `OgrenciBileti`, `CocukBileti`, `EngelliBileti` kendi indirimini ve kuralını (`override`) uygular. `IOneriServisi`'nin iki farklı uygulaması (Gemini / kural tabanlı) aynı ekrandan kullanılır. Kampanyalar: soyut `KampanyaKurali` sınıfının her alt sınıfı kendi koşulunu ve indirim hesabını uygular; servis hangi türde olduğunu bilmeden en avantajlısını seçer |
| **Soyut sınıf / Arayüz** | `BiletTipi`, `ModulTemel`, `DuzenlemeFormuTemel` (abstract); `IRepository<T>`, `IOneriServisi` (interface) |
| **Generic yapılar** | `IRepository<T>`, `GenericRepository<T>`, `Secenek<T>`, `GridYardimcisi.SeciliSatir<T>()` |
| **Koleksiyonlar ve LINQ** | `List<>`, `Dictionary<>`, `HashSet<>`; raporlarda gruplama ve toplama |
| **İstisna yönetimi** | İş kuralı ihlalleri `DogrulamaHatasi` ile bildirilir, ilgili giriş kutusu kırmızıyla işaretlenir; beklenmeyen hatalar yakalanıp mesajla gösterilir |
| **Tasarım kalıpları** | Repository, Unit of Work, Factory (`OneriServisiFabrikasi`), Strateji/arayüz ile değiştirilebilir ödeme altyapısı (`IOdemeServisi` → `SimuleOdemeServisi`) |

---

## 🤖 Yapay Zekâ Kullanımı

- **Uygulama özelliği olarak:** Google Gemini API ile film öneri asistanı. Vizyondaki filmler (tür, süre, yaş sınırı, puan, konu) ve önümüzdeki 3 günün boş koltuklu seansları, kullanıcının isteğiyle birlikte modele gönderilir. Modelden yalnızca bu listedeki filmlerden, yaş sınırına uygun öneri yapması istenir. Anahtar yoksa ya da servis yanıt vermezse kural tabanlı motor devreye girer.
- **Geliştirme sürecinde:** Proje geliştirilirken Claude (Anthropic) yapay zekâ asistanından kurulum adımları, mimari tasarım ve kod yazımında yardım alınmıştır. Üretilen kodlar incelenmiş, çalıştırılarak test edilmiş ve ihtiyaca göre düzenlenmiştir.

---

## 📸 Ekran Görüntüleri

### Personel tarafı

| Açılış Ekranı | Giriş Ekranı |
|---|---|
| ![Açılış ekranı](docs/acilis-ekrani.jpg) | ![Giriş ekranı](docs/giris-ekrani.jpg) |

| Ana Sayfa (Yönetici) |
|---|
| ![Ana sayfa](docs/ana-sayfa.jpg) |

### Müşteri tarafı (online bilet)

| Film Bilgisi ve Seans Seçimi | Koltuk ve Bilet Türü Seçimi |
|---|---|
| ![Seans seçimi](docs/seans-secimi.jpg) | ![Koltuk seçimi](docs/koltuk-secimi.jpg) |

| Koltuk Seçimi ve Film Asistanı | Ödeme Reddi: Yetersiz Bakiye |
|---|---|
| ![Koltuk seçimi ve yapay zekâ asistanı](docs/koltuk-asistan.jpg) | ![Yetersiz bakiye penceresi](docs/yetersiz-bakiye.jpg) |

| Ödeme Sonrası Biletler |
|---|
| ![Barkodlu biletler](docs/bilet-gorseli.jpg) |

---

## ✅ Dönem Projesi Gereksinimleri

| Gereksinim | Durum |
|---|---|
| Visual Studio & C# ile Windows Forms uygulaması | ✅ |
| DevExpress arayüz bileşenleri | ✅ |
| Access dışında bir veritabanı (SQLite) | ✅ |
| Birden fazla ilişkili tablo (8 tablo) | ✅ |
| Kullanıcı girişi ve rol bazlı yetkilendirme | ✅ |
| CRUD işlemleri (ekle / listele / güncelle / sil) | ✅ |
| Girdi doğrulama ve anlamlı hata mesajları | ✅ |
| OOP kavramları ve katmanlı yapı | ✅ |
| Raporlama / dışa aktarma (Excel, PDF, yazdırma) | ✅ |
| Yapay zekâ entegrasyonu | ✅ |
| GitHub: düzenli commit geçmişi ve README | ✅ |
| Gizli bilgilerin `.gitignore` ile hariç tutulması | ✅ |
| Kurulum (setup .exe) dosyası | ✅ [Releases v1.0](https://github.com/ebrarsude/SinemaBiletSistemi/releases/tag/v1.0) |
| Proje raporu | ✅ [`Rapor/NTP-Rapor-SinePerde.pdf`](Rapor/NTP-Rapor-SinePerde.pdf) |

---

## 📑 Proje Raporu

Dönem projesi raporu (UML diyagramları, ER diyagramı, form tasarımları ve kurulum adımlarıyla birlikte): [Rapor/NTP-Rapor-SinePerde.pdf](Rapor/NTP-Rapor-SinePerde.pdf)

---

## 📄 Lisans

Bu proje eğitim amaçlı olarak geliştirilmiştir.

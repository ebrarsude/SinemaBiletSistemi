# 🎬 Sinema Bilet Satış ve Koltuk Takip Sistemi

Sinema salonları için film, seans, salon ve koltuk yönetimi yapan; bilet satışını görsel bir koltuk haritası üzerinden gerçekleştiren bir **Windows Forms masaüstü uygulamasıdır**. Uygulamada yapay zekâ destekli bir film öneri asistanı da bulunur.

| | |
|---|---|
| **Ders** | Nesne Tabanlı Programlama (2. Sınıf) — Dönem Projesi |
| **Proje türü** | Bireysel |
| **Geliştiren** | Ebrar Suda Yıldırım — 250541104 |
| **Durum** | 🚧 Geliştirme aşamasında |

---

## 📌 Projenin Amacı

Bu projenin amacı, Nesne Tabanlı Programlama dersinde öğrenilen kavramları (sınıflar, kapsülleme, kalıtım, çok biçimlilik, arayüzler, generic yapılar, istisna yönetimi) gerçek bir masaüstü uygulamasında bir araya getirmektir.

Uygulama bir sinema işletmesinin günlük ihtiyaçlarını karşılar:
- Vizyondaki filmlerin ve seansların yönetilmesi
- Salonların koltuk planlarının tutulması
- Müşteriye koltuk haritası üzerinden bilet satılması ve aynı koltuğun iki kez satılmasının engellenmesi
- Satış ve doluluk raporlarının alınması

---

## ✨ Özellikler

- **Film yönetimi:** Film ekleme, listeleme, güncelleme ve silme (ad, tür, süre, yaş sınırı, açıklama)
- **Salon ve koltuk yönetimi:** Salon tanımlama, sıra ve koltuk sayısına göre koltuk planı oluşturma
- **Seans yönetimi:** Film ve salon için tarih, saat ve fiyat belirleme; aynı salonda çakışan seans kontrolü
- **Bilet satışı:** Koltuk haritası üzerinden boş, dolu ve seçili koltukları görerek satış yapma
- **Koltuk takibi:** Seans bazında doluluk durumu ve doluluk oranı
- **Bilet türleri:** Tam, öğrenci gibi farklı türlere göre fiyat hesaplama
- **Müşteri kaydı:** Müşteri bilgileri ve geçmiş biletleri
- **Raporlama:** Günlük satış, film bazında gelir ve salon doluluk raporları; PDF/Excel dışa aktarma
- **🤖 Yapay zekâ film öneri asistanı:** Müşterinin tercihlerine ve vizyondaki filmlere göre doğal dille film önerisi
- **Girdi doğrulama:** Hatalı ya da eksik girişlerde kullanıcıya anlamlı uyarı mesajları

---

## 🛠️ Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil | C# |
| Geliştirme ortamı | Visual Studio 2026 |
| Uygulama türü | Windows Forms (.NET) |
| Arayüz bileşenleri | DevExpress WinForms v26.1 (GridControl, LayoutControl, XtraReports vb.) |
| Veritabanı | SQLite (dosya tabanlı) |
| Veri erişimi | Entity Framework Core |
| Yapay zekâ | [Kullanılan servis: ör. Google Gemini API] |
| Sürüm kontrolü | Git & GitHub |

> **Neden SQLite?** Proje, Apple Silicon bir Mac üzerinde sanal makinede çalışan Windows 11 (ARM64) ile geliştirilmektedir. SQL Server bu mimaride kurulamadığı için, föyde izin verilen veritabanlarından biri olan ve kurulum gerektirmeyen SQLite tercih edilmiştir.

---

## 🗂️ Proje Yapısı (Katmanlı Mimari)

```
SinemaBiletSistemi/
├── SinemaBiletSistemi.UI/          # Arayüz katmanı (DevExpress formları)
├── SinemaBiletSistemi.Business/    # İş mantığı (servisler, doğrulama kuralları)
├── SinemaBiletSistemi.DataAccess/  # Veri erişimi (DbContext, repository sınıfları)
├── SinemaBiletSistemi.Entities/    # Varlık sınıfları (Film, Salon, Koltuk, Seans, Bilet, Musteri)
└── docs/                           # Rapor, ER şeması ve ekran görüntüleri
```

---

## 🗄️ Veritabanı Tasarımı

| Tablo | Açıklama |
|---|---|
| `Filmler` | Film bilgileri |
| `Salonlar` | Salon adı ve kapasitesi |
| `Koltuklar` | Salona bağlı koltuklar (sıra harfi, koltuk numarası) |
| `Seanslar` | Film + salon + tarih/saat + fiyat |
| `Musteriler` | Müşteri bilgileri |
| `Biletler` | Seans + koltuk + müşteri + bilet türü + ödenen tutar |

**İlişkiler:**
- Bir salonun birden çok koltuğu vardır.
- Bir film birden çok seansta, bir salon da birden çok seansta yer alabilir.
- Bir seansta birden çok bilet satılır, ancak her koltuk bir seans için yalnızca bir kez satılabilir.
- Bir müşterinin birden çok bileti olabilir.

ER şeması: `docs/er-diyagrami.png` *(eklenecek)*

---

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler
- Windows 10/11
- Visual Studio 2026 (**.NET masaüstü geliştirme** iş yükü ile)
- DevExpress WinForms v26.1 (deneme ya da lisanslı sürüm)
- *(İsteğe bağlı)* Veritabanını görüntülemek için DB Browser for SQLite

> SQLite dosya tabanlı olduğu için ayrı bir veritabanı sunucusu kurmaya gerek yoktur. Veritabanı dosyası (`sinema.db`) ilk çalıştırmada oluşturulur.

### Adımlar

1. **Repoyu klonlayın:**
   ```bash
   git clone https://github.com/ebrarsude/SinemaBiletSistemi.git
   ```

2. **Ayar dosyasını oluşturun:**
   `appsettings.example.json` dosyasını kopyalayıp adını `appsettings.json` yapın. Ardından kendi yapay zekâ API anahtarınızı yazın.
   > ⚠️ `appsettings.json` dosyası `.gitignore` ile repo dışında tutulur. API anahtarları, bağlantı dizeleri ve parolalar repoya yüklenmez.

3. **Çözümü açın:**
   `SinemaBiletSistemi.sln` dosyasını Visual Studio 2026 ile açın.

4. **Veritabanını oluşturun:**
   *Araçlar → NuGet Paket Yöneticisi → Paket Yöneticisi Konsolu* menüsünü açıp şu komutu çalıştırın:
   ```powershell
   Update-Database
   ```

5. **Uygulamayı çalıştırın:**
   `SinemaBiletSistemi.UI` projesini başlangıç projesi yapıp **F5** tuşuna basın.

---

## 🧩 Kullanılan OOP Kavramları

| Kavram | Projede kullanıldığı yer |
|---|---|
| Sınıflar ve nesneler | `Film`, `Salon`, `Koltuk`, `Seans`, `Bilet`, `Musteri` varlık sınıfları |
| Kapsülleme | Property'lerde doğrulama (ör. bilet fiyatı negatif olamaz) |
| Kalıtım | `BaseEntity` (Id, OlusturmaTarihi) → tüm varlıklar |
| Çok biçimlilik | `BiletTuru` alt sınıflarında farklı fiyat hesaplama (`TamBilet`, `OgrenciBilet`) |
| Soyut sınıf / Interface | `IRepository<T>`, `IOneriServisi` |
| Generic yapılar | `GenericRepository<T>` |
| Koleksiyonlar | `List<Koltuk>`, `Dictionary<string, Koltuk>` (koltuk haritası) |
| İstisna yönetimi | Veritabanı ve API çağrılarında `try/catch` ile kullanıcıya anlamlı mesajlar |
| Katmanlı mimari | Arayüz — iş mantığı — veri erişimi ayrımı |

---

## 🤖 Yapay Zekâ Kullanımı

- **Uygulama özelliği olarak:** [Servis adı] ile film öneri asistanı. Kullanıcının yazdığı tercihler (ör. *"aksiyon seviyorum, 2 saatten kısa olsun"*) ve vizyondaki filmler modele gönderilir; model uygun filmleri gerekçesiyle önerir.
- **Geliştirme sürecinde:** [Kod yardımı için kullanılan yapay zekâ araçları ve hangi amaçla kullanıldıkları]

---

## 📸 Ekran Görüntüleri

*(Uygulama geliştikçe eklenecek)*

| Ana ekran | Koltuk seçimi | Raporlar |
|---|---|---|
| ![](docs/ekran-ana.png) | ![](docs/ekran-koltuk.png) | ![](docs/ekran-rapor.png) |

---

## ✅ Dönem Projesi Gereksinimleri

| Gereksinim | Durum |
|---|---|
| Visual Studio & C# ile Windows Forms uygulaması | 🚧 |
| DevExpress arayüz bileşenleri | 🚧 |
| Access dışında bir veritabanı (SQLite) | 🚧 |
| Birden fazla ilişkili tablo | 🚧 |
| CRUD işlemleri (ekle / listele / güncelle / sil) | 🚧 |
| Girdi doğrulama ve anlamlı hata mesajları | 🚧 |
| OOP kavramları ve katmanlı yapı | 🚧 |
| Raporlama / dışa aktarma | 🚧 |
| Yapay zekâ entegrasyonu | 🚧 |
| GitHub: düzenli commit geçmişi ve README | ✅ |
| Gizli bilgilerin `.gitignore` ile hariç tutulması | ✅ |

---

## 📄 Lisans

Bu proje eğitim amaçlı olarak geliştirilmiştir.

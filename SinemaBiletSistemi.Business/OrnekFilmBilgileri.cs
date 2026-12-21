using SinemaBiletSistemi.DataAccess;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Örnek filmlerin yönetmen, oyuncu ve konu bilgileri.
    /// Oyuncu bilgisi henüz girilmemiş örnek filmlere bir kez uygulanır; kullanıcının sonradan
    /// yaptığı düzenlemelerin üzerine yazmaz. (Konu özetleri proje için kısaca yazılmıştır.)
    /// </summary>
    internal static class OrnekFilmBilgileri
    {
        private sealed record Bilgi(string Yonetmen, string Oyuncular, string Konu, int? Sure = null, double? Puan = null);

        private static readonly Dictionary<string, Bilgi> bilgiler = new()
        {
            ["Yıldızlararası"] = new("Christopher Nolan",
                "Matthew McConaughey, Anne Hathaway, Jessica Chastain, Michael Caine",
                "Kuraklık ve toz fırtınalarıyla yaşanmaz hale gelen Dünya'da eski pilot Cooper, insanlığa yeni bir yuva " +
                "aramak için bir solucan deliğinden geçen ekibe katılır. Uzayda geçen her saat, Dünya'da bıraktığı " +
                "çocukları için yıllar demektir."),

            ["Başlangıç"] = new("Christopher Nolan",
                "Leonardo DiCaprio, Joseph Gordon-Levitt, Elliot Page, Tom Hardy, Marion Cotillard",
                "Rüyaların içine girerek sır çalan Dom Cobb'a, ailesine dönebilmesi karşılığında imkânsız bir iş teklif edilir: " +
                "bir fikri çalmak değil, birinin zihnine yerleştirmek. Ekibiyle iç içe geçmiş rüya katmanlarına iner."),

            ["Kara Şövalye"] = new("Christopher Nolan",
                "Christian Bale, Heath Ledger, Aaron Eckhart, Gary Oldman, Maggie Gyllenhaal",
                "Batman, Komiser Gordon ve savcı Harvey Dent ile Gotham'daki organize suçu bitirmeye çok yaklaşmıştır. " +
                "Ancak şehri kaosa sürüklemekten zevk alan Joker ortaya çıkınca, kahramanlık ile adalet arasındaki çizgi bulanıklaşır."),

            ["Dune: Çöl Gezegeni Bölüm İki"] = new("Denis Villeneuve",
                "Timothée Chalamet, Zendaya, Rebecca Ferguson, Javier Bardem, Austin Butler, Florence Pugh",
                "Ailesini yok eden ihanetten sonra Paul Atreides, çöl gezegeni Arrakis'te Fremen halkının arasına katılır. " +
                "Chani'ye olan sevgisi ile insanlığın geleceğini değiştirecek kehanet arasında zor bir seçim yapmak zorundadır."),

            ["Ters Yüz 2"] = new("Kelsey Mann",
                "Amy Poehler, Maya Hawke, Kensington Tallman, Tony Hale, Lewis Black (orijinal seslendirme)",
                "Ergenliğe adım atan Riley'nin zihnindeki merkeze Kaygı, İmrenme, Can Sıkıntısı ve Utanç adlı yeni duygular gelir. " +
                "Neşe ve arkadaşları, Riley'nin kim olduğunu belirleyen inançları korumak için yeni duygularla mücadele eder."),

            ["Coco"] = new("Lee Unkrich",
                "Anthony Gonzalez, Gael García Bernal, Benjamin Bratt, Alanna Ubach (orijinal seslendirme)",
                "Ailesinin müziği yasakladığı küçük Miguel, Ölüler Günü'nde kendini atalarının renkli dünyasında bulur. " +
                "Sevdiği müzisyenin izini sürerken ailesinin gizli kalmış hikâyesini öğrenir."),

            ["Kış Uykusu"] = new("Nuri Bilge Ceylan",
                "Haluk Bilginer, Melisa Sözen, Demet Akbağ",
                "Kapadokya'da otel işleten emekli tiyatro oyuncusu Aydın, kış bastırınca genç karısı ve kız kardeşiyle " +
                "aynı çatı altında sıkışıp kalır. Uzun konuşmalar, aralarındaki gerilimleri ve Aydın'ın kendini görme biçimini sorgular."),

            ["Aile Arasında"] = new("Ozan Açıktan",
                "Engin Günaydın, Demet Evgar, Erdal Özyağcılar, Devrim Yakut",
                "Uzun ilişkileri aynı gün biten Fikret ile müzikhol şarkıcısı Solmaz tesadüfen tanışır. Solmaz'ın kızı Zeynep, " +
                "ailesi hakkında yalan söylediği Adanalı sevgilisiyle evlenmeye karar verince Fikret kendini hayatının rolünü " +
                "oynarken bulur.", Sure: 124),

            ["Gladyatör II"] = new("Ridley Scott",
                "Paul Mescal, Pedro Pascal, Denzel Washington, Connie Nielsen, Joseph Quinn",
                "Yurdu Roma ordusu tarafından ele geçirilen Lucius, esir alınıp gladyatör olarak satılır. Kolezyum'da hayatta " +
                "kalmak için savaşırken geçmişiyle ve Roma'nın geleceğiyle yüzleşir."),

            ["Kayıp Ada"] = new("Brad Silberling",
                "Will Ferrell, Anna Friel, Danny McBride",
                "Gözden düşmüş bilim insanı Rick Marshall, asistanı Holly ve hediyelik eşyacı Will ile birlikte bir zaman " +
                "girdabına kapılır. Kendilerini dinozorlar ve tuhaf yaratıklarla dolu bir dünyada bulan ekip, eve dönmenin " +
                "yolunu arar.", Sure: 102, Puan: 5.3),
        };

        public static void Uygula(SinemaDbContext db)
        {
            bool degisti = false;
            foreach (var film in db.Filmler.Where(f => f.Oyuncular == null).ToList())
            {
                if (!bilgiler.TryGetValue(film.Ad, out var b))
                    continue;
                film.Yonetmen = b.Yonetmen;
                film.Oyuncular = b.Oyuncular;
                film.Aciklama = b.Konu;
                if (b.Sure.HasValue) film.SureDakika = b.Sure.Value;
                if (b.Puan.HasValue) film.Puan = b.Puan.Value;
                degisti = true;
            }
            if (degisti)
                db.SaveChanges();
        }
    }
}

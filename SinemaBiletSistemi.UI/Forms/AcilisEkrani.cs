using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>
    /// Uygulama açılırken gösterilen sinematik açılış ekranı.
    /// Veritabanı arka planda hazırlanırken logo büyüyerek belirir, perde ışığı süzülür
    /// ve ilerleme çubuğu dolar. İş bitince (en az kısa bir süre gösterildikten sonra) kendiliğinden kapanır.
    /// </summary>
    [DesignerCategory("")]
    public class AcilisEkrani : Form
    {
        private const int EnAzSureMs = 1800;

        private readonly System.Windows.Forms.Timer zamanlayici = new() { Interval = 16 };
        private readonly DateTime baslangic = DateTime.Now;
        private readonly Task is_;
        private readonly SinemaArkaPlani zemin;
        private string durumMetni = "Salon hazırlanıyor…";
        private float ilerleme;

        /// <summary>Arka planda yapılan işte hata olduysa burada döner.</summary>
        public Exception? Hata { get; private set; }

        private static readonly string[] Mesajlar =
        {
            "Salon hazırlanıyor…",
            "Koltuklar diziliyor…",
            "Seanslar yükleniyor…",
            "Patlamış mısırlar hazırlanıyor…",
            "Işıklar kararıyor…"
        };

        private AcilisEkrani(Action calistir)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(640, 380);
            ShowInTaskbar = true;
            Text = Marka.Ad;
            Opacity = 0;
            DoubleBuffered = true;

            // Zemin: uygulamanın sinematik arka planı, üzerine logo ve yazılar çizilir
            zemin = new CizimliZemin(this) { Dock = DockStyle.Fill };
            Controls.Add(zemin);

            // Köşeleri yuvarlat
            Load += (_, _) =>
            {
                using var yol = Tema.Yuvarlak(new RectangleF(0, 0, Width, Height), 18);
                Region = new Region(yol);
            };

            is_ = Task.Run(calistir);

            zamanlayici.Tick += (_, _) => Ilerle();
            Shown += (_, _) => zamanlayici.Start();
        }

        /// <summary>
        /// Açılış ekranını gösterir, verilen işi arka planda çalıştırır ve iş bitince kapanır.
        /// İşte hata oluşursa hata döndürülür (çağıran taraf kullanıcıya bildirir).
        /// </summary>
        public static Exception? Calistir(Action calistir)
        {
            using var ekran = new AcilisEkrani(calistir);
            ekran.ShowDialog();
            return ekran.Hata;
        }

        private double GecenMs => (DateTime.Now - baslangic).TotalMilliseconds;

        private void Ilerle()
        {
            double gecen = GecenMs;

            // Belirme
            Opacity = Math.Min(1.0, gecen / 350.0);

            // İş bitmediyse çubuk %90'a kadar yavaşça dolar, bitince %100'e koşar
            float hedef = is_.IsCompleted ? 1f : (float)Math.Min(0.9, gecen / (EnAzSureMs * 1.6));
            ilerleme += (hedef - ilerleme) * 0.12f;
            durumMetni = is_.IsCompleted
                ? "Hazır!"
                : Mesajlar[(int)(gecen / 700) % Mesajlar.Length];

            zemin.Invalidate();

            if (is_.IsCompleted && gecen >= EnAzSureMs && ilerleme > 0.985f)
            {
                zamanlayici.Stop();
                if (is_.Exception != null)
                    Hata = is_.Exception.InnerException ?? is_.Exception;
                Close();
            }
        }

        private void IcerikCiz(Graphics g, Size boyut)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            double gecen = GecenMs;

            // Logo: hafif "zıplayarak" büyür, sonra yavaşça nefes alır
            float t = (float)Math.Min(1.0, gecen / 650.0);
            float buyume = 1f - (float)Math.Pow(1 - t, 3);
            float nefes = 1f + 0.03f * (float)Math.Sin(gecen / 380.0);
            float olcek = 1.25f * buyume * nefes;
            var merkez = new PointF(boyut.Width / 2f, 120);

            // Logonun arkasında parlayan hale
            Tema.IsikHalkasi(g, merkez, 110, Tema.Vurgu, (int)(110 * buyume));
            if (olcek > 0.05f)
                Marka.LogoCiz(g, merkez, olcek);

            // Ad ve slogan (aşağıdan kayarak belirir)
            float yaziT = (float)Math.Clamp((gecen - 250) / 500.0, 0, 1);
            int alfa = (int)(255 * yaziT);
            float kayma = 14 * (1 - yaziT);
            var ortala = new StringFormat { Alignment = StringAlignment.Center };
            using (var adFont = new Font("Segoe UI Semibold", 30f))
            using (var beyaz = new SolidBrush(Color.FromArgb(alfa, 255, 255, 255)))
                g.DrawString(Marka.Ad, adFont, beyaz, new RectangleF(0, 188 + kayma, boyut.Width, 56), ortala);
            using (var sloganFont = new Font("Segoe UI", 10.5f))
            using (var soluk = new SolidBrush(Color.FromArgb((int)(alfa * 0.75), 255, 255, 255)))
                g.DrawString(Marka.Slogan, sloganFont, soluk, new RectangleF(0, 242 + kayma, boyut.Width, 24), ortala);

            // İlerleme çubuğu
            var cubuk = new RectangleF(120, 300, boyut.Width - 240, 6);
            using (var yol = Tema.Yuvarlak(cubuk, 3))
            using (var bos = new SolidBrush(Color.FromArgb(50, 255, 255, 255)))
                g.FillPath(bos, yol);
            if (ilerleme > 0.01f)
            {
                var dolu = new RectangleF(cubuk.X, cubuk.Y, Math.Max(6, cubuk.Width * ilerleme), cubuk.Height);
                using var yol = Tema.Yuvarlak(dolu, 3);
                using var firca = new LinearGradientBrush(new RectangleF(cubuk.X - 1, cubuk.Y, cubuk.Width + 2, cubuk.Height),
                    Tema.Mor, Tema.Vurgu, 0f);
                g.FillPath(firca, yol);
                Tema.IsikHalkasi(g, new PointF(dolu.Right, dolu.Y + 3), 16, Color.White, 90);
            }

            using (var durumFont = new Font("Segoe UI", 9f))
            using (var soluk = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
            {
                g.DrawString(durumMetni, durumFont, soluk, new RectangleF(0, 314, boyut.Width, 20), ortala);
                g.DrawString("Sürüm " + Marka.Surum, durumFont, soluk, new RectangleF(0, boyut.Height - 30, boyut.Width - 18,
                    20), new StringFormat { Alignment = StringAlignment.Far });
            }

            using var kenar = new Pen(Color.FromArgb(70, 255, 255, 255), 1.5f);
            using var cerceve = Tema.Yuvarlak(new RectangleF(0.75f, 0.75f, boyut.Width - 1.5f, boyut.Height - 1.5f), 18);
            g.DrawPath(kenar, cerceve);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                zamanlayici.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>Sinematik arka planın üzerine açılış ekranının içeriğini çizen zemin.</summary>
        [DesignerCategory("")]
        private sealed class CizimliZemin : SinemaArkaPlani
        {
            private readonly AcilisEkrani sahibi;
            public CizimliZemin(AcilisEkrani sahibi) { this.sahibi = sahibi; ZorlaKoyu = true; }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                sahibi.IcerikCiz(e.Graphics, ClientSize);
            }
        }
    }
}

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Kullanıcının girdiği bilgiler bir iş kuralına uymadığında fırlatılan özel istisna.
    /// Alan: hatanın hangi giriş kutusuyla ilgili olduğu (arayüz o kutuyu işaretler).
    /// </summary>
    public class DogrulamaHatasi : Exception
    {
        public string? Alan { get; }

        public DogrulamaHatasi(string mesaj, string? alan = null) : base(mesaj)
        {
            Alan = alan;
        }
    }
}

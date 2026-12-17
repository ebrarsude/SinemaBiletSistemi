using System.Linq.Expressions;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.DataAccess.Repositories
{
    /// <summary>
    /// Bütün varlıklar için ortak veri erişim işlemleri (generic arayüz).
    /// T yalnızca BaseEntity'den türeyen sınıflar olabilir.
    /// </summary>
    public interface IRepository<T> where T : BaseEntity
    {
        T? GetirId(int id);

        List<T> Listele(Expression<Func<T, bool>>? filtre = null);

        /// <summary>İlişkili verilerle (Include) birlikte sorgu yazmak için.</summary>
        IQueryable<T> Sorgu();

        bool VarMi(Expression<Func<T, bool>> kosul);

        void Ekle(T varlik);

        void Guncelle(T varlik);

        void Sil(T varlik);

        int Kaydet();
    }
}

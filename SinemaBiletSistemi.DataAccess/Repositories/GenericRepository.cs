using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.DataAccess.Repositories
{
    /// <summary>
    /// IRepository arayüzünün Entity Framework Core ile yazılmış genel (generic) uygulaması.
    /// Film, Salon, Seans gibi her varlık için ayrı ayrı kod yazmaya gerek bırakmaz.
    /// </summary>
    public class GenericRepository<T> : IRepository<T> where T : BaseEntity
    {
        protected readonly SinemaDbContext Db;
        protected readonly DbSet<T> Tablo;

        public GenericRepository(SinemaDbContext db)
        {
            Db = db;
            Tablo = db.Set<T>();
        }

        public virtual T? GetirId(int id) => Tablo.Find(id);

        public virtual List<T> Listele(Expression<Func<T, bool>>? filtre = null)
        {
            IQueryable<T> sorgu = Tablo.AsNoTracking();
            if (filtre != null)
                sorgu = sorgu.Where(filtre);
            return sorgu.ToList();
        }

        public virtual IQueryable<T> Sorgu() => Tablo.AsQueryable();

        public virtual bool VarMi(Expression<Func<T, bool>> kosul) => Tablo.Any(kosul);

        public virtual void Ekle(T varlik) => Tablo.Add(varlik);

        public virtual void Guncelle(T varlik) => Tablo.Update(varlik);

        public virtual void Sil(T varlik) => Tablo.Remove(varlik);

        public int Kaydet() => Db.SaveChanges();
    }
}

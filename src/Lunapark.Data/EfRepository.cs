using System.Linq.Expressions;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Lunapark.Data;

/// <summary>IRepository arayüzünün Entity Framework Core ile yazılmış hali.</summary>
public class EfRepository<T> : IRepository<T> where T : TemelVarlik
{
    private readonly DbSet<T> _tablo;

    public EfRepository(LunaparkDbContext db) => _tablo = db.Set<T>();

    public T? Getir(int id) => _tablo.Find(id);
    public T? Bul(Expression<Func<T, bool>> kosul) => _tablo.FirstOrDefault(kosul);
    public List<T> Listele(Expression<Func<T, bool>>? kosul = null)
        => (kosul is null ? _tablo : _tablo.Where(kosul)).ToList();
    public bool VarMi(Expression<Func<T, bool>> kosul) => _tablo.Any(kosul);
    public void Ekle(T varlik) => _tablo.Add(varlik);
    public void Sil(T varlik) => _tablo.Remove(varlik);
}

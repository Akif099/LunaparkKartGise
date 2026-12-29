using System.Linq.Expressions;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Arayuzler;

/// <summary>Her tablo için ortak veri erişim işlemleri.</summary>
public interface IRepository<T> where T : TemelVarlik
{
    T? Getir(int id);
    T? Bul(Expression<Func<T, bool>> kosul);

    /// <param name="iliskiler">Birlikte getirilecek bağlı kayıtlar, ör. "Vardiya.Gise".</param>
    List<T> Listele(Expression<Func<T, bool>>? kosul = null, params string[] iliskiler);
    bool VarMi(Expression<Func<T, bool>> kosul);
    void Ekle(T varlik);
    void Sil(T varlik);
}

namespace Lunapark.Core.Varliklar;

public class Gise : KilitlenebilirVarlik
{
    private Gise() { } // EF Core için

    public Gise(string ad) => Ad = AdDogrula(ad);

    public override string TurAdi => "Gişe";
}

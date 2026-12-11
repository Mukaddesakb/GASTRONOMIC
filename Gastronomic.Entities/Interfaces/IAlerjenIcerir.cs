namespace Gastronomic.Entities.Interfaces
{
    public interface IAlerjenIcerir
    {
        string AlerjenBilgisi { get; set; }
        List<string> AlerjenListesiGetir();
        bool AlerjenVarMi(string alerjenAdi);
    }
}
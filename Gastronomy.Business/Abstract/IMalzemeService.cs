using Gastronomy.Entities.Abstract;

namespace Gastronomy.Business.Abstract
{
    public interface IMalzemeService : IGenericService<Malzeme>
    {
        decimal PismisMaliyetHesapla(int malzemeId, decimal hedefGramaj);
    }
}
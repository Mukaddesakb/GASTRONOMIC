using System.Collections.Generic;
using Gastronomic.Entities.Abstract;

namespace Gastronomic.Business.Abstract
{
    public interface IMalzemeService : IGenericService<Malzeme>
    {
        decimal PismisMaliyetHesapla(int malzemeId, decimal hedefGramaj);
    }
}
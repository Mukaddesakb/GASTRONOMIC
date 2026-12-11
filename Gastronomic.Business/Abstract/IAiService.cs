using System.Collections.Generic;
using System.Threading.Tasks;
using Gastronomic.Entities.Dtos;

namespace Gastronomic.Business.Abstract
{
    public interface IAiService
    {
        Task<AiTarifResponseDto> EldekiMalzemelerdenTarifUretAsync(
            List<string> malzemeler,
            List<string> baharatlar,
            int porsiyon);

        Task<string> TarifHakkindaSoruSorAsync(
            string tarifAdi,
            string tarifIcerigi,
            List<string> kullanilanMalzemeler,
            List<(string Rol, string Mesaj)> sohbetGecmisi,
            string kullaniciSorusu);
    }
}

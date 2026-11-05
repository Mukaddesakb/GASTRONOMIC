using Gastronomy.Entities.Dtos;

namespace Gastronomy.Business.Abstract
{
    public interface IAiService
    {
        Task<AiTarifResponseDto?> EldekiMalzemelerdenTarifUretAsync(List<string> malzemeler, int porsiyon, string apiKey);
    }
}

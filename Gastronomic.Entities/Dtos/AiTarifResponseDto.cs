using System.Collections.Generic;

namespace Gastronomic.Entities.Dtos
{
    public class AiTarifResponseDto
    {
        public string TarifAdi { get; set; } = string.Empty;
        public int HazirlanmaSuresiDk { get; set; }
        public List<string> OnerilenBaharatlar { get; set; } = new();
        public List<string> HazirlanisAdimlari { get; set; } = new();
    }
}
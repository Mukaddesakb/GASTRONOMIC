
using System.Text;
using Gastronomy.Business.Abstract;
using Gastronomy.Entities.Dtos;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Gastronomy.Business.Concrete
{
    public class GeminiManager : IAiService
    {
        private readonly HttpClient _httpClient;

        public GeminiManager()
        {
            _httpClient = new HttpClient();
        }

        public async Task<AiTarifResponseDto?> EldekiMalzemelerdenTarifUretAsync(List<string> malzemeler, int porsiyon, string apiKey)
        {
            if (malzemeler == null || !malzemeler.Any())
                throw new ArgumentException("Tarif türetmek için en az bir malzeme seçilmelidir.");

            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("Gemini API anahtarı boş olamaz.");

            string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            string malzemeListesi = string.Join(", ", malzemeler);

            // AI'a verilecek özel structured prompt (JSON formatı zorlaması)
            string prompt = $@"Sen gurme bir şefsin. Eldeki malzemeler: {malzemeListesi}. 
Porsiyon sayısı: {porsiyon}.
Lütfen bu malzemelerle yapılabilecek harika bir tarif üret. 
Yanıtını SADECE aşağıdaki JSON formatında ver, başka hiçbir açıklama veya markdown bloğu (```json gibi) EKLEME:
{{
  ""TarifAdi"": ""Tarifin Adı"",
  ""HazirlanmaSuresiDk"": 25,
  ""OnerilenBaharatlar"": [""Karabiber"", ""Kekik""],
  ""HazirlanisAdimlari"": [""Adım 1..."", ""Adım 2...""]
}}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            string jsonContent = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _httpClient.PostAsync(endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                string errorResponse = await response.Content.ReadAsStringAsync();
                throw new Exception($"Gemini API Hatası ({response.StatusCode}): {errorResponse}");
            }

            string responseJson = await response.Content.ReadAsStringAsync();
            JObject parsedJson = JObject.Parse(responseJson);

            string rawAiText = parsedJson["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString() ?? "";

            // Temizlik: Markdown kod blokları varsa arındır
            rawAiText = rawAiText.Replace("```json", "").Replace("```", "").Trim();

            AiTarifResponseDto? tarifDto = JsonConvert.DeserializeObject<AiTarifResponseDto>(rawAiText);
            return tarifDto;
        }
    }
}
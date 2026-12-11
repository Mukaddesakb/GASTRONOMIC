using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Gastronomic.Business.Abstract;
using Gastronomic.Entities.Dtos;

namespace Gastronomic.Business.Concrete
{
    public class GeminiManager : IAiService
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

        private static List<string>? _hesaptakiAktifModeller;

        private static readonly string[] _mutfakStilleri =
        {
            "Modern Türk ve Anadolu mutfağı dokunuşlarıyla",
            "Akdeniz ve Ege mutfağı teknikleriyle",
            "Klasik Fransız bistronomi pişirme teknikleriyle",
            "Gurme restoran sunumu ve zengin sos dengesiyle",
            "Ev sıcaklığında ama profesyonel şef teknikleriyle"
        };

        private static string ApiAnahtariniGetir()
        {
            string? hamAnahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

            if (string.IsNullOrWhiteSpace(hamAnahtar))
                hamAnahtar = AppSettingsOkuyucu(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json"));

            if (string.IsNullOrWhiteSpace(hamAnahtar))
            {
                var dizin = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
                for (int i = 0; i < 6 && dizin != null; i++)
                {
                    hamAnahtar = AppSettingsOkuyucu(Path.Combine(dizin.FullName, "appsettings.json"))
                              ?? AppSettingsOkuyucu(Path.Combine(dizin.FullName, "Gastronomic.UI", "appsettings.json"));

                    if (!string.IsNullOrWhiteSpace(hamAnahtar))
                        break;

                    dizin = dizin.Parent;
                }
            }

            if (string.IsNullOrWhiteSpace(hamAnahtar))
                throw new InvalidOperationException("appsettings.json dosyasında 'GeminiApiKey' bulunamadı.");

            string temizAnahtar = new string(hamAnahtar
                .Where(c => !char.IsWhiteSpace(c) && c != '"' && c != '\'')
                .ToArray());

            if (string.IsNullOrWhiteSpace(temizAnahtar))
                throw new InvalidOperationException("appsettings.json içindeki GeminiApiKey değeri boş.");

            return temizAnahtar;
        }

        private static string? AppSettingsOkuyucu(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
                return null;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(dosyaYolu, Encoding.UTF8));
                if (doc.RootElement.TryGetProperty("GeminiApiKey", out var prop))
                {
                    string? deger = prop.GetString();
                    if (!string.IsNullOrWhiteSpace(deger) && !deger.Contains("BURAYA_"))
                        return deger;
                }
            }
            catch
            {
                // Diğer yolları dene
            }

            return null;
        }

        private static async Task<List<string>> HesaptakiModelleriGetirAsync(string encodedKey)
        {
            if (_hesaptakiAktifModeller != null && _hesaptakiAktifModeller.Count > 0)
                return _hesaptakiAktifModeller;

            var bulunanlar = new List<string>();

            try
            {
                var uriBuilder = new UriBuilder("https", "generativelanguage.googleapis.com")
                {
                    Path = "/v1beta/models",
                    Query = $"key={encodedKey}"
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                using var response = await _httpClient.GetAsync(uriBuilder.Uri, cts.Token);

                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync(cts.Token);
                    using var doc = JsonDocument.Parse(json);

                    if (doc.RootElement.TryGetProperty("models", out var modelsArr))
                    {
                        foreach (var m in modelsArr.EnumerateArray())
                        {
                            if (!m.TryGetProperty("name", out var nameProp))
                                continue;

                            string fullName = nameProp.GetString() ?? "";
                            string shortName = fullName.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                                ? fullName.Substring("models/".Length)
                                : fullName;

                            if (string.IsNullOrWhiteSpace(shortName))
                                continue;

                            bool generateDestekli = false;
                            if (m.TryGetProperty("supportedGenerationMethods", out var methodsArr))
                            {
                                foreach (var method in methodsArr.EnumerateArray())
                                {
                                    if (string.Equals(method.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase))
                                    {
                                        generateDestekli = true;
                                        break;
                                    }
                                }
                            }

                            if (!generateDestekli)
                                continue;

                            string lower = shortName.ToLowerInvariant();
                            if (lower.Contains("embedding") || lower.Contains("imagen") ||
                                lower.Contains("veo") || lower.Contains("tts") ||
                                lower.Contains("audio") || lower.Contains("image") ||
                                lower.Contains("robotics") || lower.Contains("computer-use"))
                            {
                                continue;
                            }

                            bulunanlar.Add(shortName);
                        }
                    }
                }
            }
            catch
            {
                // Liste çekilemezse varsayılan modele düş
            }

            var sirali = new List<string>();
            void Ekle(Func<string, bool> kosul)
            {
                foreach (var item in bulunanlar.Where(kosul))
                {
                    if (!sirali.Contains(item, StringComparer.OrdinalIgnoreCase))
                        sirali.Add(item);
                }
            }

            Ekle(m => m.Equals("gemini-3.8-flash", StringComparison.OrdinalIgnoreCase));
            Ekle(m => m.StartsWith("gemini-3", StringComparison.OrdinalIgnoreCase) && m.Contains("flash", StringComparison.OrdinalIgnoreCase));
            Ekle(m => m.Contains("flash", StringComparison.OrdinalIgnoreCase));
            Ekle(m => m.StartsWith("gemma-3-27b", StringComparison.OrdinalIgnoreCase));
            Ekle(m => m.StartsWith("gemma-3", StringComparison.OrdinalIgnoreCase));

            if (sirali.Count == 0)
                sirali.Add("gemini-3.8-flash");

            _hesaptakiAktifModeller = sirali;
            return sirali;
        }

        public async Task<AiTarifResponseDto> EldekiMalzemelerdenTarifUretAsync(
            List<string> malzemeler,
            List<string> baharatlar,
            int porsiyon)
        {
            bool tatliMi = malzemeler.Any(m =>
                m.Contains("TATLI / PASTACILIK", StringComparison.OrdinalIgnoreCase));

            var temizMalzemeler = malzemeler
                .Where(m => !m.StartsWith("İSTENEN REÇETE TÜRÜ:", StringComparison.OrdinalIgnoreCase) &&
                            !m.StartsWith("DAHA ÖNCE ÜRETİLENLER:", StringComparison.OrdinalIgnoreCase))
                .ToList();

            string oncekiTariflerNotu = malzemeler
                .FirstOrDefault(m => m.StartsWith("DAHA ÖNCE ÜRETİLENLER:", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

            string stilIpucu = _mutfakStilleri[Random.Shared.Next(_mutfakStilleri.Length)];
            string kategoriTanimi = tatliMi
                ? "Ödüllü bir Pastane Şefi olarak SADECE TATLI / PASTACILIK reçetesi üret."
                : "Michelin deneyimli bir Baş Şef olarak SADECE TUZLU ANA YEMEK / MUTFAK reçetesi üret.";

            var prompt = new StringBuilder();
            prompt.AppendLine(kategoriTanimi);
            prompt.AppendLine($"Stil: {stilIpucu}. Porsiyon: {porsiyon} kişilik.");
            prompt.AppendLine($"ANA MALZEMELER (TAMAMINI KULLAN): {string.Join(", ", temizMalzemeler)}");
            prompt.AppendLine($"BAHARAT / AROMALAR: {(baharatlar.Any() ? string.Join(", ", baharatlar) : "Malzemelere uygun dengeli baharatlar öner")}");
            if (!string.IsNullOrWhiteSpace(oncekiTariflerNotu))
                prompt.AppendLine($"{oncekiTariflerNotu} (Farklı bir tarif adı ve pişirme tekniği kullan.)");

            prompt.AppendLine();
            prompt.AppendLine("KURALLAR:");
            prompt.AppendLine("1. Verilen ana malzemelerin tamamını kullan; listede olmayan ekstra et, sebze veya meyve ekleme (sadece su, tuz, yağ, un/şeker gibi temel bağlayıcılar kullanılabilir).");
            prompt.AppendLine("2. Tam 7 net, öz ve öğretici adım yaz (her adım 1-2 kısa cümle olsun).");
            prompt.AppendLine($"3. 1. adımda tüm malzemelerin {porsiyon} kişilik net gramaj / ml / kaşık ölçülerini listele.");
            prompt.AppendLine("4. Diğer adımlarda pişirme derecesi (°C / ateş seviyesi), dakika süresi, kıvam ipucu ve sunum püf noktasını belirt.");
            prompt.AppendLine("5. SADECE geçerli JSON nesnesi döndür, ek açıklama yazma:");
            prompt.AppendLine("{\"TarifAdi\":\"...\",\"HazirlanmaSuresiDk\":35,\"OnerilenBaharatlar\":[\"...\"],\"HazirlanisAdimlari\":[\"Ölçülü Malzeme Listesi: ...\",\"Ön Hazırlık: ...\"]}");

            string temizJson = await GeminiIstegiGonderAsync(prompt.ToString(), temperature: 0.85, jsonBekleniyor: true);
            return TarifDtoCozumle(temizJson);
        }

        public async Task<string> TarifHakkindaSoruSorAsync(
            string tarifAdi,
            string tarifIcerigi,
            List<string> kullanilanMalzemeler,
            List<(string Rol, string Mesaj)> sohbetGecmisi,
            string kullaniciSorusu)
        {
            var prompt = new StringBuilder();
            prompt.AppendLine("Sen Gastronomic AI uygulamasının Baş Şefisin. Kullanıcının aktif tarifiyle ilgili sorusunu kısa, net ve uygulanabilir şekilde yanıtla.");
            prompt.AppendLine($"TARİF: {tarifAdi} | MALZEMELER: {string.Join(", ", kullanilanMalzemeler)}");
            prompt.AppendLine("REÇETE ÖZETİ:");
            prompt.AppendLine(tarifIcerigi);

            if (sohbetGecmisi.Any())
            {
                prompt.AppendLine("SON KONUŞMA:");
                foreach (var (rol, mesaj) in sohbetGecmisi.TakeLast(6))
                    prompt.AppendLine($"- {rol}: {mesaj}");
            }

            prompt.AppendLine($"SORU: {kullaniciSorusu}");
            prompt.AppendLine("KURAL: Alternatif malzeme sorulursa ölçü oranı ver, teknik sorulursa derece/dakika belirt. Doğrudan düz Türkçe metin yaz.");

            return (await GeminiIstegiGonderAsync(prompt.ToString(), temperature: 0.7, jsonBekleniyor: false)).Trim();
        }

        private async Task<string> GeminiIstegiGonderAsync(string promptMetni, double temperature, bool jsonBekleniyor)
        {
            string apiKey = ApiAnahtariniGetir();
            string encodedKey = Uri.EscapeDataString(apiKey);
            var modeller = await HesaptakiModelleriGetirAsync(encodedKey);
            var hataDetaylari = new List<string>();

            foreach (var model in modeller.Take(3))
            {
                int denemeSayisi = model.Equals("gemini-3.8-flash", StringComparison.OrdinalIgnoreCase) ? 2 : 1;

                for (int deneme = 1; deneme <= denemeSayisi; deneme++)
                {
                    try
                    {
                        var uriBuilder = new UriBuilder("https", "generativelanguage.googleapis.com")
                        {
                            Path = $"/v1beta/models/{model}:generateContent",
                            Query = $"key={encodedKey}"
                        };

                        var payload = new
                        {
                            contents = new[] { new { parts = new[] { new { text = promptMetni } } } },
                            generationConfig = new
                            {
                                temperature = temperature,
                                topP = 0.9,
                                maxOutputTokens = 4096
                            }
                        };

                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                        string jsonBody = JsonSerializer.Serialize(payload);
                        using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                        using var response = await _httpClient.PostAsync(uriBuilder.Uri, content, cts.Token);
                        string responseText = await response.Content.ReadAsStringAsync(cts.Token);

                        if (!response.IsSuccessStatusCode)
                        {
                            hataDetaylari.Add($"{model} (HTTP {(int)response.StatusCode})");

                            if (response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                                response.StatusCode == HttpStatusCode.TooManyRequests)
                            {
                                await Task.Delay(1200);
                                continue;
                            }
                            break;
                        }

                        using var doc = JsonDocument.Parse(responseText);
                        var parts = doc.RootElement
                            .GetProperty("candidates")[0]
                            .GetProperty("content")
                            .GetProperty("parts");

                        var sb = new StringBuilder();
                        foreach (var part in parts.EnumerateArray())
                        {
                            if (part.TryGetProperty("thought", out var thoughtProp) &&
                                thoughtProp.ValueKind == JsonValueKind.True)
                            {
                                continue;
                            }

                            if (part.TryGetProperty("text", out var textProp))
                                sb.Append(textProp.GetString());
                        }

                        string yanitMetni = sb.ToString().Trim();
                        if (string.IsNullOrWhiteSpace(yanitMetni))
                            continue;

                        if (jsonBekleniyor)
                        {
                            string temizJson = JsonTemizle(yanitMetni);
                            _ = TarifDtoCozumle(temizJson);
                            return temizJson;
                        }

                        return yanitMetni;
                    }
                    catch (OperationCanceledException)
                    {
                        hataDetaylari.Add($"{model} (Zaman aşımı)");
                        break;
                    }
                    catch (Exception ex)
                    {
                        hataDetaylari.Add($"{model} ({ex.Message})");
                    }
                }
            }

            throw new InvalidOperationException(
                "Google AI sunucuları şu an yoğun olduğu için yanıt alınamadı. Lütfen birkaç saniye sonra tekrar deneyin.\n" +
                $"Denenen: {string.Join(", ", hataDetaylari)}");
        }

        private static AiTarifResponseDto TarifDtoCozumle(string temizJson)
        {
            var parseOptions = new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            };

            using var doc = JsonDocument.Parse(temizJson, parseOptions);
            var root = doc.RootElement;

            string tarifAdi = PropertyOkuString(root, "TarifAdi") ?? "Şefin Özel Reçetesi";
            int sure = PropertyOkuInt(root, "HazirlanmaSuresiDk", 35);
            var onerilenBaharatlar = PropertyOkuListe(root, "OnerilenBaharatlar");
            var adimlar = PropertyOkuListe(root, "HazirlanisAdimlari");

            if (adimlar.Count == 0)
                throw new InvalidOperationException("Hazırlanış adımları çözümlenemedi.");

            return new AiTarifResponseDto
            {
                TarifAdi = tarifAdi,
                HazirlanmaSuresiDk = sure,
                OnerilenBaharatlar = onerilenBaharatlar,
                HazirlanisAdimlari = adimlar
            };
        }

        private static string JsonTemizle(string ham)
        {
            string temiz = ham.Trim();
            if (temiz.StartsWith("```"))
            {
                int ilkSatirSonu = temiz.IndexOf('\n');
                if (ilkSatirSonu > 0)
                    temiz = temiz.Substring(ilkSatirSonu + 1);
                if (temiz.EndsWith("```"))
                    temiz = temiz.Substring(0, temiz.Length - 3);
            }

            int ilkSuslu = temiz.IndexOf('{');
            int sonSuslu = temiz.LastIndexOf('}');
            if (ilkSuslu >= 0 && sonSuslu > ilkSuslu)
                temiz = temiz.Substring(ilkSuslu, sonSuslu - ilkSuslu + 1);

            return temiz.Trim();
        }

        private static string? PropertyOkuString(JsonElement root, string ad)
        {
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name.Equals(ad, StringComparison.OrdinalIgnoreCase))
                    return prop.Value.GetString();
            }
            return null;
        }

        private static int PropertyOkuInt(JsonElement root, string ad, int varsayilan)
        {
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name.Equals(ad, StringComparison.OrdinalIgnoreCase))
                {
                    if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetInt32(out int sayi))
                        return sayi;
                    if (prop.Value.ValueKind == JsonValueKind.String && int.TryParse(prop.Value.GetString(), out int parsed))
                        return parsed;
                }
            }
            return varsayilan;
        }

        private static List<string> PropertyOkuListe(JsonElement root, string ad)
        {
            var sonuc = new List<string>();
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name.Equals(ad, StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.String)
                        {
                            var val = item.GetString();
                            if (!string.IsNullOrWhiteSpace(val))
                                sonuc.Add(val.Trim());
                        }
                        else if (item.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var sub in item.EnumerateObject())
                            {
                                if (sub.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(sub.Value.GetString()))
                                {
                                    sonuc.Add(sub.Value.GetString()!.Trim());
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            return sonuc;
        }
    }
}
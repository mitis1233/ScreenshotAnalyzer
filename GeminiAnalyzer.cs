using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ScreenshotAnalyzer
{
    public class GeminiAnalyzer
    {
        private readonly string _apiKey;
        private readonly string _modelName;
        private static readonly HttpClient _httpClient = new HttpClient();

        public GeminiAnalyzer(string apiKey, string modelName = "gemini-2.5-flash")
        {
            _apiKey = apiKey;
            _modelName = modelName;
        }

        public async Task<string> AnalyzeImageAsync(Bitmap image, string prompt)
        {
            try
            {
                // 將圖片轉換為 Base64
                var base64Image = BitmapToBase64(image);

                // 構建請求 URL
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_modelName}:generateContent?key={_apiKey}";

                // 構建請求體
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[]
                            {
                                new { text = prompt },
                                new
                                {
                                    inline_data = new
                                    {
                                        mime_type = "image/jpeg",
                                        data = base64Image
                                    }
                                }
                            }
                        }
                    }
                };

                var json = JsonConvert.SerializeObject(requestBody);
                var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

                // 發送請求
                var response = await _httpClient.PostAsync(url, httpContent);
                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return $"API 錯誤 ({response.StatusCode}): {responseText}";
                }

                // 解析響應
                var result = JObject.Parse(responseText);
                var candidates = result["candidates"];
                
                if (candidates != null && candidates.HasValues)
                {
                    var firstCandidate = candidates[0];
                    var content = firstCandidate?["content"];
                    var content_parts = content?["parts"];
                    
                    if (content_parts != null && content_parts.HasValues)
                    {
                        var text = content_parts[0]?["text"]?.ToString();
                        return text ?? "無法解析分析結果";
                    }
                }

                return "API 返回了空的分析結果";
            }
            catch (HttpRequestException ex)
            {
                return $"網路錯誤: {ex.Message}\n請檢查網路連接和 API Key 是否正確。";
            }
            catch (Exception ex)
            {
                return $"分析失敗: {ex.Message}";
            }
        }

        private string BitmapToBase64(Bitmap bitmap)
        {
            using (var memoryStream = new MemoryStream())
            {
                // 使用 JPEG 格式並調整質量以減少檔案大小（PNG 通常較大）
                // 對於 API 分析，85% 質量已經足夠且能大幅減少傳輸時間
                var encoder = ImageCodecInfo.GetImageEncoders()
                    .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                
                bitmap.Save(memoryStream, encoder, encoderParams);
                var imageBytes = memoryStream.ToArray();
                return Convert.ToBase64String(imageBytes);
            }
        }
    }
}

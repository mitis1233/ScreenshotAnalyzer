using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace ScreenshotAnalyzer
{
    public class Config
    {
        public string ApiKey { get; set; } = "";
        public string ModelName { get; set; } = "gemini-2.5-flash";
        public string TargetWindow { get; set; } = "";
        public string Prompt { get; set; } = @"圖片中是一題日文單選題 請只看題目與四個選項 忽略其他畫面
任務
1 翻譯題目與四個選項為繁體中文
2 簡述題意
3 推論最可能正確答案
4 為各選項給出答對機率 例 A 70% B 20% C 5% D 5% 並說明原因
若文字不清楚可合理推測再分析
用條列式 簡潔自然地回答";
        public List<string> CustomModels { get; set; } = new List<string>();
        public bool AlwaysOnTop { get; set; } = false;
    }

    public class ConfigManager
    {
        private const string ConfigFileName = "config.json";
        private Config _config;

        // 內建的預設模型（不可刪除）
        private static readonly List<string> DefaultModels = new List<string>
        {
            "gemini-2.5-flash",
            "gemini-2.5-pro",
            "gemini-2.5-flash-lite",
            "gemini-2.0-flash",
            "gemini-2.0-flash-lite",
            "gemini-2.0-flash-exp",
            "learnlm-2.0-flash-experimental",
            "gemini-2.0-flash-live",
            "gemini-2.5-flash-live",
            "gemini-2.5-flash-native-audio-dialog",
            "gemini-2.0-flash-preview-image-generation",
            "gemini-2.5-flash-tts",
            "imagen-3.0-generate",
            "veo-2.0-generate-001",
            "gemini-robotics-er-1.5-preview"
        };

        public ConfigManager()
        {
            _config = LoadConfig();
        }

        private Config LoadConfig()
        {
            if (File.Exists(ConfigFileName))
            {
                try
                {
                    var json = File.ReadAllText(ConfigFileName);
                    var config = JsonConvert.DeserializeObject<Config>(json);
                    if (config != null)
                    {
                        // 確保 CustomModels 不為 null
                        config.CustomModels ??= new List<string>();
                        return config;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"載入配置失敗: {ex.Message}");
                }
            }

            return new Config();
        }

        public bool SaveConfig()
        {
            try
            {
                var json = JsonConvert.SerializeObject(_config, Formatting.Indented);
                File.WriteAllText(ConfigFileName, json);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"保存配置失敗: {ex.Message}");
                return false;
            }
        }

        public string GetApiKey() => _config.ApiKey;
        public string GetModelName() => _config.ModelName;
        public string GetTargetWindow() => _config.TargetWindow;
        public string GetPrompt() => _config.Prompt;
        public List<string> GetCustomModels() => new List<string>(_config.CustomModels);
        public List<string> GetDefaultModels() => new List<string>(DefaultModels);
        public bool GetAlwaysOnTop() => _config.AlwaysOnTop;

        public void SetApiKey(string value) => _config.ApiKey = value;
        public void SetModelName(string value) => _config.ModelName = value;
        public void SetTargetWindow(string value) => _config.TargetWindow = value;
        public void SetPrompt(string value) => _config.Prompt = value;
        public void SetAlwaysOnTop(bool value) => _config.AlwaysOnTop = value;

        public void AddCustomModel(string modelName)
        {
            if (!string.IsNullOrWhiteSpace(modelName) && 
                !_config.CustomModels.Contains(modelName) &&
                !DefaultModels.Contains(modelName))
            {
                _config.CustomModels.Add(modelName);
            }
        }

        public void RemoveCustomModel(string modelName)
        {
            _config.CustomModels.Remove(modelName);
        }

        public bool IsDefaultModel(string modelName)
        {
            return DefaultModels.Contains(modelName);
        }

        public bool IsCustomModel(string modelName)
        {
            return _config.CustomModels.Contains(modelName);
        }
    }
}

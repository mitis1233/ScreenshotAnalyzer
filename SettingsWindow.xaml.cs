using System.Windows;
using System.Windows.Controls;

namespace ScreenshotAnalyzer
{
    public partial class SettingsWindow : Window
    {
        private readonly ConfigManager _config;
        private string? _previousModelSelection;

        public SettingsWindow(ConfigManager config)
        {
            InitializeComponent();
            _config = config;
            LoadCurrentConfig();
        }

        private void LoadCurrentConfig()
        {
            ApiKeyBox.Password = _config.GetApiKey();
            ApiKeyTextBox.Text = _config.GetApiKey();
            
            // 載入模型列表
            LoadModelList();
            
            // 恢復上次選擇的模型
            var modelName = _config.GetModelName();
            SelectModelByName(modelName);
            
            _previousModelSelection = modelName;
            WindowTextBox.Text = _config.GetTargetWindow();
            PromptTextBox.Text = _config.GetPrompt();
        }

        private void LoadModelList()
        {
            ModelComboBox.Items.Clear();
            
            // 添加預設模型（按分類）
            var defaultModels = _config.GetDefaultModels();
            
            // Text-out models
            AddModelItem("gemini-2.5-flash", "Text-out models - 推薦");
            AddModelItem("gemini-2.5-pro", "Text-out models - 最強性能");
            AddModelItem("gemini-2.5-flash-lite", "Text-out models - 輕量級");
            AddModelItem("gemini-2.0-flash", "Text-out models - 均衡");
            AddModelItem("gemini-2.0-flash-lite", "Text-out models - 最輕量");
            AddModelItem("gemini-2.0-flash-exp", "Text-out models - 實驗版");
            AddModelItem("learnlm-2.0-flash-experimental", "Text-out models - 學習模型");
            
            // Live API
            AddModelItem("gemini-2.0-flash-live", "Live API - 即時互動");
            AddModelItem("gemini-2.5-flash-live", "Live API - 即時互動");
            AddModelItem("gemini-2.5-flash-native-audio-dialog", "Live API - 音頻對話");
            
            // Multi-modal
            AddModelItem("gemini-2.0-flash-preview-image-generation", "Multi-modal - 圖片生成");
            AddModelItem("gemini-2.5-flash-tts", "Multi-modal - 文字轉語音");
            AddModelItem("imagen-3.0-generate", "Multi-modal - 圖片生成");
            AddModelItem("veo-2.0-generate-001", "Multi-modal - 視頻生成");
            
            // Other models
            AddModelItem("gemini-robotics-er-1.5-preview", "Other models - 機器人");
            
            // 添加自訂模型
            var customModels = _config.GetCustomModels();
            foreach (var model in customModels)
            {
                AddModelItem(model, "自訂模型", isCustom: true);
            }
            
            // 添加「自訂模型...」選項
            var customOption = new ComboBoxItem 
            { 
                Content = "🔧 自訂模型...", 
                ToolTip = "輸入自訂模型名稱",
                Tag = "custom"
            };
            ModelComboBox.Items.Add(customOption);
        }

        private void AddModelItem(string modelName, string tooltip, bool isCustom = false)
        {
            var item = new ComboBoxItem
            {
                Content = modelName,
                ToolTip = tooltip,
                Tag = isCustom ? "custom_model" : "default_model"
            };
            ModelComboBox.Items.Add(item);
        }

        private void SelectModelByName(string modelName)
        {
            foreach (ComboBoxItem item in ModelComboBox.Items)
            {
                if (item.Content.ToString() == modelName)
                {
                    ModelComboBox.SelectedItem = item;
                    return;
                }
            }
            
            // 如果沒找到，選擇第一個（預設）
            if (ModelComboBox.Items.Count > 0)
            {
                ModelComboBox.SelectedIndex = 0;
            }
        }

        private void ShowApiKeyCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (ShowApiKeyCheckBox.IsChecked == true)
            {
                ApiKeyTextBox.Text = ApiKeyBox.Password;
                ApiKeyBox.Visibility = Visibility.Collapsed;
                ApiKeyTextBox.Visibility = Visibility.Visible;
            }
            else
            {
                ApiKeyBox.Password = ApiKeyTextBox.Text;
                ApiKeyTextBox.Visibility = Visibility.Collapsed;
                ApiKeyBox.Visibility = Visibility.Visible;
            }
        }

        private void SelectWindowButton_Click(object sender, RoutedEventArgs e)
        {
            var windowSelector = new WindowSelectorDialog();
            windowSelector.Owner = this;
            
            if (windowSelector.ShowDialog() == true)
            {
                WindowTextBox.Text = windowSelector.SelectedWindowTitle;
            }
        }

        private void ModelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ModelComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                if (selectedItem.Tag?.ToString() == "custom")
                {
                    // 顯示自訂模型輸入面板
                    ModelComboBox.Visibility = Visibility.Collapsed;
                    CustomModelPanel.Visibility = Visibility.Visible;
                    DeleteModelButton.Visibility = Visibility.Collapsed;
                    CustomModelInput.Focus();
                }
                else
                {
                    // 更新刪除按鈕狀態
                    UpdateDeleteButtonState();
                }
            }
        }

        private void UpdateDeleteButtonState()
        {
            if (ModelComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                var modelName = selectedItem.Content?.ToString();
                
                if (string.IsNullOrEmpty(modelName))
                {
                    DeleteModelButton.IsEnabled = false;
                    DeleteModelButton.Opacity = 0.5;
                    DeleteModelButton.ToolTip = "預設模型不可刪除";
                    return;
                }
                
                // 只有自訂模型才能刪除
                if (_config.IsCustomModel(modelName))
                {
                    DeleteModelButton.IsEnabled = true;
                    DeleteModelButton.Opacity = 1.0;
                    DeleteModelButton.ToolTip = "刪除此自訂模型";
                }
                else
                {
                    DeleteModelButton.IsEnabled = false;
                    DeleteModelButton.Opacity = 0.5;
                    DeleteModelButton.ToolTip = "預設模型不可刪除";
                }
            }
        }

        private void DeleteModelButton_Click(object sender, RoutedEventArgs e)
        {
            if (ModelComboBox.SelectedItem is not ComboBoxItem selectedItem)
                return;

            var modelName = selectedItem.Content?.ToString();
            
            if (string.IsNullOrEmpty(modelName))
                return;
            
            // 確認是否為自訂模型
            if (!_config.IsCustomModel(modelName))
            {
                MessageBox.Show("只能刪除自訂模型，預設模型不可刪除。", 
                    "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 確認刪除
            var result = MessageBox.Show(
                $"確定要刪除模型「{modelName}」嗎？\n\n此操作無法撤銷。", 
                "確認刪除", 
                MessageBoxButton.YesNo, 
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                // 從配置中移除
                _config.RemoveCustomModel(modelName);
                
                // 重新載入模型列表
                LoadModelList();
                
                // 選擇第一個模型（預設）
                if (ModelComboBox.Items.Count > 0)
                {
                    ModelComboBox.SelectedIndex = 0;
                }
                
                MessageBox.Show($"模型「{modelName}」已刪除。", 
                    "刪除成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ConfirmCustomModel_Click(object sender, RoutedEventArgs e)
        {
            var customModel = CustomModelInput.Text.Trim();
            
            if (string.IsNullOrEmpty(customModel))
            {
                MessageBox.Show("請輸入模型名稱", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            // 檢查模型名稱是否已存在
            if (_config.IsDefaultModel(customModel) || _config.IsCustomModel(customModel))
            {
                MessageBox.Show("該模型已存在於列表中", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                SelectModelByName(customModel);
                CustomModelPanel.Visibility = Visibility.Collapsed;
                ModelComboBox.Visibility = Visibility.Visible;
                DeleteModelButton.Visibility = Visibility.Visible;
                return;
            }
            
            // 添加到配置
            _config.AddCustomModel(customModel);
            
            // 重新載入模型列表
            LoadModelList();
            
            // 選擇新添加的模型
            SelectModelByName(customModel);
            
            // 隱藏輸入面板
            CustomModelPanel.Visibility = Visibility.Collapsed;
            ModelComboBox.Visibility = Visibility.Visible;
            DeleteModelButton.Visibility = Visibility.Visible;
            CustomModelInput.Clear();
        }

        private void CancelCustomModel_Click(object sender, RoutedEventArgs e)
        {
            // 恢復到之前的選擇
            if (!string.IsNullOrEmpty(_previousModelSelection))
            {
                SelectModelByName(_previousModelSelection);
            }
            else if (ModelComboBox.Items.Count > 0)
            {
                ModelComboBox.SelectedIndex = 0;
            }
            
            // 隱藏輸入面板，顯示刪除按鈕
            CustomModelPanel.Visibility = Visibility.Collapsed;
            ModelComboBox.Visibility = Visibility.Visible;
            DeleteModelButton.Visibility = Visibility.Visible;
            CustomModelInput.Clear();
            
            // 更新刪除按鈕狀態
            UpdateDeleteButtonState();
        }

        private void TestCaptureButton_Click(object sender, RoutedEventArgs e)
        {
            var targetWindow = WindowTextBox.Text.Trim();
            
            if (string.IsNullOrEmpty(targetWindow))
            {
                MessageBox.Show("請先選擇或輸入目標視窗", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                // 尋找視窗
                var hwnd = WindowCapture.FindWindowByTitle(targetWindow);
                
                if (hwnd == System.IntPtr.Zero)
                {
                    MessageBox.Show($"找不到視窗: {targetWindow}\n\n請確保視窗正在運行且未被最小化。", 
                        "視窗未找到", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 截圖
                var screenshot = WindowCapture.CaptureWindow(hwnd);
                
                if (screenshot == null)
                {
                    MessageBox.Show("截圖失敗，請檢查視窗是否可見。", 
                        "截圖失敗", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 顯示預覽視窗
                var previewWindow = new TestCaptureWindow(screenshot, targetWindow);
                previewWindow.Owner = this;
                previewWindow.ShowDialog();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"測試截圖時發生錯誤:\n{ex.Message}", 
                    "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var apiKey = ShowApiKeyCheckBox.IsChecked == true 
                ? ApiKeyTextBox.Text 
                : ApiKeyBox.Password;

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                MessageBox.Show("請輸入 API Key", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedItem = ModelComboBox.SelectedItem as ComboBoxItem;
            var modelName = selectedItem?.Content.ToString() ?? "gemini-1.5-flash";

            _config.SetApiKey(apiKey);
            _config.SetModelName(modelName);
            _config.SetTargetWindow(WindowTextBox.Text.Trim());
            _config.SetPrompt(PromptTextBox.Text.Trim());

            if (_config.SaveConfig())
            {
                MessageBox.Show("設定已保存", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("保存設定失敗", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}

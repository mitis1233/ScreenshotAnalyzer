using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace ScreenshotAnalyzer
{
    public partial class MainWindow : Window
    {
        private readonly ConfigManager _config;
        private GeminiAnalyzer? _analyzer;

        public MainWindow()
        {
            InitializeComponent();
            _config = new ConfigManager();
            
            // 恢復置頂狀態
            LoadTopMostState();
            
            CheckDependencies();
        }

        private void CheckDependencies()
        {
            // 檢查必要的組件
            if (string.IsNullOrEmpty(_config.GetApiKey()))
            {
                UpdateStatus("請先設定 API Key", Brushes.Orange);
            }
        }

        private void LoadTopMostState()
        {
            // 從配置載入置頂狀態
            bool alwaysOnTop = _config.GetAlwaysOnTop();
            this.Topmost = alwaysOnTop;
            UpdateTopMostButton(alwaysOnTop);
        }

        private void TopMostButton_Click(object sender, RoutedEventArgs e)
        {
            // 切換置頂狀態
            bool newState = !this.Topmost;
            this.Topmost = newState;
            
            // 保存到配置
            _config.SetAlwaysOnTop(newState);
            _config.SaveConfig();
            
            // 更新按鈕外觀
            UpdateTopMostButton(newState);
        }

        private void UpdateTopMostButton(bool isTopMost)
        {
            if (isTopMost)
            {
                // 置頂狀態：藍色背景
                TopMostButton.Content = "📌";
                TopMostButton.Background = new SolidColorBrush(Color.FromRgb(33, 150, 243)); // #2196F3
                TopMostButton.Foreground = Brushes.White;
                TopMostButton.ToolTip = "取消置頂";
            }
            else
            {
                // 非置頂狀態：透明背景
                TopMostButton.Content = "📌";
                TopMostButton.Background = Brushes.Transparent;
                TopMostButton.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)); // #333333
                TopMostButton.ToolTip = "視窗置頂";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
            {
                this.DragMove();
            }
        }

        private async void CaptureButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_config.GetApiKey()))
            {
                MessageBox.Show("請先設定 API Key", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                OpenSettings();
                return;
            }

            if (string.IsNullOrEmpty(_config.GetTargetWindow()))
            {
                MessageBox.Show("請先設定目標視窗", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                OpenSettings();
                return;
            }

            await PerformAnalysis();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            OpenSettings();
        }

        private void OpenSettings()
        {
            var settingsWindow = new SettingsWindow(_config);
            settingsWindow.Owner = this;
            settingsWindow.ShowDialog();
            
            // 重新檢查配置
            CheckDependencies();
            
            // 清除緩存的 analyzer 以便使用新的 API Key 或模型
            _analyzer = null;
        }

        private async Task PerformAnalysis()
        {
            try
            {
                CaptureButton.IsEnabled = false;
                SettingsButton.IsEnabled = false;

                UpdateStatus("正在尋找目標視窗...", Brushes.Orange);

                var targetWindow = _config.GetTargetWindow();
                var hwnd = WindowCapture.FindWindowByTitle(targetWindow);

                if (hwnd == IntPtr.Zero)
                {
                    MessageBox.Show($"找不到視窗: {targetWindow}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    UpdateStatus("錯誤", Brushes.Red);
                    return;
                }

                UpdateStatus("正在截圖...", Brushes.Orange);

                var screenshot = WindowCapture.CaptureWindow(hwnd);
                if (screenshot == null)
                {
                    MessageBox.Show("截圖失敗", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                    UpdateStatus("錯誤", Brushes.Red);
                    return;
                }

                UpdateStatus("正在分析截圖...", Brushes.Orange);

                // 重用 analyzer 實例，或創建新的（如果 API Key 或模型有變）
                if (_analyzer == null)
                {
                    _analyzer = new GeminiAnalyzer(_config.GetApiKey(), _config.GetModelName());
                }
                
                var result = await _analyzer.AnalyzeImageAsync(screenshot, _config.GetPrompt());

                UpdateStatus("分析完成", Brushes.Green);

                // 顯示結果視窗
                var resultWindow = new ResultWindow(screenshot, result, _config);
                resultWindow.Owner = this;
                resultWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"發生錯誤: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateStatus("錯誤", Brushes.Red);
            }
            finally
            {
                CaptureButton.IsEnabled = true;
                SettingsButton.IsEnabled = true;
            }
        }

        private void UpdateStatus(string message, Brush color)
        {
            StatusText.Text = message;
            StatusText.Foreground = color;
        }
    }
}

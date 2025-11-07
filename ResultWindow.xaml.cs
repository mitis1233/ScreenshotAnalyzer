using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ScreenshotAnalyzer
{
    public partial class ResultWindow : Window
    {
        private readonly Bitmap _screenshot;
        private readonly string _analysisResult;
        private readonly ConfigManager _config;

        public ResultWindow(Bitmap screenshot, string analysisResult, ConfigManager config)
        {
            InitializeComponent();
            _screenshot = screenshot;
            _analysisResult = analysisResult;
            _config = config;

            // 載入置頂狀態（與 MainWindow 同步）
            LoadTopMostState();
            
            LoadContent();
        }

        private void LoadContent()
        {
            // 顯示截圖
            if (_screenshot != null)
            {
                ScreenshotImage.Source = BitmapToImageSource(_screenshot);
            }

            // 顯示分析結果
            ResultTextBox.Text = _analysisResult;
        }

        private BitmapImage BitmapToImageSource(Bitmap bitmap)
        {
            using (var memory = new MemoryStream())
            {
                bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Png);
                memory.Position = 0;

                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memory;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                bitmapImage.Freeze();

                return bitmapImage;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "文字檔案 (*.txt)|*.txt|所有檔案 (*.*)|*.*",
                FileName = $"分析結果_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(saveFileDialog.FileName, _analysisResult);
                    MessageBox.Show("結果已保存", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存失敗: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(_analysisResult);
                MessageBox.Show("結果已複製到剪貼簿", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"複製失敗: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void LoadTopMostState()
        {
            // 從配置載入置頂狀態（與 MainWindow 同步）
            bool alwaysOnTop = _config.GetAlwaysOnTop();
            this.Topmost = alwaysOnTop;
            UpdateTopMostButton(alwaysOnTop);
        }

        private void TopMostButton_Click(object sender, RoutedEventArgs e)
        {
            // 切換置頂狀態
            bool newState = !this.Topmost;
            this.Topmost = newState;

            // 保存到配置（與 MainWindow 同步）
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
                TopMostButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(33, 150, 243)); // #2196F3
                TopMostButton.Foreground = System.Windows.Media.Brushes.White;
                TopMostButton.ToolTip = "取消置頂";
            }
            else
            {
                // 非置頂狀態：透明背景
                TopMostButton.Content = "📌";
                TopMostButton.Background = System.Windows.Media.Brushes.Transparent;
                TopMostButton.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51)); // #333333
                TopMostButton.ToolTip = "視窗置頂";
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
            {
                this.DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

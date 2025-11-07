using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ScreenshotAnalyzer
{
    public partial class TestCaptureWindow : Window
    {
        private readonly Bitmap _screenshot;
        private readonly string _windowTitle;

        public TestCaptureWindow(Bitmap screenshot, string windowTitle)
        {
            InitializeComponent();
            _screenshot = screenshot;
            _windowTitle = windowTitle;

            WindowTitleText.Text = $"目標視窗: {windowTitle}";
            PreviewImage.Source = BitmapToImageSource(screenshot);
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

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PNG 圖片 (*.png)|*.png|JPEG 圖片 (*.jpg)|*.jpg|所有檔案 (*.*)|*.*",
                FileName = $"測試截圖_{_windowTitle}_{DateTime.Now:yyyyMMdd_HHmmss}.png"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    _screenshot.Save(saveFileDialog.FileName);
                    MessageBox.Show("圖片已保存！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存失敗: {ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}

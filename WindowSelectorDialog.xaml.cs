using System.Windows;
using System.Windows.Input;

namespace ScreenshotAnalyzer
{
    public partial class WindowSelectorDialog : Window
    {
        public string? SelectedWindowTitle { get; private set; }

        public WindowSelectorDialog()
        {
            InitializeComponent();
            LoadWindows();
        }

        private void LoadWindows()
        {
            WindowListBox.Items.Clear();
            var windows = WindowCapture.GetAllWindows();
            
            foreach (var (hwnd, title) in windows)
            {
                WindowListBox.Items.Add(title);
            }
        }

        private void WindowListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            SelectWindow();
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
            SelectWindow();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadWindows();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void SelectWindow()
        {
            if (WindowListBox.SelectedItem != null)
            {
                SelectedWindowTitle = WindowListBox.SelectedItem.ToString();
                DialogResult = true;
                Close();
            }
        }
    }
}

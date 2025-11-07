using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ScreenshotAnalyzer
{
    public static class WindowCapture
    {
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest, IntPtr hdcSrc, int xSrc, int ySrc, int rop);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        private const int SRCCOPY = 0x00CC0020;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        private const uint PW_CLIENTONLY = 0x1;
        private const uint PW_RENDERFULLCONTENT = 0x2;
        
        private const int SW_RESTORE = 9;
        private const int SW_MINIMIZE = 6;
        private const int SW_SHOWMINIMIZED = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        public static List<(IntPtr hwnd, string title)> GetAllWindows()
        {
            var windows = new List<(IntPtr, string)>();

            EnumWindows((hWnd, lParam) =>
            {
                if (IsWindowVisible(hWnd))
                {
                    var title = GetWindowTitle(hWnd);
                    if (!string.IsNullOrEmpty(title))
                    {
                        windows.Add((hWnd, title));
                    }
                }
                return true;
            }, IntPtr.Zero);

            return windows;
        }

        public static IntPtr FindWindowByTitle(string titlePart)
        {
            IntPtr foundWindow = IntPtr.Zero;

            EnumWindows((hWnd, lParam) =>
            {
                if (IsWindowVisible(hWnd))
                {
                    var title = GetWindowTitle(hWnd);
                    if (!string.IsNullOrEmpty(title) && 
                        title.Contains(titlePart, StringComparison.OrdinalIgnoreCase))
                    {
                        foundWindow = hWnd;
                        return false; // 停止列舉
                    }
                }
                return true;
            }, IntPtr.Zero);

            return foundWindow;
        }

        public static Bitmap? CaptureWindow(IntPtr hWnd)
        {
            bool wasMinimized = false;
            
            try
            {
                // 檢查視窗是否最小化
                wasMinimized = IsIconic(hWnd);
                
                if (wasMinimized)
                {
                    Console.WriteLine("⚠️ 目標視窗已最小化，正在恢復視窗以進行截圖...");
                    // 恢復視窗（不激活）
                    ShowWindow(hWnd, SW_RESTORE);
                    // 等待視窗恢復完成
                    Task.Delay(300).Wait();
                }
                
                // 獲取視窗矩形（包含邊框）
                if (!GetWindowRect(hWnd, out RECT rect))
                {
                    if (wasMinimized) ShowWindow(hWnd, SW_MINIMIZE);
                    return null;
                }

                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;

                if (width <= 0 || height <= 0)
                {
                    if (wasMinimized) ShowWindow(hWnd, SW_MINIMIZE);
                    return null;
                }

                Bitmap? result;
                
                // 方法0：BitBlt 方法（對反作弊遊戲最有效）
                Console.WriteLine("嘗試 BitBlt 方法（適用於反作弊保護的遊戲）...");
                result = TryBitBlt(hWnd, width, height);
                if (result != null)
                {
                    if (wasMinimized)
                    {
                        Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                        ShowWindow(hWnd, SW_MINIMIZE);
                    }
                    return result;
                }

                // 嘗試多種 PrintWindow 方法（優先，可避免遮擋）
                
                // 方法1：標準 PrintWindow
                result = TryPrintWindow(hWnd, width, height, 0, "標準模式");
                if (result != null)
                {
                    if (wasMinimized)
                    {
                        Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                        ShowWindow(hWnd, SW_MINIMIZE);
                    }
                    return result;
                }
                
                // 方法2：使用 PW_RENDERFULLCONTENT
                result = TryPrintWindow(hWnd, width, height, PW_RENDERFULLCONTENT, "完整內容模式");
                if (result != null)
                {
                    if (wasMinimized)
                    {
                        Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                        ShowWindow(hWnd, SW_MINIMIZE);
                    }
                    return result;
                }
                
                // 方法3：使用 PW_CLIENTONLY
                result = TryPrintWindow(hWnd, width, height, PW_CLIENTONLY, "僅客戶端模式");
                if (result != null)
                {
                    if (wasMinimized)
                    {
                        Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                        ShowWindow(hWnd, SW_MINIMIZE);
                    }
                    return result;
                }
                
                // 方法4：嘗試將視窗置前後再截圖
                Console.WriteLine("嘗試將視窗置前後截圖...");
                try
                {
                    SetForegroundWindow(hWnd);
                    // 使用異步等待而不是阻塞線程
                    Task.Delay(100).Wait();
                    
                    result = TryPrintWindow(hWnd, width, height, 0, "置前模式");
                    if (result != null)
                    {
                        if (wasMinimized)
                        {
                            Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                            ShowWindow(hWnd, SW_MINIMIZE);
                        }
                        return result;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"置前方法失敗: {ex.Message}");
                }

                // 嘗試使用 DWM（Desktop Window Manager）API
                Console.WriteLine("嘗試使用 DWM 擴展邊界方法...");
                result = TryDwmCapture(hWnd);
                if (result != null)
                {
                    if (wasMinimized)
                    {
                        Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                        ShowWindow(hWnd, SW_MINIMIZE);
                    }
                    return result;
                }
                
                // 所有高級方法都失敗，使用 CopyFromScreen 作為最後手段
                Console.WriteLine("⚠️ 所有進階方法都失敗，使用 CopyFromScreen（可能包含遮擋視窗）");
                var fallbackBitmap = new Bitmap(width, height);
                using (var graphics = Graphics.FromImage(fallbackBitmap))
                {
                    graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height));
                }
                
                // 恢復視窗原始狀態
                if (wasMinimized)
                {
                    Console.WriteLine("✓ 截圖完成，正在恢復視窗最小化狀態...");
                    ShowWindow(hWnd, SW_MINIMIZE);
                }
                
                return fallbackBitmap;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"截圖失敗: {ex.Message}");
                
                // 發生錯誤時也要恢復視窗狀態
                if (wasMinimized)
                {
                    try { ShowWindow(hWnd, SW_MINIMIZE); } catch { }
                }
                
                return null;
            }
        }

        private static Bitmap? TryPrintWindow(IntPtr hWnd, int width, int height, uint flags, string methodName)
        {
            try
            {
                var bitmap = new Bitmap(width, height);
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    var hdc = graphics.GetHdc();
                    try
                    {
                        bool result = PrintWindow(hWnd, hdc, flags);
                        graphics.ReleaseHdc(hdc);
                        
                        if (result && IsBitmapValid(bitmap))
                        {
                            Console.WriteLine($"✓ 使用 PrintWindow 成功截圖 ({methodName})");
                            return bitmap;
                        }
                        else
                        {
                            Console.WriteLine($"✗ PrintWindow {methodName} 無效");
                        }
                    }
                    catch
                    {
                        try { graphics.ReleaseHdc(hdc); } catch { }
                    }
                }
                bitmap.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ PrintWindow {methodName} 異常: {ex.Message}");
            }
            return null;
        }

        private static bool IsBitmapValid(Bitmap bitmap)
        {
            // 使用 LockBits 快速訪問像素數據（比 GetPixel 快 100 倍）
            try
            {
                var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
                var bitmapData = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                
                try
                {
                    unsafe
                    {
                        byte* ptr = (byte*)bitmapData.Scan0;
                        int bytes = Math.Abs(bitmapData.Stride) * bitmap.Height;
                        int nonBlackPixels = 0;
                        int totalSamples = 0;
                        
                        // 每隔 100 個像素採樣一次（大幅減少計算量）
                        int stride = bitmapData.Stride;
                        int step = 100;
                        
                        for (int y = 0; y < bitmap.Height; y += step)
                        {
                            for (int x = 0; x < bitmap.Width; x += step)
                            {
                                int offset = y * stride + x * 3;
                                if (offset + 2 < bytes)
                                {
                                    byte b = ptr[offset];
                                    byte g = ptr[offset + 1];
                                    byte r = ptr[offset + 2];
                                    
                                    // 檢查是否為非黑色像素
                                    if (r > 10 || g > 10 || b > 10)
                                    {
                                        nonBlackPixels++;
                                    }
                                    totalSamples++;
                                }
                            }
                        }
                        
                        // 如果有超過 30% 的採樣點不是黑色，認為圖片有效
                        return totalSamples > 0 && nonBlackPixels > (totalSamples * 0.3);
                    }
                }
                finally
                {
                    bitmap.UnlockBits(bitmapData);
                }
            }
            catch
            {
                return false;
            }
        }

        private static string GetWindowTitle(IntPtr hWnd)
        {
            var sb = new StringBuilder(256);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static Bitmap? TryBitBlt(IntPtr hWnd, int width, int height)
        {
            try
            {
                // 獲取視窗的 Device Context
                IntPtr hdcSrc = GetWindowDC(hWnd);
                if (hdcSrc == IntPtr.Zero)
                {
                    Console.WriteLine("✗ 無法獲取視窗 DC");
                    return null;
                }

                try
                {
                    // 創建兼容的 DC 和 Bitmap
                    IntPtr hdcDest = CreateCompatibleDC(hdcSrc);
                    IntPtr hBitmap = CreateCompatibleBitmap(hdcSrc, width, height);
                    IntPtr hOld = SelectObject(hdcDest, hBitmap);

                    // 使用 BitBlt 複製視窗內容
                    bool result = BitBlt(hdcDest, 0, 0, width, height, hdcSrc, 0, 0, SRCCOPY);

                    // 從 HBITMAP 創建 Bitmap
                    Bitmap? bitmap = null;
                    if (result)
                    {
                        bitmap = Image.FromHbitmap(hBitmap);
                        
                        if (IsBitmapValid(bitmap))
                        {
                            Console.WriteLine("✓ 使用 BitBlt 成功截圖（最適合反作弊遊戲）");
                            // 清理資源
                            SelectObject(hdcDest, hOld);
                            DeleteObject(hBitmap);
                            DeleteDC(hdcDest);
                            ReleaseDC(hWnd, hdcSrc);
                            return bitmap;
                        }
                        else
                        {
                            Console.WriteLine("✗ BitBlt 截圖無效");
                            bitmap.Dispose();
                        }
                    }

                    // 清理資源
                    SelectObject(hdcDest, hOld);
                    DeleteObject(hBitmap);
                    DeleteDC(hdcDest);
                }
                finally
                {
                    ReleaseDC(hWnd, hdcSrc);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ BitBlt 方法異常: {ex.Message}");
            }

            return null;
        }

        private static Bitmap? TryDwmCapture(IntPtr hWnd)
        {
            try
            {
                // 嘗試使用 DWM 獲取精確的視窗邊界（不包含陰影）
                int result = DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT dwmRect, Marshal.SizeOf(typeof(RECT)));
                
                if (result == 0)
                {
                    int width = dwmRect.Right - dwmRect.Left;
                    int height = dwmRect.Bottom - dwmRect.Top;

                    if (width > 0 && height > 0)
                    {
                        Console.WriteLine($"✓ 使用 DWM 獲取精確邊界: {width}x{height}");
                        
                        // 使用 CopyFromScreen 配合 DWM 邊界
                        var bitmap = new Bitmap(width, height);
                        using (var graphics = Graphics.FromImage(bitmap))
                        {
                            graphics.CopyFromScreen(dwmRect.Left, dwmRect.Top, 0, 0, new Size(width, height));
                        }

                        if (IsBitmapValid(bitmap))
                        {
                            Console.WriteLine("✓ DWM 方法成功截圖");
                            return bitmap;
                        }
                        else
                        {
                            Console.WriteLine("✗ DWM 截圖無效");
                            bitmap.Dispose();
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"✗ DWM 獲取屬性失敗: {result}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ DWM 方法異常: {ex.Message}");
            }

            return null;
        }
    }
}

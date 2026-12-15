using System.Windows;

namespace SoundHop;
internal static class Program
{
    [STAThread]
    public static void Main()
    {
        using var guard = new Mutex(true, @"Local\SoundHop.Desktop.v1", out bool first);
        if (!first)
        {
            MessageBox.Show("SoundHop đã mở. Bấm biểu tượng màu xanh trong khay hệ thống để hiện cửa sổ.", "SoundHop");
            return;
        }
        try
        {
            var app = new Application();
            app.Run(new MainWindow());
        }
        catch (Exception e)
        {
            MessageBox.Show("Không thể mở SoundHop.\n" + e.GetBaseException().Message, "SoundHop",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

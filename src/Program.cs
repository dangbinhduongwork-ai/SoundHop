using System.Windows;

namespace SoundHop;
internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--self-test"])
        {
            try { return PackageTest.Run(); }
            catch { return 4; }
        }
        using var guard = new Mutex(true, @"Local\SoundHop.Desktop.v1", out bool first);
        if (!first)
        {
            MessageBox.Show("SoundHop đã mở. Bấm biểu tượng màu xanh trong khay hệ thống để hiện cửa sổ.", "SoundHop");
            return 0;
        }
        try
        {
            var app = new Application();
            return app.Run(new MainWindow());
        }
        catch (Exception e)
        {
            MessageBox.Show("Không thể mở SoundHop.\n" + e.GetBaseException().Message, "SoundHop",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }
}

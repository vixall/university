using ServiceLayer;

namespace HospitalApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var service = new HospitalService(Path.Combine(AppContext.BaseDirectory, "Data"));
        Application.Run(new MainForm(service));
    }
}
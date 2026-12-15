using System.IO;
using System.Windows;
using PDFStation.Services;
using PDFStation.ViewModels;
using PDFStation.Views;
using Serilog;

namespace PDFStation;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PDFStation", "logs");
        Directory.CreateDirectory(logDir);
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(logDir, "pdfstation-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
            .CreateLogger();

        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error(args.Exception, "Excepción no controlada");
            MessageBox.Show(
                "Se produjo un error inesperado. Revise el registro en la carpeta de registros de PDFStation.\n\n" + args.Exception.Message,
                "PDFStation", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);
        Log.Information("PDFStation {Version} iniciado", "0.3.0");

        var settings = AppSettings.Load();
        var vm = new MainViewModel(new ThemeService(), settings);
        var window = new MainWindow(vm);
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.Information("PDFStation finalizado");
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}

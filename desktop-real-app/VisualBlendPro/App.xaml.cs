using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace VisualBlendPro;

public partial class App : Application
{
  protected override void OnStartup(StartupEventArgs e)
  {
    base.OnStartup(e);

    Logger.Info("App starting");

    ShutdownMode = ShutdownMode.OnExplicitShutdown;

    DispatcherUnhandledException += OnUnhandledException;
    AppDomain.CurrentDomain.UnhandledException += OnDomainException;
    TaskScheduler.UnobservedTaskException += (_, args) =>
    {
      Logger.Error($"Unobserved task exception\n{args.Exception}");
      args.SetObserved();
    };

    try
    {
      var main = new MainWindow();
      MainWindow = main;
      main.Show();
    }
    catch (Exception ex)
    {
      Logger.Error($"Startup crash\n{ex}");
    }
  }

  private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
  {
    Logger.Error($"Unhandled dispatcher exception\n{e.Exception}");
    e.Handled = true;
  }

  private void OnDomainException(object sender, UnhandledExceptionEventArgs e)
  {
    Logger.Error($"Unhandled domain exception\n{e.ExceptionObject}");
  }

  protected override void OnExit(ExitEventArgs e)
  {
    Logger.Info($"App exiting with code {e.ApplicationExitCode}");
    base.OnExit(e);
  }
}

using System.Windows;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace ArchiViewer;

public partial class App : Application
{
    private bool _exceptionWindowShown;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        MainWindow = new MainWindow();
        MainWindow.Show();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ShowExceptionWindow(e.Exception);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
            return;

        Dispatcher.BeginInvoke(new Action(() => ShowExceptionWindow(e.Exception)));
    }

    private void ShowExceptionWindow(Exception exception)
    {
        if (_exceptionWindowShown)
            return;

        _exceptionWindowShown = true;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var mainWindow = MainWindow;
        var exceptionWindow = new ExceptionWindow(exception);
        MainWindow = exceptionWindow;
        exceptionWindow.Closed += (_, _) => Shutdown();
        exceptionWindow.Show();
        mainWindow?.Close();
        exceptionWindow.Activate();
    }
}

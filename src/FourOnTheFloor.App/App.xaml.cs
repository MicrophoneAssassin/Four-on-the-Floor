using System.IO;
using System.Windows;
using FourOnTheFloor.Desktop;

namespace FourOnTheFloor.App;

public partial class App : Application
{
    private Mutex? _only;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Two windows would save over each other's patterns.
        _only = new(true, "FourOnTheFloor.App", out var first);
        if (!first)
        {
            Fail("Four on the Floor is already open.");
            return;
        }

        var file = e.Args is ["--patterns", var chosen] ? chosen : null;
        Speakers speakers;
        try
        {
            // Off the window's thread, because Windows ties audio objects to the kind of thread that makes them.
            speakers = await Task.Run(() => new Speakers());
        }
        catch (Exception problem)
        {
            Fail($"Couldn't open the sound output: {problem.Message}");
            return;
        }

        try
        {
            var session = new Session(speakers, file);
            MainWindow = new MainWindow(speakers, session);
            MainWindow.Show();
            await session.Start();
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            Fail($"Couldn't open your patterns{(file is null ? "" : $" in {file}")}: {problem.Message}");
        }
    }

    private void Fail(string message)
    {
        MessageBox.Show(message, "Four on the Floor", MessageBoxButton.OK, MessageBoxImage.Warning);
        Shutdown(1);
    }
}

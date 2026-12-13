using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VibeCode_V2.Services;
using VibeCode_V2.Events;
using VibeCode_V2.ViewModels;
using VibeCode_V2.Views;

namespace VibeCode_V2;

public partial class App : Application
{
    private IHost? _host;

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<IGameService, GameService>();
                services.AddSingleton<IBackupService, BackupService>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<IEventAggregator, EventAggregator>();
                services.AddSingleton<IXpStrategy, DailyXpStrategy>();
                services.AddSingleton<IProgressService, ProgressService>();
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IAchievementEngine, AchievementEngine>();
                services.AddSingleton<IStatisticsService, StatisticsService>();
                services.AddSingleton<IShopService, ShopService>();
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();
        var window = _host.Services.GetRequiredService<MainWindow>();
        window.Show();
    }

    private async void OnExit(object sender, ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
    }
}

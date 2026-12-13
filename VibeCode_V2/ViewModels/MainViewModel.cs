using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using VibeCode_V2.Commands;
using VibeCode_V2.Events;
using VibeCode_V2.Models;
using VibeCode_V2.Services;

namespace VibeCode_V2.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IProgressService _progressService;
    private readonly IDialogService _dialogService;
    private readonly INavigationService _navigationService;
    private readonly IAchievementEngine _achievementEngine;
    private readonly IStatisticsService _statisticsService;
    private readonly IShopService _shopService;
    private readonly IDisposable _progressResetSubscription;
    private readonly IDisposable _petNameSubscription;
    private readonly IDisposable _achievementSubscription;
    private readonly DispatcherTimer _toastTimer;
    private string _newTaskTitle = string.Empty;
    private string _newTaskCategory = "Особисте";
    private string _inlineMessage = string.Empty;
    private string? _petName;
    private string _selectedCategoryFilter = "Усі";
    private string _selectedShopCategory = "Капелюхи";
    private string _mood = "Звичайний";
    private string _phrase = "Прогрес зафіксовано.";
    private int _experience;
    private int _coins;
    private int _streak;
    private int _statisticsDays = 30;
    private AchievementProgress? _selectedAchievement;
    private StatisticsSnapshot _statistics = new(0, 0, 0, 0, 0, [], [], []);
    private string _toastMessage = string.Empty;
    private bool _isToastVisible;

    public MainViewModel(
        IProgressService progressService,
        IEventAggregator eventAggregator,
        IDialogService dialogService,
        INavigationService navigationService,
        IAchievementEngine achievementEngine,
        IStatisticsService statisticsService,
        IShopService shopService)
    {
        _progressService = progressService;
        _dialogService = dialogService;
        _navigationService = navigationService;
        _achievementEngine = achievementEngine;
        _statisticsService = statisticsService;
        _shopService = shopService;
        Tasks = [];
        VisibleTasks = [];
        AchievementCards = [];
        ShopItems = [];
        Categories = ["Особисте", "Здоров’я", "Навчання", "Дім", "Робота"];
        CategoryFilters = ["Усі", .. Categories];
        ShopCategories = ["Капелюхи", "Окуляри", "Шарфи", "Кольори"];
        InitializeCommand = new AsyncRelayCommand(_ => InitializeAsync());
        AddTaskCommand = new AsyncRelayCommand(_ => AddTaskAsync(), _ => !string.IsNullOrWhiteSpace(NewTaskTitle));
        CompleteTaskCommand = new AsyncRelayCommand(CompleteTaskAsync, parameter => parameter is GameTask);
        UndoTaskCommand = new AsyncRelayCommand(UndoTaskAsync, parameter => parameter is GameTask task && task.IsCompleted);
        DeleteTaskCommand = new AsyncRelayCommand(DeleteTaskAsync, parameter => parameter is GameTask);
        EditTaskCommand = new AsyncRelayCommand(EditTaskAsync, parameter => parameter is GameTask);
        ToggleThemeCommand = new AsyncRelayCommand(_ => ToggleThemeAsync());
        ResetProgressCommand = new AsyncRelayCommand(_ => ResetProgressAsync());
        SettingsCommand = new AsyncRelayCommand(_ => _dialogService.ShowSettingsAsync());
        NavigateCommand = new AsyncRelayCommand(NavigateAsync);
        ShopActionCommand = new AsyncRelayCommand(ShopActionAsync, CanExecuteShopAction);
        SetStatisticsRangeCommand = new AsyncRelayCommand(SetStatisticsRangeAsync);
        SetCategoryFilterCommand = new AsyncRelayCommand(SetCategoryFilterAsync);
        _progressResetSubscription = eventAggregator.Subscribe<ProgressReset>(_ => Application.Current.Dispatcher.Invoke(RefreshFromState));
        _petNameSubscription = eventAggregator.Subscribe<PetNameChanged>(_ => Application.Current.Dispatcher.Invoke(RefreshFromState));
        _achievementSubscription = eventAggregator.Subscribe<AchievementUnlocked>(OnAchievementUnlocked);
        _navigationService.Navigated += OnNavigated;
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _toastTimer.Tick += OnToastTimerTick;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<GameTask> Tasks { get; }
    public ObservableCollection<GameTask> VisibleTasks { get; }
    public ObservableCollection<AchievementProgress> AchievementCards { get; }
    public ObservableCollection<ShopItem> ShopItems { get; }
    public IReadOnlyList<string> Categories { get; }
    public IReadOnlyList<string> CategoryFilters { get; }
    public IReadOnlyList<string> ShopCategories { get; }
    public AsyncRelayCommand InitializeCommand { get; }
    public AsyncRelayCommand AddTaskCommand { get; }
    public AsyncRelayCommand CompleteTaskCommand { get; }
    public AsyncRelayCommand UndoTaskCommand { get; }
    public AsyncRelayCommand DeleteTaskCommand { get; }
    public AsyncRelayCommand EditTaskCommand { get; }
    public AsyncRelayCommand ToggleThemeCommand { get; }
    public AsyncRelayCommand ResetProgressCommand { get; }
    public AsyncRelayCommand SettingsCommand { get; }
    public AsyncRelayCommand NavigateCommand { get; }
    public AsyncRelayCommand ShopActionCommand { get; }
    public AsyncRelayCommand SetStatisticsRangeCommand { get; }
    public AsyncRelayCommand SetCategoryFilterCommand { get; }

    public string CurrentPageKey => _navigationService.CurrentPage;
    public string PetDisplayName => string.IsNullOrWhiteSpace(_petName) ? LevelName : _petName;
    public string DailyProgress => $"{Tasks.Count(task => task.IsCompleted)} з {Tasks.Count} виконано";
    public string AchievementHeader => $"Отримано {AchievementCards.Count(achievement => achievement.IsUnlocked)} з {AchievementCards.Count}";
    public int AchievementProgress => AchievementCards.Count(achievement => achievement.IsUnlocked);
    public int AchievementProgressMaximum => Math.Max(1, AchievementCards.Count);
    public int MaximumCategoryCount => Math.Max(1, Statistics.CategoryCounts.Select(item => item.Count).DefaultIfEmpty().Max());
    public bool HasStatistics => Statistics.TotalCompleted > 0;
    public string ToastMessage
    {
        get => _toastMessage;
        private set => SetProperty(ref _toastMessage, value);
    }
    public bool IsToastVisible
    {
        get => _isToastVisible;
        private set => SetProperty(ref _isToastVisible, value);
    }

    public string NewTaskTitle
    {
        get => _newTaskTitle;
        set
        {
            if (SetProperty(ref _newTaskTitle, value))
            {
                AddTaskCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string NewTaskCategory
    {
        get => _newTaskCategory;
        set => SetProperty(ref _newTaskCategory, value);
    }

    public string SelectedCategoryFilter
    {
        get => _selectedCategoryFilter;
        private set => SetProperty(ref _selectedCategoryFilter, value);
    }

    public string SelectedShopCategory
    {
        get => _selectedShopCategory;
        set
        {
            if (SetProperty(ref _selectedShopCategory, value))
            {
                RefreshShop(_progressService.Current);
            }
        }
    }

    public string InlineMessage
    {
        get => _inlineMessage;
        private set => SetProperty(ref _inlineMessage, value);
    }

    public int Experience
    {
        get => _experience;
        private set
        {
            if (SetProperty(ref _experience, value))
            {
                OnPropertyChanged(nameof(LevelName));
                OnPropertyChanged(nameof(LevelProgress));
                OnPropertyChanged(nameof(LevelProgressMaximum));
                OnPropertyChanged(nameof(LevelProgressLabel));
                OnPropertyChanged(nameof(NextLevelName));
                OnPropertyChanged(nameof(PetDisplayName));
            }
        }
    }

    public int Coins
    {
        get => _coins;
        private set
        {
            if (SetProperty(ref _coins, value))
            {
                ShopActionCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public int Streak
    {
        get => _streak;
        private set => SetProperty(ref _streak, value);
    }

    public string Mood
    {
        get => _mood;
        private set => SetProperty(ref _mood, value);
    }

    public string Phrase
    {
        get => _phrase;
        private set => SetProperty(ref _phrase, value);
    }

    public AchievementProgress? SelectedAchievement
    {
        get => _selectedAchievement;
        set => SetProperty(ref _selectedAchievement, value);
    }

    public int StatisticsDays
    {
        get => _statisticsDays;
        private set => SetProperty(ref _statisticsDays, value);
    }

    public StatisticsSnapshot Statistics
    {
        get => _statistics;
        private set
        {
            if (SetProperty(ref _statistics, value))
            {
                OnPropertyChanged(nameof(MaximumCategoryCount));
                OnPropertyChanged(nameof(HasStatistics));
            }
        }
    }

    public int LevelProgress => Experience switch
    {
        < 100 => Experience,
        < 300 => Experience - 100,
        < 600 => Experience - 300,
        < 1000 => Experience - 600,
        _ => 100
    };

    public int LevelProgressMaximum => Experience switch
    {
        < 100 => 100,
        < 300 => 200,
        < 600 => 300,
        < 1000 => 400,
        _ => 100
    };

    public string LevelProgressLabel => $"{LevelProgress} / {LevelProgressMaximum} XP";

    public string LevelName => Experience switch
    {
        < 100 => "Яйце",
        < 300 => "Малюк",
        < 600 => "Підліток",
        < 1000 => "Дорослий",
        _ => "Легенда"
    };

    public string NextLevelName => Experience switch
    {
        < 100 => "Малюк",
        < 300 => "Підліток",
        < 600 => "Дорослий",
        < 1000 => "Легенда",
        _ => "Максимальний рівень"
    };

    public async Task InitializeAsync()
    {
        await _progressService.LoadAsync();
        RefreshFromState();
    }

    public void Dispose()
    {
        _progressResetSubscription.Dispose();
        _petNameSubscription.Dispose();
        _achievementSubscription.Dispose();
        _toastTimer.Stop();
        _toastTimer.Tick -= OnToastTimerTick;
        _navigationService.Navigated -= OnNavigated;
    }

    private async Task AddTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle))
        {
            return;
        }

        await _progressService.AddHabitAsync(NewTaskTitle, NewTaskCategory);
        NewTaskTitle = string.Empty;
        InlineMessage = "Справу додано.";
        RefreshFromState();
    }

    private async Task CompleteTaskAsync(object? parameter)
    {
        if (parameter is not GameTask task)
        {
            return;
        }

        var result = task.IsCompleted
            ? await _progressService.UndoAsync(task.Id)
            : await _progressService.CompleteAsync(task.Id);
        InlineMessage = result.Message;
        RefreshFromState();
    }

    private async Task UndoTaskAsync(object? parameter)
    {
        if (parameter is not GameTask task)
        {
            return;
        }

        var result = await _progressService.UndoAsync(task.Id);
        InlineMessage = result.Message;
        RefreshFromState();
    }

    private async Task DeleteTaskAsync(object? parameter)
    {
        if (parameter is not GameTask task)
        {
            return;
        }

        await _progressService.DeleteHabitAsync(task.Id);
        InlineMessage = "Справу видалено.";
        RefreshFromState();
    }

    private async Task EditTaskAsync(object? parameter)
    {
        if (parameter is not GameTask task)
        {
            return;
        }

        var result = await _dialogService.EditHabitAsync(task, Categories);
        if (result is { } updated)
        {
            await _progressService.UpdateHabitAsync(task.Id, updated.Title, updated.Category);
            InlineMessage = "Зміни збережено.";
            RefreshFromState();
        }
    }

    private async Task ShopActionAsync(object? parameter)
    {
        if (parameter is not ShopItem item)
        {
            return;
        }

        if (!item.IsOwned)
        {
            InlineMessage = (await _shopService.PurchaseAsync(item.Id)).Message;
        }
        else if (item.IsEquipped)
        {
            await _shopService.UnequipAsync(item.Id);
            InlineMessage = "Предмет знято.";
        }
        else
        {
            await _shopService.EquipAsync(item.Id);
            InlineMessage = "Предмет одягнено.";
        }

        RefreshFromState();
    }

    private bool CanExecuteShopAction(object? parameter) =>
        parameter is ShopItem item && (item.IsOwned || item.IsLevelUnlocked && Coins >= item.Price);

    private Task SetStatisticsRangeAsync(object? parameter)
    {
        if (TryGetDays(parameter, out var days))
        {
            StatisticsDays = days;
            Statistics = _statisticsService.Calculate(_progressService.Current, days);
        }

        return Task.CompletedTask;
    }

    private Task SetCategoryFilterAsync(object? parameter)
    {
        if (parameter is string category)
        {
            SelectedCategoryFilter = category;
            RefreshVisibleTasks();
        }

        return Task.CompletedTask;
    }

    private Task NavigateAsync(object? parameter)
    {
        if (parameter is string page)
        {
            _navigationService.Navigate(page);
        }

        return Task.CompletedTask;
    }

    private void OnNavigated(string page) => Application.Current.Dispatcher.Invoke(() => OnPropertyChanged(nameof(CurrentPageKey)));

    private void OnAchievementUnlocked(AchievementUnlocked message)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var title = _achievementEngine.Evaluate(_progressService.Current).FirstOrDefault(item => item.Id == message.AchievementId)?.Title ?? "Досягнення";
            ToastMessage = $"Отримано: {title}";
            IsToastVisible = true;
            _toastTimer.Stop();
            _toastTimer.Start();
        });
    }

    private void OnToastTimerTick(object? sender, EventArgs e)
    {
        _toastTimer.Stop();
        IsToastVisible = false;
    }

    private Task ToggleThemeAsync()
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var current = dictionaries.FirstOrDefault(dictionary => dictionary.Source?.OriginalString.Contains("Colors.xaml", StringComparison.OrdinalIgnoreCase) == true || dictionary.Source?.OriginalString.Contains("Mint.xaml", StringComparison.OrdinalIgnoreCase) == true);
        var mintEnabled = current?.Source?.OriginalString.Contains("Mint.xaml", StringComparison.OrdinalIgnoreCase) == true;
        var replacement = new ResourceDictionary { Source = new Uri(mintEnabled ? "/VibeCode_V2;component/Themes/Colors.xaml" : "/VibeCode_V2;component/Themes/Mint.xaml", UriKind.Relative) };
        if (current is not null)
        {
            dictionaries[dictionaries.IndexOf(current)] = replacement;
        }

        return Task.CompletedTask;
    }

    private async Task ResetProgressAsync()
    {
        await _progressService.ResetAsync();
        RefreshFromState();
    }

    private void RefreshFromState()
    {
        var snapshot = _progressService.Current;
        Tasks.ReplaceWith(snapshot.Tasks);
        RefreshVisibleTasks();
        AchievementCards.ReplaceWith(_achievementEngine.Evaluate(snapshot));
        RefreshShop(snapshot);
        Experience = snapshot.Experience;
        Coins = snapshot.Coins;
        Streak = snapshot.Streak;
        Mood = DateTime.Now.Hour >= 22 || DateTime.Now.Hour < 6
            ? "Сонний"
            : Tasks.Count > 0 && Tasks.All(task => task.IsCompleted) ? "Щасливий" : "Звичайний";
        Phrase = Mood switch
        {
            "Сонний" => "Пізній час. Завершіть день спокійно.",
            "Щасливий" => "Усі справи на сьогодні виконано.",
            _ => "Прогрес зафіксовано."
        };
        _petName = snapshot.PetName;
        OnPropertyChanged(nameof(PetDisplayName));
        OnPropertyChanged(nameof(DailyProgress));
        OnPropertyChanged(nameof(AchievementHeader));
        OnPropertyChanged(nameof(AchievementProgress));
        Statistics = _statisticsService.Calculate(snapshot, StatisticsDays);
        UndoTaskCommand.NotifyCanExecuteChanged();
        ShopActionCommand.NotifyCanExecuteChanged();
    }

    private void RefreshShop(GameSnapshot snapshot) =>
        ShopItems.ReplaceWith(_shopService.GetItems(snapshot).Where(item => item.Category == _selectedShopCategory));

    private void RefreshVisibleTasks() => VisibleTasks.ReplaceWith(
        SelectedCategoryFilter == "Усі" ? Tasks : Tasks.Where(task => task.Category == SelectedCategoryFilter));

    private static bool TryGetDays(object? parameter, out int days)
    {
        if (parameter is int integer)
        {
            days = integer;
            return days is 7 or 30 or 90;
        }

        if (parameter is string text && int.TryParse(text, out days))
        {
            return days is 7 or 30 or 90;
        }

        days = 30;
        return false;
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

internal static class ObservableCollectionExtensions
{
    public static void ReplaceWith<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}

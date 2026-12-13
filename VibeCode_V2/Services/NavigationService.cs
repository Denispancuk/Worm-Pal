namespace VibeCode_V2.Services;

public sealed class NavigationService : INavigationService
{
    private static readonly HashSet<string> Pages = ["Tasks", "Achievements", "Shop", "Statistics"];

    public string CurrentPage { get; private set; } = "Tasks";

    public event Action<string>? Navigated;

    public void Navigate(string page)
    {
        if (!Pages.Contains(page) || string.Equals(CurrentPage, page, StringComparison.Ordinal))
        {
            return;
        }

        CurrentPage = page;
        Navigated?.Invoke(page);
    }
}

namespace VibeCode_V2.Services;

public interface INavigationService
{
    string CurrentPage { get; }
    event Action<string>? Navigated;
    void Navigate(string page);
}

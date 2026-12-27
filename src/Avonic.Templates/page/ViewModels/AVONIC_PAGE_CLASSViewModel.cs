namespace AVONIC_PAGE_NAMESPACE.ViewModels;

public sealed class AVONIC_PAGE_CLASSViewModel : ObservableObject
{
    private string _title = "AVONIC_PAGE_TITLE";

    public string Title
    {
        get => _title;
        set => Set(ref _title, value);
    }
}

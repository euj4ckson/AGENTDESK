using PCHomeAgent.Core.Configuration;
using System.Diagnostics;

namespace PCHomeAgent.App.ViewModels;

public sealed class EditableStartupAppViewModel : ViewModelBase
{
    private ActionType _type = ActionType.OpenApp;
    private string _name = string.Empty;
    private string _path = string.Empty;
    private string _arguments = string.Empty;
    private string _url = string.Empty;
    private string _searchText = string.Empty;
    private bool _enabled = true;
    private int _delaySeconds;

    public ActionType Type
    {
        get => _type;
        set
        {
            if (SetProperty(ref _type, value))
            {
                OnPropertyChanged(nameof(IsOpenAppAction));
                OnPropertyChanged(nameof(IsOpenUrlAction));
                OnPropertyChanged(nameof(IsYouTubeMusicAction));
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value))
            {
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    public string Path
    {
        get => _path;
        set
        {
            if (SetProperty(ref _path, value))
            {
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    public string Arguments
    {
        get => _arguments;
        set => SetProperty(ref _arguments, value);
    }

    public string Url
    {
        get => _url;
        set
        {
            if (SetProperty(ref _url, value))
            {
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (SetProperty(ref _enabled, value))
            {
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    public int DelaySeconds
    {
        get => _delaySeconds;
        set => SetProperty(ref _delaySeconds, value);
    }

    public bool IsOpenAppAction => Type == ActionType.OpenApp;

    public bool IsOpenUrlAction => Type == ActionType.OpenUrl;

    public bool IsYouTubeMusicAction => Type == ActionType.OpenYouTubeMusic;

    public string DisplayName
    {
        get
        {
            var baseName = string.IsNullOrWhiteSpace(Name)
                ? Type switch
                {
                    ActionType.OpenUrl => "Novo site",
                    ActionType.OpenYouTubeMusic => "Novo YouTube Music",
                    _ => "Novo app"
                }
                : Name;

            return Enabled ? baseName : $"{baseName} (off)";
        }
    }

    public string Summary
    {
        get
        {
            var targetLabel = Type switch
            {
                ActionType.OpenUrl => string.IsNullOrWhiteSpace(Url) ? "URL nao definida" : Shorten(Url),
                ActionType.OpenYouTubeMusic => string.IsNullOrWhiteSpace(SearchText)
                    ? string.IsNullOrWhiteSpace(Url) ? "musica nao definida" : Shorten(Url)
                    : $"busca: {Shorten(SearchText)}",
                _ => string.IsNullOrWhiteSpace(Path) ? "Executavel nao selecionado" : System.IO.Path.GetFileName(Path)
            };
            var delayLabel = DelaySeconds <= 0
                ? "sem atraso"
                : $"{DelaySeconds}s";

            return $"{targetLabel} | {delayLabel}";
        }
    }

    public void ApplyExecutableSelection(string filePath)
    {
        Path = filePath.Trim();

        if (string.IsNullOrWhiteSpace(Name) || Name.Equals("Novo app", StringComparison.OrdinalIgnoreCase))
        {
            Name = DetectFriendlyName(filePath);
        }
    }

    public StartupAppConfig ToModel()
    {
        return new StartupAppConfig
        {
            Type = Type,
            Name = Name.Trim(),
            Path = Path.Trim(),
            Arguments = string.IsNullOrWhiteSpace(Arguments) ? null : Arguments.Trim(),
            Url = string.IsNullOrWhiteSpace(Url) ? null : Url.Trim(),
            SearchText = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
            Enabled = Enabled,
            DelaySeconds = DelaySeconds
        };
    }

    public static EditableStartupAppViewModel CreateDefault(ActionType type = ActionType.OpenApp)
    {
        return new EditableStartupAppViewModel
        {
            Type = type,
            Name = type switch
            {
                ActionType.OpenUrl => "Novo site",
                ActionType.OpenYouTubeMusic => "Novo YouTube Music",
                _ => "Novo app"
            },
            Enabled = true
        };
    }

    public static EditableStartupAppViewModel CreateFromExecutable(string filePath, string? arguments = null)
    {
        var viewModel = CreateDefault();
        viewModel.ApplyExecutableSelection(filePath);
        viewModel.Arguments = arguments ?? string.Empty;
        return viewModel;
    }

    public EditableStartupAppViewModel Clone()
    {
        return new EditableStartupAppViewModel
        {
            Name = $"{Name} copia",
            Type = Type,
            Path = Path,
            Arguments = Arguments,
            Url = Url,
            SearchText = SearchText,
            Enabled = Enabled,
            DelaySeconds = DelaySeconds
        };
    }

    public static EditableStartupAppViewModel FromModel(StartupAppConfig model)
    {
        return new EditableStartupAppViewModel
        {
            Type = model.Type == ActionType.Unknown ? ActionType.OpenApp : model.Type,
            Name = model.Name,
            Path = model.Path,
            Arguments = model.Arguments ?? string.Empty,
            Url = model.Url ?? string.Empty,
            SearchText = model.SearchText ?? string.Empty,
            Enabled = model.Enabled,
            DelaySeconds = model.DelaySeconds
        };
    }

    private static string DetectFriendlyName(string filePath)
    {
        try
        {
            var versionInfo = FileVersionInfo.GetVersionInfo(filePath);
            if (!string.IsNullOrWhiteSpace(versionInfo.ProductName))
            {
                return versionInfo.ProductName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(versionInfo.FileDescription))
            {
                return versionInfo.FileDescription.Trim();
            }
        }
        catch
        {
        }

        return System.IO.Path.GetFileNameWithoutExtension(filePath);
    }

    private static string Shorten(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length > 40 ? $"{trimmed[..37]}..." : trimmed;
    }
}

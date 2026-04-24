using System.Collections.ObjectModel;
using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.App.ViewModels;

public sealed class EditableCommandViewModel : ViewModelBase
{
    private string _name = string.Empty;
    private bool _enabled = true;
    private string _voiceTriggersText = string.Empty;
    private string _clapCountText = string.Empty;
    private string _responseText = string.Empty;

    public EditableCommandViewModel()
    {
        Actions.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ActionSummary));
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

    public string VoiceTriggersText
    {
        get => _voiceTriggersText;
        set => SetProperty(ref _voiceTriggersText, value);
    }

    public string ClapCountText
    {
        get => _clapCountText;
        set => SetProperty(ref _clapCountText, value);
    }

    public string ResponseText
    {
        get => _responseText;
        set => SetProperty(ref _responseText, value);
    }

    public ObservableCollection<EditableActionViewModel> Actions { get; } = [];

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Name)
            ? "Novo comando"
            : Enabled ? Name : $"{Name} (off)";

    public string ActionSummary =>
        Actions.Count == 0
            ? "Sem acoes configuradas."
            : string.Join(" -> ", Actions.Select(action => action.ActionType.ToString()));

    public AgentCommand ToModel()
    {
        return new AgentCommand
        {
            Name = Name.Trim(),
            Enabled = Enabled,
            ResponseText = string.IsNullOrWhiteSpace(ResponseText) ? null : ResponseText.Trim(),
            Triggers = new TriggerConfig
            {
                Voice = ParseVoiceTriggers(VoiceTriggersText),
                Claps = ParseClapCount(ClapCountText)
            },
            Actions = Actions.Select(action => action.ToModel()).ToList()
        };
    }

    public static EditableCommandViewModel CreateDefault()
    {
        var command = new EditableCommandViewModel
        {
            Name = "Novo comando",
            Enabled = true
        };
        command.Actions.Add(EditableActionViewModel.CreateDefault());
        return command;
    }

    public static EditableCommandViewModel FromModel(AgentCommand model)
    {
        var command = new EditableCommandViewModel
        {
            Name = model.Name,
            Enabled = model.Enabled,
            VoiceTriggersText = string.Join(Environment.NewLine, model.Triggers.Voice),
            ClapCountText = model.Triggers.Claps?.ToString() ?? string.Empty,
            ResponseText = model.ResponseText ?? string.Empty
        };

        foreach (var action in model.Actions)
        {
            command.Actions.Add(EditableActionViewModel.FromModel(action));
        }

        return command;
    }

    private static List<string> ParseVoiceTriggers(string source)
    {
        return source
            .Replace("\r", string.Empty)
            .Split(['\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static int? ParseClapCount(string source)
    {
        return int.TryParse(source, out var clapCount) && clapCount > 0
            ? clapCount
            : null;
    }
}

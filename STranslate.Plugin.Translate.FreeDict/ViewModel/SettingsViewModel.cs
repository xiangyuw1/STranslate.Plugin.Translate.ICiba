using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;

namespace STranslate.Plugin.Translate.FreeDict.ViewModel;

public partial class SettingsViewModel : ObservableObject
{
    private readonly Main _main;
    private readonly Settings _settings;
    private readonly IPluginContext _context;

    public SettingsViewModel(Main main, Settings settings, IPluginContext context)
    {
        _main = main;
        _settings = settings;
        _context = context;
        _chineseApiId = settings.ChineseApiId ?? "";
        _chineseApiKey = settings.ChineseApiKey ?? "";
    }

    [ObservableProperty]
    private string _chineseApiId;

    [ObservableProperty]
    private string _chineseApiKey;

    [ObservableProperty]
    private string _validateResult = string.Empty;

    partial void OnChineseApiIdChanged(string value)
    {
        _settings.ChineseApiId = value;
        _context.SaveSettingStorage<Settings>();
    }

    partial void OnChineseApiKeyChanged(string value)
    {
        _settings.ChineseApiKey = value;
        _context.SaveSettingStorage<Settings>();
    }

    [RelayCommand]
    private async Task ValidateAsync()
    {
        ValidateResult = "验证中...";
        ValidateResult = await _main.ValidateAsync();
    }
}

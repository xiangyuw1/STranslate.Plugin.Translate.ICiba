using STranslate.Plugin.Translate.FreeDict.View;
using STranslate.Plugin.Translate.FreeDict.ViewModel;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Controls;

namespace STranslate.Plugin.Translate.FreeDict;

public partial class Main : DictionaryPluginBase
{
    private const string EnglishApiUrl = "https://api.dictionaryapi.dev/api/v2/entries/en/{0}";
    private const string ChineseApiUrl = "https://cn.apihz.cn/api/zici/chaciyu.php?id=88888888&key=88888888&words={0}";

    private Control? _settingUi;
    private SettingsViewModel? _viewModel;
    private Settings Settings { get; set; } = null!;
    private IPluginContext Context { get; set; } = null!;

    public override Control GetSettingUI()
    {
        _viewModel ??= new SettingsViewModel();
        _settingUi ??= new SettingsView { DataContext = _viewModel };
        return _settingUi;
    }

    public override void Init(IPluginContext context)
    {
        Context = context;
        Settings = context.LoadSettingStorage<Settings>();
    }

    public override void Dispose() { }

    public override async Task TranslateAsync(string content, DictionaryResult result, CancellationToken cancellationToken = default)
    {
        // Only support single words, not sentences
        if (content.Contains(' ') || content.Contains('\t') || content.Contains('\n'))
        {
            result.ResultType = DictionaryResultType.NoResult;
            return;
        }

        if (Util.IsChinese(content))
            await TranslateChineseAsync(content, result, cancellationToken);
        else
            await TranslateEnglishAsync(content, result, cancellationToken);
    }

    #region English (Free Dictionary API)

    private async Task TranslateEnglishAsync(string content, DictionaryResult result, CancellationToken cancellationToken)
    {
        var url = string.Format(EnglishApiUrl, Uri.EscapeDataString(content.ToLower()));
        var response = await Context.HttpService.GetAsync(url, cancellationToken);

        var doc = JsonDocument.Parse(response);
        var root = doc.RootElement;

        // API returns an array, or an object with "title" on error
        if (root.ValueKind != JsonValueKind.Array)
        {
            result.ResultType = DictionaryResultType.NoResult;
            return;
        }

        var entries = root.EnumerateArray().ToList();
        if (entries.Count == 0)
        {
            result.ResultType = DictionaryResultType.NoResult;
            return;
        }

        var firstEntry = entries[0];

        if (!firstEntry.TryGetProperty("word", out var wordElement) ||
            wordElement.GetString() is not { } word ||
            string.IsNullOrEmpty(word))
        {
            result.ResultType = DictionaryResultType.NoResult;
            return;
        }

        result.Text = word;
        result.ResultType = DictionaryResultType.Success;

        // Extract phonetics
        var symbol = new Symbol();
        if (firstEntry.TryGetProperty("phonetics", out var phonetics) && phonetics.ValueKind == JsonValueKind.Array)
        {
            foreach (var phonetic in phonetics.EnumerateArray())
            {
                if (phonetic.TryGetProperty("text", out var text) && !string.IsNullOrEmpty(text.GetString()))
                    symbol.Phonetic = text.GetString()!;

                if (phonetic.TryGetProperty("audio", out var audio) && !string.IsNullOrEmpty(audio.GetString()))
                    symbol.AudioUrl = audio.GetString()!;
            }
        }

        result.Symbols.Add(symbol);

        // Extract meanings
        if (firstEntry.TryGetProperty("meanings", out var meanings) && meanings.ValueKind == JsonValueKind.Array)
        {
            foreach (var meaning in meanings.EnumerateArray())
            {
                if (!meaning.TryGetProperty("partOfSpeech", out var posElement))
                    continue;

                var partOfSpeech = posElement.GetString() ?? "";

                if (meaning.TryGetProperty("definitions", out var definitions) && definitions.ValueKind == JsonValueKind.Array)
                {
                    var dictMean = new DictMean { PartOfSpeech = partOfSpeech };
                    foreach (var def in definitions.EnumerateArray())
                    {
                        if (!def.TryGetProperty("definition", out var defElement))
                            continue;

                        var definition = defElement.GetString() ?? "";
                        var example = def.TryGetProperty("example", out var exElement) ? exElement.GetString() : null;

                        var entry = string.IsNullOrEmpty(example)
                            ? definition
                            : $"{definition}  eg: {example}";

                        dictMean.Means.Add(entry);
                    }

                    if (dictMean.Means.Count > 0)
                        result.DictMeans.Add(dictMean);
                }
            }
        }
    }

    #endregion

    #region Chinese (apihz.cn Chinese Dictionary API)

    private async Task TranslateChineseAsync(string content, DictionaryResult result, CancellationToken cancellationToken)
    {
        var url = string.Format(ChineseApiUrl, Uri.EscapeDataString(content));
        var response = await Context.HttpService.GetAsync(url, cancellationToken);

        var doc = JsonDocument.Parse(response);
        var root = doc.RootElement;

        if (!root.TryGetProperty("code", out var codeElement) || codeElement.GetInt32() != 200)
        {
            var msg = root.TryGetProperty("msg", out var msgElement) ? msgElement.GetString() : "Unknown error";
            result.ResultType = DictionaryResultType.Error;
            result.Text = $"API error: {msg}";
            return;
        }

        var wordName = root.TryGetProperty("words", out var wElement) ? wElement.GetString() : content;
        result.Text = wordName ?? content;
        result.ResultType = DictionaryResultType.Success;

        var symbol = new Symbol();

        // Pinyin
        if (root.TryGetProperty("zcpy", out var pinyin) && !string.IsNullOrEmpty(pinyin.GetString()))
            symbol.Phonetic = pinyin.GetString()!;

        result.Symbols.Add(symbol);

        // Content/explanation - strip HTML tags
        if (root.TryGetProperty("content", out var contentElement) && !string.IsNullOrEmpty(contentElement.GetString()))
        {
            var rawContent = contentElement.GetString()!;
            var cleanContent = HtmlTagRegex().Replace(rawContent, "").Trim();

            if (!string.IsNullOrEmpty(cleanContent))
            {
                result.DictMeans.Add(new DictMean
                {
                    PartOfSpeech = "释义",
                    Means = { cleanContent }
                });
            }
        }

        // Part of speech
        if (root.TryGetProperty("cx", out var cx) && !string.IsNullOrEmpty(cx.GetString()))
        {
            result.DictMeans.Add(new DictMean
            {
                PartOfSpeech = "词性",
                Means = { cx.GetString()! }
            });
        }

        // Network explanation
        if (root.TryGetProperty("wljs", out var wljs) && !string.IsNullOrEmpty(wljs.GetString()))
        {
            var networkMeaning = HtmlTagRegex().Replace(wljs.GetString()!, "").Trim();
            if (!string.IsNullOrEmpty(networkMeaning))
            {
                result.DictMeans.Add(new DictMean
                {
                    PartOfSpeech = "网络释义",
                    Means = { networkMeaning }
                });
            }
        }
    }

    #endregion

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();
}

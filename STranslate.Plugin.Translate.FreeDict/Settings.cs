namespace STranslate.Plugin.Translate.FreeDict;

public class Settings
{
    /// <summary>
    /// 用户自定义的中文词典 API ID（留空则使用公共 ID）
    /// </summary>
    public string ChineseApiId { get; set; } = "";

    /// <summary>
    /// 用户自定义的中文词典 API KEY（留空则使用公共 KEY）
    /// </summary>
    public string ChineseApiKey { get; set; } = "";
}

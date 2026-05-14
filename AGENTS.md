# AGENTS.md

## Repository overview
- STranslate.Plugin.Translate.FreeDict is a community-maintained dictionary plugin for [STranslate](https://github.com/ZGGSONG/STranslate).
- It provides free word lookups using [Free Dictionary API](https://dictionaryapi.dev/) (English) and [Chinese Dictionary API](https://www.apihz.cn/) (Chinese).
- No API key is required for either service.
- This plugin only supports single-word lookups; sentence input is silently rejected.

## Key paths
- `Main.cs` — Core plugin logic: language detection, API calls, result parsing.
- `plugin.json` — Plugin metadata (ID, name, version, DLL filename).
- `Settings.cs` — Plugin settings class (currently empty, reserved for future use).
- `Util.cs` — Utility methods (Chinese character detection).
- `STranslate.Plugin.Translate.FreeDict.csproj` — Project file targeting `net10.0-windows`.
- `View/SettingsView.xaml` + `View/SettingsView.xaml.cs` — Settings UI panel.
- `ViewModel/SettingsViewModel.cs` — Settings view model (currently empty).
- `Languages/*.xaml` — WPF resource dictionaries for UI localization (en, zh-cn).
- `icon.png` — Plugin icon displayed in STranslate.
- `.github/workflows/release.yml` — CI workflow: builds Release and publishes `.spkg` on tag push.

## Developer commands
- **Build (Debug)** — requires STranslate source tree at `../../` relative to this plugin:
  ```powershell
  dotnet build STranslate.Plugin.Translate.FreeDict.csproj --configuration Debug
  ```
- **Build (Release)**:
  ```powershell
  dotnet build STranslate.Plugin.Translate.FreeDict.csproj --configuration Release
  ```
- **Package as .spkg**:
  ```powershell
  dotnet msbuild STranslate.Plugin.Translate.FreeDict.csproj -t:PackageAsSpkg -p:Configuration=Release
  ```
  Output: `.artifacts/Release/Plugins/STranslate.Plugin.Translate.FreeDict/plugins/STranslate.Plugin.Translate.FreeDict.spkg`
- **Important**: Close STranslate before building; the build locks `STranslate.Plugin.dll`.

## Architecture notes
- The plugin extends `DictionaryPluginBase` from `STranslate.Plugin` SDK.
- `TranslateAsync` is the entry point: it checks for spaces/tabs/newlines to reject sentences, then routes to `TranslateEnglishAsync` or `TranslateChineseAsync` based on `Util.IsChinese()`.
- English API returns JSON array; Chinese API returns a JSON object with `code: 200` on success.
- Results are populated into `DictionaryResult` with `Symbol` (phonetic/audio) and `DictMean` (part of speech + meanings).
- `DictMean.Means` is `ObservableCollection<string>`, not a plain string. Use `collection.Add(item)` syntax.

## SDK type reference
| Type | Properties |
|------|------------|
| `Symbol` | `Label` (string), `Phonetic` (string), `AudioUrl` (string) |
| `DictMean` | `PartOfSpeech` (string), `Means` (ObservableCollection\<string\>) |
| `DictionaryResultType` | `None`, `Success`, `Error`, `NoResult` |

## CI/CD
- Pushing a tag like `v1.0.0` triggers `.github/workflows/release.yml`.
- The workflow checks out ZGGSONG/STranslate (for Plugin SDK), then checks out this repo into `src/Plugins/`, builds Release, runs `PackageAsSpkg`, and creates a GitHub Release with the `.spkg` file.
- To release: `git tag v1.0.0 && git push origin v1.0.0`

## Notes for agents
- This repo is designed to be used as a git submodule at `src/Plugins/STranslate.Plugin.Translate.FreeDict/` inside the STranslate repository.
- The `.csproj` uses relative paths (`..\..\STranslate.Plugin\STranslate.Plugin.csproj`) to reference the Plugin SDK. Do not change this to an absolute path.
- Code style follows the parent STranslate project: 4-space indentation, block-scoped namespaces, file-scoped namespaces preferred for new files.
- Documentation and comments should be written in Simplified Chinese for consistency with the parent project; code identifiers remain in English.
- Do not add external NuGet dependencies unless absolutely necessary; the plugin SDK provides all required services via `IPluginContext`.

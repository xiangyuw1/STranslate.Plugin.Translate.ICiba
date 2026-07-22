# AGENTS.md

## Repository overview
- STranslate.Plugin.Translate.FreeDict is a community-maintained dictionary plugin for [STranslate](https://github.com/ZGGSONG/STranslate).
- It provides free word lookups using [Free Dictionary API](https://dictionaryapi.dev/) (English) and [Chinese Dictionary API](https://www.apihz.cn/) (Chinese).
- No API key is required for either service.
- This plugin supports single-word and phrase lookups using free dictionary APIs.
- This plugin is no longer bundled with STranslate; users install it manually via the `.spkg` package.

## Key paths
- `STranslate.Plugin.Translate.FreeDict/` — Project directory (must match repo name for plugin marketplace).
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
- **Build (Debug)** — builds DLL only:
  ```powershell
  dotnet build STranslate.Plugin.Translate.FreeDict/STranslate.Plugin.Translate.FreeDict.csproj --configuration Debug
  ```
- **Build (Release)** — builds DLL only:
  ```powershell
  dotnet build STranslate.Plugin.Translate.FreeDict/STranslate.Plugin.Translate.FreeDict.csproj --configuration Release
  ```
- **Package as .spkg** — builds and creates plugin package:
  ```powershell
  dotnet msbuild STranslate.Plugin.Translate.FreeDict/STranslate.Plugin.Translate.FreeDict.csproj -t:PackageAsSpkg -p:Configuration=Release
  ```
  Output: `.artifacts/Release/Plugins/STranslate.Plugin.Translate.FreeDict/plugins/STranslate.Plugin.Translate.FreeDict.spkg`

> **Note**: `dotnet build` only produces the DLL. To get the `.spkg` plugin package, you must run the `PackageAsSpkg` target separately.

### Standalone Plugin Build Notes
- This project references `STranslate.Plugin` via NuGet package, not ProjectReference.
- The `PackageAsSpkg` target is provided by the `STranslate.Plugin` NuGet package's `.targets` file.
- Output paths are relative to the project root (e.g., `.artifacts/`), not `..\..\`.
- The plugin can be built independently without the STranslate source tree.

## Architecture notes
- The plugin extends `DictionaryPluginBase` from `STranslate.Plugin` SDK.
- `TranslateAsync` is the entry point: it routes to `TranslateEnglishAsync` or `TranslateChineseAsync` based on `Util.IsChinese()`.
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
- The workflow builds Release and publishes `.spkg` as a GitHub Release asset.
- To release: `git tag v1.0.0 && git push origin v1.0.0`

## Notes for agents
- This repo is designed to be used as a standalone plugin project, not as a git submodule.
- The `.csproj` uses NuGet package reference for `STranslate.Plugin`, not ProjectReference with relative paths.
- Code style follows the parent STranslate project: 4-space indentation, block-scoped namespaces, file-scoped namespaces preferred for new files.
- Documentation and comments should be written in Simplified Chinese for consistency with the parent project; code identifiers remain in English.
- Do not add external NuGet dependencies unless absolutely necessary; the plugin SDK provides all required services via `IPluginContext`.

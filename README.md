# KokoroNui

*Stitching hearts into characters.*

C# / .NET 10 的 2D 角色製作工具。第一位角色是裝幀師綴目織葉（Oriha Tsuzurime）。CLI 從已登記的原畫產生分層 PNG、補畫、網格、參數、動畫和 INP1。PaperDoll.Core 負責求值與物理，PaperDoll.WebGL 在瀏覽器即時繪製。

## 本機預覽

在此工作目錄的 PowerShell 執行。若本機服務已開啟，直接前往 [Viewer](http://127.0.0.1:5093/)。

```powershell
.\artifacts\app\KokoroNui.Cli.exe serve artifacts/oriha/Oriha.inp
```

啟動後預設循環 Idle。可選 Blink、Smile、Surprise 或 Turn，Play / Pause 控制播放。Drag gaze 以滑鼠控制視線，拖曳畫布平移，滾輪縮放。滑桿或視線控制會停止目前動畫，Reset 回到預設姿勢。關閉 Physics 後可手動調整 Sway。頁尾顯示 FPS 與每幀時間。只綁定位址 127.0.0.1。

## 從原始碼建置

驗證環境為 Windows x64、.NET 10 SDK 10.0.405、桌面 Chrome。相鄰目錄 `../PaperDoll.WebGL` 需有 src/PaperDoll.Core 及已發佈的 artifacts/webgl。若缺少後者，依[該專案說明](https://github.com/tingwei628/PaperDoll.WebGL/blob/78f95cf68eab23de100df7fd87929d94bd178ec4/docs/webgl-poc.md)在該目錄執行 `./scripts/webgl.ps1`。自訂路徑可用 MSBuild 屬性 PaperDollRoot 和環境變數 PAPERDOLL_VIEWER，請給絕對路徑。

[新版檢視器](https://github.com/tingwei628/PaperDoll.WebGL/blob/78f95cf68eab23de100df7fd87929d94bd178ec4/docs/camera.md) 內建視線控制。若要使用攝影機，請先依該文件準備追蹤模型，再建置檢視器。使用 [b0b20df](https://github.com/tingwei628/PaperDoll.WebGL/tree/b0b20df4d488f4cfdc5452573e1141a361da0a27) 等未提供視線控制的版本時，KokoroNui 會載入 Blazor 視線控制區。

```powershell
# 本機僅安裝全域 SDK 11 時，選取相鄰專案的本機 SDK 10
$env:DOTNET_ROOT = (Resolve-Path ../PaperDoll.WebGL/.libraries/dotnet).Path
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:RestoreSources = "https://api.nuget.org/v3/index.json"
dotnet build -c Release
dotnet publish src/KokoroNui.Cli -c Release --no-build -o artifacts/app
$cli = "artifacts/app/KokoroNui.Cli.exe"
& $cli probe artifacts/probe.inp
& $cli validate artifacts/probe.inp
dotnet test -c Release --no-build --filter "Category!=Portrait"
```

角色原畫和生成物在本機私有目錄，不隨 Git 發佈。取得授權且有完整角色材料時，從倉庫根目錄執行以下命令。若已手修 filled，先閱讀[更新流程](docs/model-pipeline.md)。

```powershell
& $cli build assets/characters/oriha/original.png artifacts/oriha
& $cli validate artifacts/oriha/Oriha.inp
dotnet test -c Release --no-build --logger "trx;LogFileName=release.trx" --results-directory artifacts/tests
& $cli serve artifacts/oriha/Oriha.inp
```

## 適用範圍

角色美術、設定稿、遮罩路徑、特徵點和關鍵形狀設計由 Agent 協助。程式重播指定角色的處理規則，不會為任意原畫自動設計拆件。執行時不需要 AI 服務、模型權重或 API 金鑰。

- [架構與相容性](docs/architecture.md) · [原創設計與檢查範圍](docs/character-design.md)
- [製作流程與檔案](docs/model-pipeline.md) · [驗證結果與已知限制](docs/validation.md)
- [MIT 程式碼授權](LICENSE) · [素材使用條件](assets/LICENSE.md) · [第三方聲明](THIRD-PARTY-NOTICES.md)

# 驗證報告

2026-12-20 於 Windows x64 以相鄰 PaperDoll.WebGL b0b20df、.NET SDK 10.0.405、桌面 Chrome、Microsoft.Playwright 1.55.0 驗證。測試由 C# 控制無頭 Chrome，允許 SwiftShader。沒有量測實體 GTX 1650 上的效能。操作方式見 [README](../README.md)。

## 結果與證據

| 檢查 | 結果 |
| --- | --- |
| Release CLI 與測試 | 建置零警告、零錯誤。12 項通過、0 失敗、0 略過。完整紀錄 artifacts/tests/release.trx。 |
| 發佈版 | 直接對 127.0.0.1:5093 重跑 PoseGallery 通過，見 artifacts/tests/live.trx。 |
| 最小測試圖 | Core 讀回 50% Alpha 色塊的 RGBA 為 (120,40,20,128)。Chrome 左上深綠及其餘半透明珊瑚色。錯誤檔頭、截斷檔和空場景會被拒絕。 |
| 素材及網格 | 27 個原始切片，30 個完成圖層，6,400 個三角形。檢查透明度、邊界、重組誤差、所有有墨像素的覆蓋、UV 回推、重複有向邊、索引及三角形方向。 |
| INP1 | 2,799,611 bytes。34 節點、30 張貼圖、15 個參數、5 段動畫、1 個 SimplePhysics。Core 無載入診斷。 |
| 重建 | 新目錄重建和 update 逐位元組比對一致。改動單張虹膜會更新模型，Face 網格檔案的修改時間不變。 |
| 變形與物理 | 檢查插值中點、鼻與輪廓的非等量位移、遮罩及單眼閉合。64 組極值與 Idle 1,200 次 1/60 秒更新，動畫每 6 幀取樣。取樣未見反向或非有限三角形。 |
| 瀏覽器畫面 | 檢查載入、15 個控制項、點選視線區、播放暫停、錯誤訊息、眼嘴區域像素變化、髮束位移。以 Playwright 時鐘跑 Turn 1,152 毫秒兩次，比對物理開關下的髮束區域。 |

Oriha.inp SHA-256 為 `6709E22BDD5153D71E2D355308FFB997F75856CC141A3C1CE42C9973FE640C67`。此值僅適用於本次輸入和工具版本。

## 重現

合併前以 PaperDoll.WebGL 的 b0b20df 與 78f95cf 兩版檢視器各跑過 12 項測試，皆通過。後者已內建視線控制，KokoroNui 只在舊版補上 Blazor 控制區。測試確認畫面只有一個視線控制區，點擊寬度 75% 的位置後 EyeLookX 為 0.5。為了讓兩次轉頭動畫從相同的時間起點開始，測試在載入頁面前暫停瀏覽器時鐘，並在播放與暫停後檢查時間。若 `PAPERDOLL_VIEWER` 指向含有追蹤模型的目錄，測試也會核對模型的 HTTP 回應類型與長度，不會開啟實體攝影機。

按 README 先建模再執行 dotnet test。沒有私人原畫時 Portrait 測試會明確標為略過。若已有本機發佈版服務，在 PowerShell 設定 `$env:KOKORONUI_TEST_PUBLISHED="1"` 並執行 `dotnet test -c Release --no-build --filter FullyQualifiedName~VisualTests`。未設定時以臨時隨機連接埠啟動測試服務。固定輸入列在 tests/KokoroNui.Tests/VisualTests.cs。

artifacts/oriha/shots 內的 viewer.png 為整頁畫面，faces.png 為 16 張臉部裁切總覽。另存 neutral、blink、half、look-left/right/up/down、mouth、smile、surprise、left/right、up/down、tilt、extreme、sway、physics 與 physics-off 的畫布截圖。使用無頭瀏覽器原生截圖。FPS 為單次當下顯示值。

## 迭代紀錄

| 現象 | 原因、嘗試與修正 | 驗證與餘留問題 |
| --- | --- | --- |
| 右眼虹膜失去紋理 | 補畫時水平鏡像影響後續圖層。為每次底畫加上畫布狀態保存及還原。 | 重組和左右視線截圖可見兩眼高光。極端側視仍有些許虹膜邊緣色差。 |
| 閉眼有殘影，轉頭時肩部與髮束有縫 | 只沿可見像素切開會露出原本被遮擋的區域。清除膚色底層殘留睫線，擴大肩部補畫並延伸髮片接縫。裁切過度的鬢髮改以輪廓篩選與連通區去雜點。 | 比對 artifacts/review-v1 和最新 shots。閉眼可完整遮住眼白，較大缺口已修補。極值仍可見髮際、眼尾、耳旁及頸部小接縫。 |
| 關閉物理後 Sway 沒有歸零 | 檢查 PuppetInstance.PhysicsEnabled 後確認驅動停止時保留上一個值。測試分開檢查凍結與主控端歸零。 | 固定步長及瀏覽器開關測試通過。僅一組擺錘，頭髮與領巾共用相位。 |
| 視線控制無回應 | Razor SDK 未提供框架腳本。改用 Web SDK，並提供 .type-symbols MIME。發佈後從倉庫根目錄啟動時腳本回應為空，改用執行檔目錄為 ContentRoot，連線後才顯示拖曳區。 | 發佈版腳本回傳 200,648 bytes。Chrome 點選後 EyeLookX 為 0.5。拖曳區依賴本機 Blazor Server，模型本身可獨立載入。 |

## 限制

正面半身小角度 2.5D 模型，沒有側臉和背面的完整動畫。嘴型採連續開合和嘴角控制，缺少音素和精細表情修形。補畫以遮擋安全範圍為限，單獨觀看被遮擋的區域可見簡化填色。視覺檢查包含 Agent 檢視與局部像素比較，無法涵蓋全部參數組合、所有自交、長時間穩定性或判定美術自然度。未驗證其他瀏覽器、行動裝置或 Inochi Creator 回編相容性。未完成人工美術驗收、商用授權與全面相似度查核。

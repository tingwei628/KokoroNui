# Oriha 製作流程

來源位於 assets/characters/oriha。原畫與設定稿保留原檔。CLI 固定使用 1024 × 1536 的前視原畫構圖，以左上角為原點。Left、Right 依觀看者方向命名。執行時只讀入 PNG。相同尺寸的其他角色仍須重新設計切線、補畫與綁定。

## 階段

以 DIR 表示獨立的輸出目錄，驗證預設為 artifacts/oriha。命令皆由倉庫根目錄呼叫 KokoroNui.Cli。

| 指令 | 輸入及輸出 |
| --- | --- |
| import ORIGINAL DIR | 依 Oriha.cs 路徑、顏色判斷及眼緣採樣切割，保存 raw/*.png、raw.json 和 raw.png。 |
| inpaint ORIGINAL DIR | 直接取原畫重新取樣，在可見像素下補畫額頭、臉、耳、頸、衣物、頭髮、眼白和虹膜，另畫口腔、牙齒與舌頭。輸出 filled/*.png、manifest.json、landmarks.json 與 compose.png。 |
| compose DIR | 從 manifest 與 filled 重組閉口睜眼的靜止參考，套用虹膜遮罩。 |
| mesh DIR | 依圖層類別設定 7 至 44 像素間距，移除完全透明網格單元，共用頂點。輸出 mesh/*.json 和 mesh.png。青線表示三角形、紫點表示頂點、金色表示 Alpha 輪廓。 |
| rig DIR | 依 manifest、網格和角色規則產出靜態參數版 rig.json，可先行測試綁定。 |
| animate DIR | 重建 rig.json，加入動畫與 SimplePhysics。包含 rig 階段。 |
| export DIR | 依 manifest 排序封裝 rig.json 與預乘 PNG，先由 Core 讀回並核對，成功才寫入 Oriha.inp。 |
| validate FILE | 載入並檢查此工具輸出的 INP1。驗證器要求所有關鍵形狀齊全、統一三角形方向且無 Core 診斷。其他編輯器允許的資料可能不符合此子集。 |
| build ORIGINAL DIR | 重做 import、inpaint、mesh、animate、export。會覆寫 DIR 的生成檔，不要把唯一的手修檔放在此處。 |
| update DIR | 從已編輯的 filled 與 manifest 重做 compose、mesh、animate、export，保留手修圖。 |

## 修改與重用

各貼圖使用一般透明 PNG，裁切座標記在 manifest 的 Position 和 Bounds。Pivot 是原畫上的絕對像素。ParentId 2 為身體、3 為頭。DrawOrder 由小到大疊放，匯出時反號。Mask 是來源圖層 ID。眼白約束虹膜，口腔約束牙齒和舌頭。瞳孔與高光跟隨虹膜，睫毛與上眼皮共用貼圖，肩膀與外套共用軀幹貼圖。原始拆件不包含新繪的口腔三層。

改動單張 filled 貼圖時維持裁切尺寸，若更動裁切請同步調整 manifest。使用 update，網格快取採像素與圖層資料，預乘快取採 PNG 的 SHA-256。不變檔案不覆寫。合成、整體綁定、封裝和驗證仍需重跑。修改網格或編碼演算法時更新快取版本或使用新目錄。僅調整 rig.json 的動畫後可直接 export。重跑 animate 會取代手修的 rig.json。landmarks.json 是程式內控制點的可讀快照，修改來源在 Oriha.cs。

## 動作

HeadAngleX/Y 依眼、鼻、嘴、臉和髮層深度產生不同逐點位移，同時調整遠近側輪廓與耳飾排序。Z 使用頸部樞紐旋轉。EyeOpen 將睫線向下彎合，眼白壓縮，最後才淡去眼白、虹膜與下睫毛。MouthOpen 移動唇線並展開口腔，MouthSmile 改變嘴角和寬度。呼吸牽動肩膀與胸口。頭部上的一個擺錘驅動 Sway，依位置和距離帶動兩鬢、髮梢、耳墜與領巾。實際求值、插值、動畫和物理由 PaperDoll.Core 執行。

## 美術來源

原畫與參考板由內建圖像工具生成。切割路徑、樣本位置、補畫顏色曲線、分層方式、五官深度與動作幅度由 Agent 依本張原畫及實際截圖設定。C# 負責按規則重做像素處理、網格、關鍵形狀與匯出。沒有人工審稿或商業授權結論。

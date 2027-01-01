# 教室階段交接

## 取得本局資料

`SampleScene` 由 `GameFlowUI` 自動啟動。`StartInScavenging` 目前為 `false`，按 Play 從主選單開始。流程為 `MainMenu → DailyBriefing → Scavenging → Transit → Classroom → Ending`。3 秒黑畫面結束後，`CompleteTransit()` 先切換至 `Classroom`，觸發 `StateChanged`，再發出 `ClassroomReady(GameSessionData)`。事件交付的是 `GameManager.Instance.Session` 的同一個物件，背包與狀態已由搜刮階段結算。

## GameSessionData

| 欄位 | 存取 | 意義 |
| --- | --- | --- |
| `Satiety`、`Spirit` | 可讀寫 | 飽食初始 50、精神初始 60，限制在 0–100。提早出門每剩滿 10 秒加 2 精神，進教室時已計入 |
| `Violations` | 可讀寫 | 違規初始 0，限制在 0–3 |
| `PhoneBattery`、`PhoneDisabled` | 可讀寫 | 電量初始 3，限制在 0–3。失效旗標初始為 false，供 E10 記錄本局手機失效 |
| `HomeworkDoneAtNap` | 可讀寫 | F3 午休補作業，供後續 E18 判斷 |
| `FreeBorrowOrPeek` | 可讀寫 | E08 遞衛生紙後，供下一次符合規則的「借」或「偷看」免扣值且必成功 |
| `PendingToiletUrgency` | 可讀寫 | 記錄下一節待處理的尿急效果，教室負責結算及清除 |
| `Weather`、`GuaranteedEventId` | 唯讀 | 晴、雨或寒流，以及班群指定的 E04／E05／E09／E18 |
| `RemainingSeconds` | 出門前可寫 | 搜刮初始 60 秒，出門後凍結，超時出門為 0 |
| `HasDeparted`、`StartedEmptyBag` | 唯讀 | 出門時由 `TryDepart` 設定。空包旗標保存的是出門當下的狀態 |
| `Bag`、`UsedSlots` | 唯讀 | 出門時的道具與已用格數。`BagCapacity` 為 12，出門後不能用 `TryAddItem` 或 `TryRemoveItem` 改包 |
| `UsedItemIds`、`UnusedItemIds` | 唯讀清單 | 出門時包內道具先列為未用。`MarkItemUsed(id)` 首次成功時移至已用，同一 ID 再呼叫會回傳 false |

`ItemDefinition.Uses` 是型錄定義的使用次數，`MarkItemUsed` 只記錄是否用過。正式教室需自行追蹤可多次使用的道具剩餘次數、節次和事件進度。

## GameManager 與結局

- `StartNewGame()` 建立新 session 並進入今日情報。`BeginScavenging()` 進搜刮，`Depart(early)` 結算出門並進轉場，`CompleteTransit()` 交接教室。`ReturnToMainMenu()` 清除本局。
- 可讀 `State`、`Session`、`IsPaused`、`EndingId`，並訂閱 `StateChanged`、`PauseChanged`、`ClassroomReady`。`SetPaused(bool)` 會調整時間倍率，搜刮及教室可進入暫停。
- 每次事件與例行扣值後呼叫 `Session.GetFailureEndingId()`，優先判定違規達 3、飽食歸零、精神歸零。若命中，呼叫 `CompleteClassroom(false)` 進結局。撐過第 8 節後呼叫 `CompleteClassroom(true)`。核心以 `Session.GetEndingId(cleared)` 判定，通關優先序為空包、精神低於 10、S、A、B。成功後從 `EndingId` 讀取結果。

## 用正式教室取代占位面板

1. 保留 `SampleScene` 為入口。在 `GameFlowUI.ShowState(GameState.Classroom)` 保留搜刮清場和教室 BGM，將 `ClassroomHandoffPlaceholderUI.Build(...)` 換成正式教室入口。等轉場完成再初始化，`CompleteTransit()` 仍由現有流程呼叫。
2. 若教室是獨立 Scene，可將它加入 Build Profile 的 Scene List，進入 `Classroom` 時以 Additive 載入，保留 `SampleScene` 的流程與結算 UI。載入完成後讀取當前 `GameManager.Instance.Session`，並確認狀態仍為 `Classroom`，因為 `ClassroomReady` 可能在載入完成前已送出。沿用單一 EventSystem 與 AudioListener。進結局、回主選單或重開時卸載教室。
3. 正式教室將實際撐過的節數交給結算 UI。目前 `EndingUI` 的節數由 `GameFlowUI` 的占位模擬填入，核心 session 沒有這個欄位。用 `SampleScene` 按 Play，從搜刮提早出門及超時各測一次，核對交接背包、空包旗標和結局。

## 教室音效呼叫

現行交接已播放教室 BGM。正式教室可沿用這四個 key，直接使用 `AudioManager`。

```csharp
AudioManager.Instance.PlayBgm(AudioKeys.Classroom);      // bgm_classroom，進教室
AudioManager.Instance.PlaySfx(AudioKeys.Chalk);          // sfx_chalk，黑板顯示節次與課名
AudioManager.Instance.PlaySfx(AudioKeys.SchoolBell);     // sfx_school_bell，上下課或放學
AudioManager.Instance.PlaySfx(AudioKeys.Stamp);          // sfx_stamp，違規蓋章
```

## 待對齊的規格

| 項目 | 待確認事項 |
| --- | --- |
| 背包 | 程式和搜刮 HUD 用 12 格，教室圖標 10 格。確認教室顯示與容量 |
| 提神飲料／咖啡 | 道具表下課使用精神 +30，30% 機率下一節尿急精神 −5，E02／E20 則稱咖啡並列精神 +25。確認事件飲用是否也設尿急、扣值時點與失敗檢查 |
| 玄關鞋櫃 | 現版已做成容器。格局文件因虛線玄關和實線鞋櫃重疊，互動歸屬仍待確認 |
| E01 查學生證 | 教室圖寫老師，事件寫教官。統一畫面文案 |
| 寒流與 E13 | 雨天必出 E13、晴天排除 E13、寒流必出 E07。寒流能否同時抽 E13 待確認 |
| E10 零電量 | 一般手機選項需至少 1 格，E10 先歸零且借線可回充。確認借線對一般門檻的例外及回充上限 |
| F3／E08 | 確認補作業後是否跳過 E18 選項、E18 先出現如何處理，以及 E08 的適用選項、免扣範圍與旗標消耗時機 |

規則細節與其他待確認項目見 [搜刮與共用規則](GDD_scavenging_rules.md)。

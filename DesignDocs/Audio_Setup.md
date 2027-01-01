# 音檔接線

1. 在 Unity 專案建立 `Assets/Resources/Audio/BGM/` 與 `Assets/Resources/Audio/SFX/`。
2. 把音檔放進對應資料夾，檔名用下表的 key 加副檔名，例如 `BGM/bgm_menu.mp3` 和 `SFX/sfx_click.mp3`。保留小寫和底線，每個 key 放一個檔案。專案統一交付 `.mp3`。Unity 也能匯入 `.wav`、`.ogg`、`.aif`／`.aiff`、`.flac` 為 AudioClip，程式以省略副檔名的路徑載入。 [Unity 音檔格式手冊](https://docs.unity.com/en-us/engine/6000.0/manual/audio/files/compatibility)
3. 等 Unity 匯入後開 `SampleScene` 按 Play。直接把檔案放進 `Resources` 即可，無須拖進 Inspector 或手動掛元件。`AudioManager` 會建立 BGM 與 SFX 兩個 AudioSource，並透過 PlayerPrefs 保留兩條音量滑桿的設定。要快速驗證，可先放主選單音樂和按鈕音效，確認 Unity Game 視窗的 Mute Audio 已關閉，兩條音量滑桿高於零。缺檔會靜默略過。

音量以 0–1 儲存。BGM 使用 PlayerPrefs 的 `CatchUp.BgmVolume`，SFX 使用 `CatchUp.SfxVolume`，兩者預設皆為 1。

## BGM

| Key | 播放時機 | 循環 |
| --- | --- | --- |
| `bgm_menu` | 主選單與今日情報 | 是 |
| `bgm_scavenge` | 60 秒搜刮 | 是 |
| `bgm_classroom` | 轉場後的教室交接，供正式教室沿用 | 是 |
| `bgm_victory` | S、A、B 與隱藏通關結局 | 否 |
| `bgm_gameover` | 違規、飽食或精神觸發失敗的結局 | 否 |

## SFX

每個 SFX 都是單次播放。

| Key | 播放時機 |
| --- | --- |
| `sfx_alarm` | 進主選單時響一次，搭配 07:30 鬧鐘 |
| `sfx_click` | 共用 UI 按鈕被點擊時 |
| `sfx_pickup` | 成功拾取，道具飛入背包時 |
| `sfx_drawer_open`／`sfx_drawer_close` | 一般容器開啟／關閉 |
| `sfx_fridge_open`／`sfx_fridge_close` | 冰箱或零食櫃開啟／關閉 |
| `sfx_heartbeat` | 倒數進入最後 10 秒時播放一次，搜刮 BGM 音高同步提高 8% |
| `sfx_door_close` | 進入黑畫面轉場時 |
| `sfx_bus` | 同一段 3 秒黑畫面開始時 |
| `sfx_school_bell` | 上課、下課或放學。正式教室待接線 |
| `sfx_chalk` | 黑板顯示節次與課名。正式教室待接線 |
| `sfx_typing` | 今日情報通知滑入。正式教室也可用於事件逐字顯示 |
| `sfx_success` | 通關結算。正式教室也可用於正向事件結果 |
| `sfx_fail` | 失敗結算。正式教室也可用於負面事件結果 |
| `sfx_stamp` | 違規蓋章。正式教室待接線 |
| `sfx_card_flip` | 開啟已解鎖卡片詳情或首次解鎖時 |

素材時機對照 [SOUND.md](SOUND.md)。

## AudioListener 檢查

`SampleScene` 的 Main Camera 已有啟用中的 AudioListener。編輯器的原型建場景工具也會隨相機建立 AudioListener。每次載入或卸載場景時，AudioManager 優先保留主相機或場上已啟用的 Listener，停用同時啟用的多餘 Listener。若沒有可用的 Listener，AudioManager 會啟用自己的備援。

# Changelog

## Unreleased — v0.1.2

- 安全更新：Windows runtime pack 由 10.0.14 升至 10.0.16，修正 Dependency audit 回報的 10 個 High 與 1 個 Critical advisory；授權聲明與第三方清單同步更新。已發布的 v0.1.0／v0.1.1 內含 10.0.14，請改用 v0.1.2。
- 修正 Windows 上用戶端先關閉 socket（例如逾時或中途取消）時，下一次接收的 ConnectionReset 使整個模擬停止的問題。單一封包的收送錯誤不再中止模擬；送出失敗計入丟棄數；其他嚴重 socket 錯誤仍停止並顯示原因。
- 每週安全排程改為分別掃描 main 與 develop，artifact 與 CodeQL 結果不互相覆蓋；手動補跑 Release 時 CodeQL 結果歸屬該 tag。
- 互通測試工具 PySNMP 升至 7.1.35。
- 授權政策：允許清單加入 Unicode-3.0 與 ICU；THIRD-PARTY-NOTICES 說明 runtime 聲明中各附加條款是否實際隨 EXE 散布（ICU 未散布，聲明照原文保留）。

候選 CI 與安全檢查通過，使用者回報 Windows 人工驗收通過；尚未合併至 main，沒有 v0.1.2 tag／Release。

## v0.1.1

2026-11-10 發布（tag v0.1.1，GitHub Release 附 EXE、ZIP、SHA256SUMS、SOURCE_COMMIT 與授權檔）。原變更內容如下。

- 統一保存輸入、設定檔與 UDP 失敗原因，修正狀態刷新清除最新錯誤或還原舊錯誤的問題。
- 有效開始清除錯誤，失敗後可修正重試；背景清理完成前不接受新開始。
- 視窗版號改由 App 組件產生，版本集中為 0.1.1。
- 新增狀態／重試回歸及 Windows 發布 EXE 版本一致性檢查，延續安全掃描與 Release gate。

## v0.1.0

已由使用者確認發布；原功能內容如下。歷史驗收詳見 docs/verification.md。

- .NET 10 / WPF Windows x64 單設備唯讀 SNMP 模擬器，內建七個 OID 與可重載 JSON。
- 支援 v1／v2c GET、GETNEXT 與 v2c GETBULK；包含版本錯誤回應、SET 拒絕及有界回應。
- 背景載入、不可變資料快照、數字 OID 索引、uptime、啟停清理及累計統計。
- self-contained 單檔發布、內建授權聲明；獨立 PySNMP 互通與 Windows CI workflow。

功能與 CI 已有使用者驗收回報；原生元件授權對照是否完整另行記錄，不從已發布狀態推導為已完成。

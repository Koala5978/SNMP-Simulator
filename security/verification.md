# Security workflow 初次建立紀錄

日期：2026-11-06。這是開發流程驗證，不是安全認證。

| 項目 | 本次結果 |
| --- | --- |
| 報告門檻單元測試 | 9 項通過；包含 High、低嚴重度、feed 失敗、缺失 SARIF、SAST 失敗及未知 rule |
| NuGet 與 runtime | 3 個既有專案及 runtime audit-only project 查詢完成；核對清單確實包含兩個 win-x64 runtime pack 10.0.14；未報告 High／Critical 阻擋項目 |
| Python | pip wheel-only dry-run 完整解析 PySNMP 7.1.22、pyasn1 0.6.5；逐版本查 PyPI advisories，當次未報告有效 advisory |
| Workflow | YAML 結構與同 tag 的 Release needs:security 驗證通過 |
| CodeQL | 使用者確認 GitHub Windows runner 的 CSharp SAST job 為 Success；本次 SAST 通過，run／job 證據見下節 |
| 平台設定 | Secret scanning、Push protection、Private vulnerability reporting、required checks 未由 Agent 啟用；由維護者確認 |
| 授權 | 最終掃描腳本僅用 Python 標準函式庫、既有 pip／dotnet，無新增產品或掃描套件；CodeQL 為 CI 服務，依平台條款 |

重現：

```sh
python -m unittest discover -s tests/security -v
python scripts/security_scan.py sca
```

本地 SDK 位於 /workspace/.dotnet 時可使用 DOTNET_EXE 指定 dotnet 執行檔。原始報告位於 artifacts/security/sca-verified/（未納入 Git），CI 另保存對應 run 的 artifacts。資料庫會更新，之後結果可能不同，不能將本次 clean 結果永久快取作為通過條件。

CodeQL 必須取得真實 SARIF，所有高嚴重度與掃描失敗都阻擋；尚未設任何漏洞例外。低／中結果可供追蹤，不應隱藏。完整原生 DLL 來源對照、第三方授權審查與安全掃描是不同事項。

## 首次 GitHub SAST 結果

使用者提供 [CSharp SAST job 127707161961](https://github.com/Koala5978/SNMP-Simulator/actions/runs/42161238609/job/127707161961#logs)，確認其最終狀態為 Success。依目前 workflow，此 job 包含 Windows 真實編譯、CodeQL security-extended 分析與 SARIF 嚴重度門檻，因此可記錄本次 SAST 通過。

這表示已通過設定的阻擋條件，不宣稱零告警或沒有漏洞。本回報未單獨確認 Dependency audit、Protocol boundary tests 或其他 PR 必要檢查，合併前仍須檢查整體狀態。

Agent 嘗試讀取該 Actions run 與 PR 狀態時，GitHub REST／GraphQL API 仍回覆 Forbidden，未能獨立取得 head SHA／整體結論，也未代為合併。來源證據為使用者回報及所提供的 job 連結，不補造其他檢查結果。

## v0.1.2 runtime 更新（2026-12-15）

- 以本地 Microsoft .NET SDK 10.0.405（Linux x64）執行 `python scripts/security_scan.py sca`，在 10.0.14 重現 GitHub 的 11 個阻擋項，全部屬於 Microsoft.NETCore.App.Runtime.win-x64 10.0.14（10 High、1 Critical），明細見 [v0.1.2 驗證紀錄](../docs/releases/v0.1.2-verification.md)。WindowsDesktop runtime pack、專案套件與 PyPI 測試相依沒有阻擋項。
- 兩個 runtime pack 升至 10.0.16 後重跑：無 High／Critical，vulnerable 清單為空，exit 0。PyPI：PySNMP 7.1.35、pyasn1 0.6.5 無有效 advisory。
- 10.0.14 的初次紀錄保留於上文；advisory 資料庫會更新，本次 clean 結果不永久代表通過。

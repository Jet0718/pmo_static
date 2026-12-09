# PMO 專案進度狀態分析統計系統 (Aras Innovator 12 SP9) - 專案主指引 (`gemini.md`)

## 1. 專案背景與目標
本專案針對公司 BDM 系統 (`https://bco.openplm.com.tw/innovatorbw`，資料庫：`BWCS-CRM`，平台版本：**Aras Innovator 12 SP9**) 中之專案管理模組 (`Program Management`：`Project` / `WBS Element` / `Sub WBS` / `WBS Activity2` / `Activity2` / `Activity2 Assignment`)，打造獨立的**全域多專案進度分析總覽儀表板 (TOC View Dashboard)** 與單一專案下鑽分析功能。

本系統同時融合貴司 `Project` ItemType 客製化屬性（`cn_*` / `bcs_*` / `percent_compl_1~12` / `status_1~12`）、`User` 權限屬性（`team_id` / `value_score`）、`workingtime_record` 工時回報記錄與 `C:\TEST\pmomonthly` 之 RESTful API 設計理念，提供核心統計指標：
1. **自然語言 NoUI 智慧篩選與使用者團隊權限預讀控管 (`user.team_id.keyed_name` & `user.value_score`)**：
   - 完全以自然語言輸入框取代傳統下拉表單，預設保留 `project_type = 1.Standard, 2.Professional` 且 `state = Active`，並提供常用篩選條件提示標籤 (Prompt Chips)。
   - 自動預讀當前登入使用者之 `team_id/@keyed_name` 與 `value_score`：若所屬團隊為 `TPS`、`SUS`、`SHS` 或 `ICS`，自動加入 `project.team_id` 符合條件；若其 `value_score` 不等於 `V9` 且不等於 `V10`，則強制鎖定僅能查詢自身執行團隊。
2. **阻礙歸因標籤、雙軌健康度與延遲校正防數據污染機制 (`cn_stall_reason` / `OperationalHealth` / `AdjustedDelayDays`)**：
   - **阻礙歸因分類**：明確劃分停滯原因（`wait_cust_system` 等待客戶系統一併上線、`commercial_dispute` 商務爭議、`cust_hold` 客戶暫停、`cust_scope_change` 客戶需求變更、`wait_data_completed` 待結案資料整理、`pending_follow_up` 暫停-待追蹤、`pending_cancel` 暫停-待取消、`internal_bottleneck` 內部瓶頸），分離「內部團隊責任」與「外部/客戶/商務/結案收尾/暫停追蹤取消責任」。其中 `pending_follow_up` 與 `pending_cancel` 配合專案狀態（涵蓋 `pending` / `Active`）且不影響延遲統計（校正延遲天數為 `0` 且不計入總逾期任務統計）。
   - **實質完工待驗收識別 (`is_substantially_completed`)**：專案實際完成率 $\ge 85\%$ 且剩餘工作任務數 $\le 2$ 且無進行中內部技術任務時，自動識別為實質完工待收尾，抽離常規落後池。
   - **雙軌健康度分流**：區分整體排程燈號 (`HealthStatus`：綠/黃/紅) 與內部執行健康度 (`OperationalHealth`：綠/黃/紅/受阻)，外部受阻不計入團隊懲罰性紅燈。
   - **延遲天數校正**：外部受阻期間扣除停滯天數，產生真實的校正後延遲工作日 (`AdjustedDelayDays`)。
   - **NoUI 自然語言擴充**：支援「真落後 / 內部落後 / 等待客戶 / 商務爭議 / 實質完工 / 排除外部」等直覺查詢詞彙。
3. **專案整體完成率 (%)、EVM 指標 (`cn_spi` / `cn_cpi` / `cn_sv` / `cn_cv`)、健康度燈號 (綠/黃/紅燈)、工作任務狀態 (不計里程碑) 與延遲天數 (以工作日計算非日曆天，比照 `cn_Project_ScheduleUpdated` 規則只計最多任務天數不累加) 與 Aras 原生專案開啟 (`uiShowItem` Item Icon)**
4. **各階段 (Ph 1~12 里程碑燈號與 `WBS Element` 主階段) 的進度達成率與時程偏差分析**
5. **專案成員任務負荷統計與工時回報統計 (`workingtime_record` & `Activity2`)**：
   - 統計當前篩選條件下，各成員回報任務的工時統計總值，並在成員任務負荷統計中整併顯示使用者工時回報總值（附帶下鑽超連結，可開啟浮層深入檢視該員在各專案的回報總工時 `hr` 與總工天 `工時 / 8`）。

## 2. 專案目錄與領域劃分
本專案分為三大領域，各自維護獨立的領域規則與文件：
- `spec.md` / `README.md`：主專案規格書與說明文件。
- `backend/`：Aras C# Server Method 領域（負責專案資料聚合、客製化欄位整合、WBS 樹狀結構遍歷、時程偏差與成員負荷統計計算、RESTful 風格路由分發）。
  - `backend/gemini.md`：後端開發規範與 Aras Server Method 守則。
- `frontend/`：TOC Dashboard 前端 HTML5/CSS3/JS 領域（負責多專案總覽、健康度/類型/服務中心篩選、Ph 1~12 與 WBS 階段偏差圖表、成員負荷圖表、與 Aras `top.aras` / OData API 通訊）。
  - `frontend/gemini.md`：前端開發規範與 Aras 12 SP9 Client 守則。
- `aml/`：Aras AML Package 封裝領域（負責 Method、Form、TOC View 掛載與權限配置）。
- `tests/`：單元測試（C# / Node.js 雙驗證）與 E2E 瀏覽器測試腳本。

## 3. 開發與變更鐵則
1. **文件先行**：任何前後端程式碼修改前，必須先更新 `spec.md` 與 `README.md`（以及對應領域的 `gemini.md`）。
2. **規格確認**：撰寫程式碼前須與開發者確認規格理解無誤；若有不確定之處須主動詢問，切勿臆測。
3. **S.O.L.I.D 原則與中文註解**：所有程式碼皆須遵循 S.O.L.I.D 原則，並具備函式級別繁體中文註解，重要變數與物件亦須加上中文註解。
4. **測試驅動與驗證**：每個小任務完成前必須完成單元測試；前端完成後必須使用瀏覽器工具進行 E2E 測試驗證。
5. **版本控管**：第一版完成後使用 `gh` 建立 GitHub Repo 並上傳；每個任務完成後須執行 `git commit`，若功能異動較大則先建立分支，完成後詢問是否合併回主分支。

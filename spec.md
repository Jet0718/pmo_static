# BDM 系統專案進度狀態分析統計功能 — 系統規格書 (`spec.md`)

> **目標系統**：`https://bco.openplm.com.tw/innovatorbw` (資料庫：`BWCS-CRM`)  
> **平台版本**：Aras Innovator 12 SP9  
> **基準模組**：Aras Program Management (`Project` / `WBS Element` / `Sub WBS` / `WBS Activity2` / `Activity2` / `Activity2 Assignment`)  
> **參考架構**：整合 `Project` ItemType 客製化屬性 (`cn_*`, `bcs_*`, `Ph 1~12`) 與 `C:\TEST\pmomonthly` RESTful API 路由設計  
> **部署形式**：AML Package + C# Server Method (RESTful Controller) + TOC View 全域多專案總覽儀表板 (HTML5/CSS3/ES6)

---

## 1. 架構與選型 (Architecture & Technology Stack)

### 1.1 技術選型說明
- **伺服器端 (Backend)**：Aras Innovator 12 SP9 內建 **C# (.NET Framework) Server Method (`PMO_ProjectAnalytics_API`)**。
  - 採用 **RESTful Controller 路由架構**（對齊 `pmomonthly` 之 `/api/v1/dashboard/*` 端點語意），同時支援：
    1. **Aras OData RESTful API**：`POST /server/odata/method.PMO_ProjectAnalytics_API`（支援 Bearer Token / OAuth 2.0）。
    2. **Aras IOM Client API**：`top.aras.applyMethod("PMO_ProjectAnalytics_API", "<aml/>")`（在 Aras TOC 內免二次登入直接存取）。
  - **極速分層響應架構 (Fast Overview & Progressive Drill-down)**：
    首頁載入時提供極速輕量端點 `/api/v1/dashboard/team-summary`，僅檢索 Project 主檔並聚合團隊專案數，同時支援阻礙歸因 (`stall_reason`，如 `pending_follow_up`、`pending_cancel`) 與外部受阻過濾 (`filter_blocked`)，完全繞過龐大的 WBS 與 Activity2 關聯運算，將首頁渲染時間降至毫秒級；僅當顯式指定 `health_status` 或 `is_substantially_completed` 時才啟用精確計算對齊，確保上方團隊長條圖統計數量與下方展開明細之納管專案總數 100% 一致。
- **客戶端 (Frontend)**：掛載於 Aras TOC (Table of Contents `Portfolio` / `Dashboards` 類別) 的 **獨立全域多專案儀表板 (`PMO_ProgressDashboard.html`)**。
  - 採用遵循 S.O.L.I.D 原則之原生模組化 JavaScript + 響應式現代深淺雙模 UI 與原生 SVG/Canvas 互動圖表引擎（零外部網路依賴，確保內網與 iframe 嵌入 100% 穩定執行）。
  - **自然語言輸入 NoUI 智慧篩選架構**：將傳統多欄位下拉篩選區塊全面升級為 **自然語言輸入框 (NoUI Search Bar)**，保留預設篩選條件 `cn_project_type = 1.Standard, 2.Professional` 且 `state = Active`，並提供常用篩選條件提示標籤 (Prompt Chips) 與即時解析之條件膠囊 (Active Filter Pills)。
  - **當前登入使用者預讀與執行團隊權限控管 (`user.team_id.keyed_name` & `user.value_score`)**：
    - 預讀當前登入之 `User` 物件的 `team_id/@keyed_name` 與 `value_score`。
    - 若 `user.team_id.keyed_name` 為 `TPS`、`SUS`、`SHS` 或 `ICS` 者，篩選條件自動增加與 `project.team_id` (執行團隊) 相符合者。
    - 若符合上述四個執行團隊，且 `user.value_score` **不等於 `V9` 且不等於 `V10`**，則系統強制限制僅能查詢自身所屬執行團隊（禁止查詢其他執行團隊）。
  - **專案清單左側 Aras Item Icon 開啟專案畫面**：在專案清單第一欄左側提供專案 Item Icon 按鈕，點擊可呼叫 `top.aras.uiShowItem("Project", projectId)` 直接於 Aras Innovator 系統中開啟該專案 Item 表單畫面；點擊專案編號則維持下鑽至單一專案階段與成員分析視圖。
  - **專案成員工時回報統計與跨專案下鑽明細 (`workingtime_record`)**：新增對當前篩選條件下各成員回報任務之工時統計總值排行，並於專案成員任務負荷統計表中增加「使用者工時回報總值」下鑽連結，點擊可開啟浮層檢視該成員在各專案的回報總工時 (`hr`) 與總工天 (`工時 / 8`) 明細。
  - **停滯阻礙歸因、雙軌健康度分流與延遲校正防數據污染機制 (`cn_stall_reason` / `OperationalHealth` / `AdjustedDelayDays`)**：
    - 將停滯原因結構化為：等待客戶系統 (`wait_cust_system`)、商務合約爭議 (`commercial_dispute`)、客戶暫停 (`cust_hold`)、客戶規格變更 (`cust_scope_change`)、待結案資料整理 (`wait_data_completed`)、暫停-待追蹤 (`pending_follow_up`)、暫停-待取消 (`pending_cancel`)、內部瓶頸 (`internal_bottleneck`)。
    - 識別「實質完工待驗收 (`is_substantially_completed`)」專案（完成率 $\ge 85\%$ 且剩餘任務 $\le 2$），抽離常規落後池。
    - 雙軌健康度分離：保留對客戶之排程燈號 (`HealthStatus`)，並提供淨化後的內部團隊執行健康度 (`OperationalHealth`：綠/黃/紅/受阻)，外部受阻不計入團隊懲罰性紅燈。
    - 校正延遲工作日 (`AdjustedDelayDays`)：外部受阻期間扣除停滯天數，防止延遲天數無上限污染統計。
    - NoUI 自然語言支援「真落後 / 內部落後 / 等待客戶 / 商務爭議 / 實質完工 / 排除外部」詞彙解析，頂層 KPI 新增外部受阻與實質完工分流卡片。

### 1.2 架構圖
```mermaid
flowchart TB
    subgraph Client["前端展示層 (Aras 12 SP9 TOC View Dashboard)"]
        UI["PMO 全域多專案進度統計儀表板"]
        Store["DashboardStateStore (篩選狀態與快取管理)"]
        ApiClient["ArasApiClient (IOM applyMethod / OData RESTful 雙模配接器)"]
        R_Summary["PortfolioSummaryRenderer (KPI / 團隊與PM比較 / Ph1~12 專案列表)"]
        R_Stage["WbsStageChartRenderer (Ph1~12 燈號軸 / WBS 階段達成率與時程偏差圖)"]
        R_Assignee["AssigneeWorkloadRenderer (成員任務負荷堆疊圖與狀態明細表)"]

        UI --> Store
        UI --> R_Summary
        UI --> R_Stage
        UI --> R_Assignee
        Store --> ApiClient
    end

    subgraph Server["後端應用層 (Aras C# Server Method: PMO_ProjectAnalytics_API)"]
        Controller["ProjectAnalyticsController (RESTful 路由與參數驗證)"]
        HealthCalc["ProjectHealthCalculator (完成率 / EVM / 紅黃綠燈判定引擎)"]
        StageService["WbsStageAnalyzer (Ph 1~12 與 WBS 樹狀遞迴偏差計算)"]
        WorkloadService["WorkloadAggregator (Assignee 成員任務負荷統計器)"]
        Repo["ArasProjectRepository (防注入 AML / SQL 資料存取層)"]

        Controller --> HealthCalc
        Controller --> StageService
        Controller --> WorkloadService
        HealthCalc --> Repo
        StageService --> Repo
        WorkloadService --> Repo
    end

    subgraph Database["資料儲存層 (Aras SQL Server: BWCS-CRM)"]
        T_Proj[("Project\n(含 cn_*, bcs_*, Ph 1~12)")]
        T_WBS[("WBS Element & Sub WBS\n(rollup_*, spi, cpi, cn_sv)")]
        T_Act[("Activity2 & WBS Activity2\n(任務/里程碑/要徑)")]
        T_Asgn[("Activity2 Assignment & Identity\n(成員指派與工時)")]
    end

    ApiClient -- "POST /server/odata/method.PMO_ProjectAnalytics_API\n或 top.aras.applyMethod()" --> Controller
    Repo --> T_Proj
    Repo --> T_WBS
    Repo --> T_Act
    Repo --> T_Asgn
```

---

## 2. 資料模型與客製化欄位映射 (Data Model & Custom Properties)

依據貴司提供的 `Project` ItemType 定義報表與 `pmomonthly` 實戰經驗，完整欄位映射如下：

### 2.1 `Project` ItemType 標準與客製化欄位表
| 分類 | 屬性名稱 (Property Name) | 標籤 (Label) | 型別 | 系統統計與分析用途 |
| :--- | :--- | :--- | :--- | :--- |
| **識別與基本資訊** | `project_number` | 專案編號 | integer | 專案唯一業務編號 (`proj_num`，排序與關聯鍵) |
| | `name` | 名稱 | string (64) | 專案名稱 |
| | `state` | 狀態 | string (32) | 生命週期狀態 (`Active`, `closed`, `pending`) |
| | `cn_project_type` | 類型 | list | 專案類型 (`1.Standard`, `2.Professional` 等) |
| | `classification` | 專案類別 | string (512) | 類別 (`1.Standard`, `5.Product`, `2.Professional`...) |
| | `territory` | 服務中心 | list | 服務中心別 (`Service Center`) |
| | `cn_pj_mode` | 專案模式 | list | 專案執行模式 (`bcs_project_mode`) |
| | `cn_customer` | 客戶 | item (`Customer`) | 客戶名稱 (`@aras.keyed_name`) |
| | `bcs_po_no` | 訂單編號 | string (32) | 訂單編號 |
| **組織與團隊** | `owned_by_id` | 專案經理 | item (`Identity`) | 專案經理 (PM) ID 與名稱 |
| | `managed_by_id` | 專案主管 | item (`Identity`) | 專案主管 ID 與名稱 |
| | `team_id` | 執行團隊 | item (`Team`) | 負責團隊 ID 與名稱 |
| | `wbs_id` | WBS | item (`WBS Element`) | 根節點 Root WBS Element ID |
| **Ph 1 ~ Ph 12 階段** | `percent_compl_1` ~ `12` | Ph 1 ~ Ph 12 | integer | 專案主檔自帶第 1~12 階段完成百分比 (`0~100`) |
| | `status_1` ~ `status_12` | Ph 1 ~ Ph 12 | color list | 專案主檔自帶第 1~12 階段狀態色碼 (如 `#67C23A`/`#FFD800`/`#F56C6C`) |
| **進度與狀態燈號** | `rollup_percent_compl` | O/A Status | integer | 系統滾算整體完成率 (%) |
| | `bcs_rollup_percent_compl`| bcs_rollup_percent_compl | foreign | Root WBS 滾算完成率 (%) |
| | `cn_wbs_compl` | Complete | foreign | WBS 完成度 (%) |
| | `cn_plan_compl` | 計劃進度 | float | 當前應達成之計劃進度基準 (`ExpectedProgress %`) |
| | `bcs_project_status` | Status Color | color list | 系統原生專案狀態色碼 |
| | `bcs_project_status_label`| Status Label | string (32) | 系統原生專案狀態文字標籤 |
| | `bcs_project_compl_cate` | 進度區間 | string (20) | 完成進度區間分類 |
| **排程、基準與延遲** | `date_start_sched` / `date_due_sched` | 排程開始/完成日期 | date | 當前排程起訖日 |
| | `date_start_target` / `date_due_target` | 目標起始/完成時間 | date | 目標基準起訖日 |
| | `date_start_act` / `date_due_act` | 實際開始 / Act Finish | date | 實際起訖日 |
| | `cn_init_plan_start` | 原訂計畫啟始日 | date | 原始 Baseline 啟始日 |
| | `cn_init_plan_finish` | 原訂上線驗收日 | date | 原始 Baseline 上線驗收日 |
| | `cn_initial_comp` | 原訂系統驗收日 | date | 原始系統驗收日 |
| | `cn_closed_date` | 結案日 | date | 實際結案日期 |
| | `cn_delay_days` | Delay Days | integer | 專案延遲天數 |
| | `cn_pending_days` | Pending Days | integer | 專案暫停天數 |
| **阻礙歸因與雙軌健康度** | `cn_stall_reason` | 停滯阻礙原因 | list / string | 停滯分類代碼 (`none`, `wait_cust_system`, `commercial_dispute`, `cust_scope_change`, `cust_hold`, `wait_data_completed`, `pending_follow_up`, `pending_cancel`, `internal_bottleneck`) |
| | `cn_stall_type` | 歸因責任類別 | string | 責任主體維度 (`NONE`, `EXTERNAL`, `COMMERCIAL`, `INTERNAL`) |
| | `is_substantially_completed` | 實質完工標記 | boolean | 專案實質完工待收尾標記 (完成率 $\ge 85\%$ 且剩餘工作任務 $\le 2$) |
| | `operational_health` | 內部執行健康度 | string | 扣除外部受阻之團隊真實健康度 (`GREEN`, `YELLOW`, `RED`, `BLOCKED`, `SUBSTANTIAL`) |
| | `adjusted_delay_days` | 校正後延遲工作天數 | integer | 扣除外部停滯工作天數之真實團隊延遲天數 |
| **EVM 與工時指標** | `cn_pv` / `cn_ev` / `cn_ac` | PV / EV / AC | foreign | 計畫值 / 實獲值 / 實際工時成本 (來自 Root WBS) |
| | `cn_sv` / `cn_cv` | SV時程變異 / CV成本變異 | foreign | 時程變異 / 成本變異 |
| | `cn_spi` / `cn_cpi` | SPI / CPI | foreign | 進度績效指標 / 成本績效指標 |
| | `cn_exp_mandays` | 原始規劃人天 | float | 原始規劃人天 |
| | `cn_exp_mandays_c1` | 原始規劃執行工時 | float | 原始規劃執行工時 |
| | `cn_wbs_rolwrkest` | 規劃預計工時 | foreign | WBS 滾算預計總工時 (`rollup_work_est`) |
| | `bcs_total_work_time` | AC實報總工時 | float | 實報總工時 |
| | `bcs_total_workingtime_record` | 工時回報總工時 | float | `Project WorkTime` 回報總工時 |
| | `cn_remainder` | 剩餘工時 | float | 剩餘工時 |
| | `cn_bug_imp_rate` | 預算執行率 | float | 預算執行率 (%) |

### 2.2 `WBS Element`、`Activity2`、`workingtime_record` 與 `User` 關聯欄位
- **`User` (當前登入使用者權限與團隊預讀)**：
  - `id`、`login_name`、`keyed_name`
  - `team_id` (所屬執行團隊 Item `Team`，讀取 `team_id/@keyed_name`，如 `TPS`、`SUS`、`SHS`、`ICS`、`PMO`)
  - `value_score` (職等/價值評分 List，如 `V5` ~ `V10`；當所屬團隊為 `TPS`/`SUS`/`SHS`/`ICS` 且 `value_score` 非 `V9`/`V10` 時，限制僅能查詢所屬執行團隊之專案)
- **`WBS Element`**：`id`, `proj_num`, `wbs_index`, `name`, `is_top`, `classification` (`Phase`/`Milestone`/`Task`), `rollup_duration`, `rollup_status`, `rollup_percent_compl`, `rollup_date_sched_start`, `rollup_date_sched_due`, `rollup_date_start_act`, `rollup_earned_value`, `rollup_planned_value`, `rollup_work_est`, `rollup_actual_work`, `spi`, `cpi`, `cn_sv`, `cn_cv`, `owned_by_id`, `managed_by_id`, `team_id`。
  - *注意*：`WBS Element` 無 `parent_wbs_id` 屬性，父子階層由 `Sub WBS` (`source_id` -> `related_id`) 建立。
- **`Activity2`**：`id`, `proj_num`, `name`, `state`, `status`, `is_milestone`, `is_critical`, `percent_compl`, `work_est`, `actual_work`, `rollup_actual_work` (任務滾算實報工時), `date_start_sched`, `date_due_sched`, `date_start_act`, `date_due_act`, `days_remaining`, `earned_value`, `planned_value`, `spi`, `cpi`, `cn_sv`, `cn_cv`, `owned_by_id`, `managed_by_id`, `team_id`。
- **`Activity2 Assignment`**：`source_id` (`Activity2`), `related_id` (`Identity` 專案成員), `percent_load`, `work_est`, `percent_compl`。
- **`workingtime_record` (工時回報記錄，母表為 `WorkingTime` 工時卡)**：
  - `id`, `source_id` (`WorkingTime` ID), `project` (`Project` Item ID 及 `@keyed_name`), `cn_act2` (任務名稱), `work_hour` (float, 工作時數), `work_date` (date, 工作日), `owned_by_id` (`Identity` 回報成員 ID 與 `@keyed_name`), `created_by_id` (`User` 建立者)。

---

## 3. 關鍵流程與統計演算法 (Key Processes & Algorithms)

### 3.1 專案整體完成率、應有進度與健康度燈號 (`GREEN` / `YELLOW` / `RED`)
1. **整體實際完成率 (`ActualProgress`)**：
   - 優先取 `Project.rollup_percent_compl`（或 `bcs_rollup_percent_compl` / `cn_wbs_compl` / Root WBS 之 `rollup_percent_compl`）。
   - 若為空，則由專案下所有 `Activity2` 以 `work_est` 加權平均計算：
     $$\text{ActualProgress} = \frac{\sum_{i=1}^{n} (\text{percent\_compl}_i \times w_i)}{\sum_{i=1}^{n} w_i}$$
2. **應有計劃進度 (`ExpectedProgress`) 與進度落差 (`ProgressGap`)**：
   - 優先取 `Project.cn_plan_compl`（計劃進度 %）。
   - 若 `cn_plan_compl` 未填或為 0，則依當前日期 (`AsOfDate`) 與 `date_start_sched` ~ `date_due_sched` 線性插值計算應有進度百分比。
   - **進度落差**：$$\text{ProgressGap} = \text{ExpectedProgress} - \text{ActualProgress}$$
3. **健康度燈號 (`HealthStatus`：綠/黃/紅燈) 與雙軌執行健康度 (`OperationalHealth`) 判定**：
   - **工作任務狀態皆不計里程碑任務 (`is_milestone == '1'`)**：
     - 專案工作任務狀態（總數 `total_tasks`、完成數 `completed_tasks`、進行中 `in_progress_tasks`、未開始 `not_started_tasks`、逾期項數 `overdue_tasks`、要徑數 `critical_tasks`）全面排除 `is_milestone = '1'` 的里程碑任務。里程碑僅單獨記錄於 `milestone_count` / `milestone_completed_count`。
   - **專案延遲天數以工作日計算（比照 `cn_Project_ScheduleUpdated` 規則）且只記錄最大值（不累加）**：
     - **工作日計算規則**：延遲天數嚴格以「工作日 (Working Days)」計算，而非日曆天。演算法比照 Aras 原生伺服器方法 `cn_Project_ScheduleUpdated`，透過 `[innovator].[BUSINESS_CALENDAR]` 排除休假日與週末：
       $$\text{DiffWorkdays}(D_1, D_2) = \text{DATEDIFF}(DAY, D_1, D_2) - \text{Count}(\text{BUSINESS\_CALENDAR.day\_date} \in [D_1, D_2] \land \text{DAY\_NUMBER} < 0)$$
     - **扣除暫停天數**：專案延遲天數為該專案未完成非里程碑工作任務中工作日最大延遲天數扣除暫停天數：$$\text{DelayDays} = \max(\max_{act}(\text{DiffWorkdays}(act.\text{SchedDue}, \text{Today})) - \text{cn\_pending\_days}, 0)$$
     - **實例驗證**：以 BDM-CRM 系統之 `[2357] 芯北PLM系统项目` 為標準，其未完成任務計劃結束日為 `2026/09/09`，基準日為 `2026/11/23`，經扣除 26 天休假日後，延遲天數精準為 **49 天**（非日曆天 75 天）。若無逾期任務則為 0 天。
   - **原始排程健康度燈號 (`HealthStatus`)**：
     - **紅燈 (`RED` - 嚴重延遲)**：存在逾期要徑任務、逾期任務佔比 $> 20\%$、進度落差 $\text{ProgressGap} > 20\%$ 或 $\text{SPI} < 0.80$。
     - **黃燈 (`YELLOW` - 進度警示)**：逾期任務數 $> 0$、延遲天數 $> 0$、$10\% \le \text{ProgressGap} \le 20\%$、3日內有即將到期要徑任務或 $0.80 \le \text{SPI} < 0.95$。
     - **綠燈 (`GREEN` - 進度正常)**：無逾期任務、進度落差 $< 10\%$ 且 $\text{SPI} \ge 0.95$。
   - **停滯歸因與雙軌內部執行健康度 (`OperationalHealth`) 判定防數據污染演算法**：
     - **停滯歸因維度 (`StallType`)**：
       - `wait_cust_system` (等待客戶周邊系統上線)、`cust_hold` (客戶要求暫停)、`cust_scope_change` (需求變更評估)、`wait_data_completed` (待結案資料整理)、`pending_follow_up` (暫停-待追蹤)、`pending_cancel` (暫停-待取消)：歸因 `EXTERNAL`（校正延遲天數為 `0` 天；其中 `pending_follow_up` 與 `pending_cancel` 配合專案狀態不計入實質完工，且不累加至總逾期任務延遲統計）。
       - `commercial_dispute` (商務爭議/追加合約談判)：歸因 `COMMERCIAL`。
       - `internal_bottleneck` (內部資源/架構瓶頸)：歸因 `INTERNAL`。
       - 無阻礙標記：歸因 `NONE`。
     - **實質完工待收尾識別 (`is_substantially_completed`)**：
       $$\text{ActualProgress} \ge 85\% \land (\text{TotalTasks} - \text{CompletedTasks} \le 2) \land (\text{StallType} \in \{\text{EXTERNAL}, \text{COMMERCIAL}\})$$
       符合上述條件者自動標註為「實質完工待驗收」，從一般落後統計池中抽離。
     - **內部執行健康度 (`OperationalHealth`)**：
       - 若為 `is_substantially_completed`：標註為 `SUBSTANTIAL` (實質完工，不給予團隊紅燈懲罰)。
       - 若 `StallType` 為 `EXTERNAL` 或 `COMMERCIAL`：標註為 `BLOCKED` (受阻停滯，由業務/高層介入協處，不計入團隊執行紅燈)。
       - 若無外部阻礙或歸因為 `INTERNAL`：如實繼承 `HealthStatus`；前端專案標記取消顯示「團隊真落後」，內部因素 (`StallType == "INTERNAL"`) 直接顯示對應之停滯原因選項標籤（如 `內部技術/資源瓶頸`）。
     - **校正後延遲工作日 (`AdjustedDelayDays`)**：
       - 當專案處於 `EXTERNAL` 或 `COMMERCIAL` 阻礙中，延遲天數自動扣除停滯天數：$$\text{AdjustedDelayDays} = \max(\text{DelayDays} - \text{StallDays}, 0)$$

### 3.2 各階段 (`Ph 1~12` 與 `WBS Element`) 達成率與時程偏差分析
1. **專案主檔 `Ph 1 ~ Ph 12` 階段矩陣**：
   - 讀取 `percent_compl_1 ~ 12` 與 `status_1 ~ 12`，自動將色碼（如 `#00FF00`/`#FFD800`/`#FF0000` 或語意字串）標準化為 `GREEN`/`YELLOW`/`RED`/`GRAY`，供多專案總覽表與單一專案時間軸呈現。
2. **WBS 階段 (`WBS Element` & `Milestone`) 達成率與時程偏差**：
   - 針對 Root WBS 下轄之主階段 (`parent_wbs_id == root_wbs_id`) 與里程碑 (`classification == 'Milestone'` 或 `Activity2.is_milestone == 1`)：
     - 計算該階段完成率 (`rollup_percent_compl`)、EV、PV、AC、SPI、CPI、時程變異 (`cn_sv`)。
     - **階段時程偏差天數 (`ScheduleVarianceDays`)**：
       - 若階段已完成：$\text{ActualFinish} - \text{rollup\_date\_sched\_due}$。
       - 若階段未完成且已逾預計完成日：$\text{Today} - \text{rollup\_date\_sched\_due}$（正值表示延遲天數）。
       - 同時統計該階段下轄子任務之：`總數`、`已完成`、`進行中`、`未開始`、`已逾期`。

### 3.3 專案成員 (`Assignee`) 任務負荷與工時回報統計 (`workingtime_record`)
- **任務指派統計**：優先讀取 `Activity2.managed_by_id`，若為空則讀取 `Activity2 Assignment` 的指派成員 (`related_id`) 或回退讀取 `Activity2.owned_by_id`，並自動扣除里程碑任務 (`is_milestone == '1'`)。
- **工時回報統計 (`workingtime_record` 聚合)**：
  - 針對當前篩選條件下的所有專案，檢索 `workingtime_record` 中 `project` 屬於該批專案之工時回報紀錄（依 `owned_by_id` &rarr; 母表 `WorkingTime.owned_by_id` / `owner_name` &rarr; `created_by_id` 解析回報成員，並支援 `Identity` 與 `User` 雙表反查 `keyed_name`）。
  - 當某專案存在 `workingtime_record` 紀錄時，該專案下各成員之回報工時嚴格以 `workingtime_record` 實際回報人為準（防止將他人回報於任務上之 `rollup_actual_work` 重複計算給未回報工時之任務指派人）；僅當某專案無 `workingtime_record` 紀錄時，才回退由該成員於各專案 `Activity2` 任務之 `rollup_actual_work` / `actual_work` 彙總。
  - 針對每位成員統計：
    - `totalTasks` (總指派任務數)
    - `completedTasks` (已完成任務數：`state == 'Complete'` 或 `status == 'completed'` 或 `percent_compl >= 100`)
    - `inProgressTasks` (進行中任務數：`0 < percent_compl < 100` 或 `state == 'Active'`)
    - `pendingTasks` (未開始任務數：`percent_compl == 0` 且未開始)
    - `overdueTasks` (已逾期未完成任務數：`date_due_sched < Today` 且未完成)
    - `criticalTasks` (負責之要徑任務數)
    - `totalEstHours` (總預估工時 `work_est`)、`totalActualHours` (任務滾算實報工時 `rollup_actual_work` / `actual_work`)
    - `reportedWorkHours` (工時回報統計總工時 `hr`)、`reportedWorkDays` (工時回報統計總工天 `reportedWorkHours / 8.0`)
    - `projectWorkTimeBreakdowns` (該成員在當前篩選條件下各專案的工時回報明細列表：含 `projectId`、`projNum`、`projectName`、`reportedHours`、`reportedDays`、`taskCount`)
    - `completionRate` (個人任務完成率 `%`)
    - `loadLevel` (負荷等級：依進行中+未開始任務數或剩餘工時判定 `OVERLOAD` / `HIGH` / `NORMAL` / `LOW`)

### 3.4 自然語言 NoUI 篩選解析與使用者團隊權限預讀流程
1. **當前使用者權限預讀 (`UserContext`)**：
   - 讀取當前登入 `User` 的 `team_id/@keyed_name` 與 `value_score`。
   - 若 `team_id.keyed_name` 為 `TPS`、`SUS`、`SHS` 或 `ICS`：
     - 預設篩選條件自動設定 `team_id = user.team_id.keyed_name`。
     - 若 `user.value_score` **不等於 `V9` 且不等於 `V10`**，則 `is_team_restricted = true`，強制鎖定只能查詢該執行團隊，禁止跨團隊查詢。
2. **自然語言 NoUI 輸入解析 (`parseNaturalLanguageFilter`)**：
   - 預設基準條件：`state = "Active"`, `project_type = "1.Standard,2.Professional"`（若使用者屬四大團隊則自動帶入 `team_id`）。
   - 解析自然語言詞彙：
     - **狀態**：輸入含「全部狀態/所有狀態/含結案」&rarr; `ALL`；含「已結案/結案/closed」&rarr; `closed`；含「暫停/pending」&rarr; `pending`；含「進行中/啟動/active」&rarr; `Active`。
     - **專案類型**：輸入含「全部類型/所有類型」&rarr; `ALL`；或識別 `Standard/標準`、`Professional/專業`、`Upgrade/升級`、`Customize/客製`、`Product/產品`、`Technical/技術`、`Marketing/行銷`、`Training/訓練`、`Misc/其他`，未提及類型時預設保持 `1.Standard,2.Professional`。
     - **執行團隊**：識別 `TPS`、`ICS`、`PMO`、`SUS`、`SHS`、`Other/其他團隊`、`全部團隊`（若 `is_team_restricted == true`，則忽略跨團隊詞彙並維持鎖定自身團隊）。
     - **服務中心**：識別 `台北`、`新竹`、`台中`、`台南`。
     - **健康度燈號**：識別 `紅燈/嚴重延遲/危險/RED`、`黃燈/警示/注意/YELLOW`、`綠燈/正常/良好/GREEN`。
     - **停滯阻礙與數據淨化詞彙 (全新擴充)**：
       - `真落後 / 內部落後` &rarr; `health_status = RED`, `filter_blocked = exclude_external` (排除外部停滯，專注團隊內部執行問題)。
       - `等待客戶 / 等客戶系統` &rarr; `stall_reason = wait_cust_system`。
       - `商務爭議 / 合約爭議` &rarr; `stall_reason = commercial_dispute`。
       - `外部卡關 / 外部受阻` &rarr; `filter_blocked = only_external`。
       - `實質完工 / 待驗收` &rarr; `is_substantially_completed = true`。
       - `排除外部 / 排除受阻` &rarr; `filter_blocked = exclude_external`。
     - **關鍵字**：將扣除上述結構化條件詞彙後的剩餘字詞（如專案編號 `2127`、客戶名稱、PM 姓名、專案名稱）作為 `keyword` 模糊搜尋。

---

## 4. 虛擬碼 (Pseudocode)

```text
FUNCTION HandleRequest(requestItem, innovator):
    route = Sanitize(requestItem.getProperty("route", "/api/v1/dashboard/summary"))
    stateFilter = Sanitize(requestItem.getProperty("state", "Active"))
    typeFilter = Sanitize(requestItem.getProperty("project_type", "ALL"))
    teamFilter = Sanitize(requestItem.getProperty("team_id", "ALL"))
    pmFilter = Sanitize(requestItem.getProperty("pm_id", "ALL"))
    healthFilter = Sanitize(requestItem.getProperty("health_status", "ALL"))
    filterBlocked = Sanitize(requestItem.getProperty("filter_blocked", "all")) // all / exclude_external / only_external
    stallReasonFilter = Sanitize(requestItem.getProperty("stall_reason", "ALL"))
    isSubstantialFilter = Sanitize(requestItem.getProperty("is_substantially_completed", ""))
    projNum = Sanitize(requestItem.getProperty("proj_num", ""))

    SWITCH route:
        CASE "/api/v1/dashboard/team-summary":
            projects = Repo.FetchProjects(stateFilter, typeFilter, teamFilter, pmFilter, keyword)
            // 若僅有主檔欄位篩選 (含 stall_reason / filter_blocked)，維持僅讀 Project 主檔極速路徑
            // 若另指定 health_status != "ALL" 或 is_substantially_completed，則計算 ProjectSummaryDto 以確保統計與明細 100% 一致
            FOR EACH proj IN projects:
                (normReason, stallType, _) = HealthCalculator.ClassifyStallReason(proj.StallReason)
                IF filterBlocked == "exclude_external" AND (stallType == "EXTERNAL" OR stallType == "COMMERCIAL"):
                    CONTINUE
                IF filterBlocked == "only_external" AND stallType != "EXTERNAL" AND stallType != "COMMERCIAL":
                    CONTINUE
                IF stallReasonFilter != "ALL" AND normReason != stallReasonFilter:
                    CONTINUE
                IF hasComputedFilter (healthFilter != "ALL" OR isSubstantialFilter != ""):
                    dto = HealthCalculator.ComputeProjectSummary(proj, rootWbs, acts, TODAY)
                    IF isSubstantialFilter == "true" AND NOT dto.IsSubstantiallyCompleted: CONTINUE
                    IF healthFilter != "ALL" AND dto.HealthStatus != healthFilter AND dto.OperationalHealth != healthFilter: CONTINUE
                teamCounts[NormalizeTeamCode(proj.TeamName, proj.TeamId)]++
            RETURN JsonResponse({ total_projects, teams })

        CASE "/api/v1/dashboard/summary":
            projects = Repo.FetchProjects(stateFilter, typeFilter, teamFilter, pmFilter)
            rootWbsMap = Repo.FetchRootWbsByIds(projects.Select(p => p.WbsId))
            activitiesMap = Repo.FetchActivitiesByProjNums(projects.Select(p => p.ProjNum))

            summaries = []
            FOR EACH proj IN projects:
                wbs = rootWbsMap.Get(proj.WbsId)
                acts = activitiesMap.Get(proj.ProjNum)
                dto = HealthCalculator.ComputeProjectSummary(proj, wbs, acts, TODAY)
                
                // 套用停滯歸因與實質完工過濾
                IF filterBlocked == "exclude_external" AND (dto.StallType == "EXTERNAL" OR dto.StallType == "COMMERCIAL"):
                    CONTINUE
                IF filterBlocked == "only_external" AND dto.StallType != "EXTERNAL" AND dto.StallType != "COMMERCIAL":
                    CONTINUE
                IF stallReasonFilter != "ALL" AND dto.StallReason != stallReasonFilter:
                    CONTINUE
                IF isSubstantialFilter == "true" AND NOT dto.IsSubstantiallyCompleted:
                    CONTINUE
                IF healthFilter == "ALL" OR dto.HealthStatus == healthFilter OR dto.OperationalHealth == healthFilter:
                    summaries.Add(dto)

            kpi = HealthCalculator.BuildPortfolioKpi(summaries)
            teamPerf = HealthCalculator.GroupByTeam(summaries)
            pmPerf = HealthCalculator.GroupByPm(summaries)
            RETURN JsonResponse({
                summary: kpi,
                rag_status: kpi.RagDistribution,
                operational_rag: kpi.OperationalRagDistribution,
                stall_summary: kpi.StallSummary,
                substantially_completed_count: kpi.SubstantialCount,
                evm_summary: kpi.EvmSummary,
                team_performance: teamPerf,
                pm_performance: pmPerf,
                projects: summaries
            })

        CASE "/api/v1/dashboard/project":
            proj = Repo.FetchProjectByNumber(projNum)
            wbsTree = Repo.FetchWbsHierarchy(proj.WbsId, proj.ProjNum)
            acts = Repo.FetchActivitiesWithAssignments(proj.ProjNum, wbsTree.AllIds)
            projSummary = HealthCalculator.ComputeProjectSummary(proj, wbsTree.Root, acts, TODAY)
            phases1To12 = StageAnalyzer.ExtractPhases1To12(proj)
            wbsStages = StageAnalyzer.AnalyzeWbsStages(wbsTree, acts, TODAY)
            milestones = StageAnalyzer.ExtractMilestones(wbsTree, acts, TODAY)
            assignees = WorkloadAggregator.Aggregate(acts, TODAY)

            RETURN JsonResponse({
                project: projSummary,
                phases_1_12: phases1To12,
                wbs_stages: wbsStages,
                milestones: milestones,
                assignees: assignees
            })

        CASE "/api/v1/dashboard/wbs":
            proj = Repo.FetchProjectByNumber(projNum)
            wbsTree = Repo.FetchWbsHierarchy(proj.WbsId, proj.ProjNum)
            acts = Repo.FetchActivitiesWithAssignments(proj.ProjNum, wbsTree.AllIds)
            treeDto = StageAnalyzer.BuildFullWbsTreeAnalytics(wbsTree, acts, TODAY)
            RETURN JsonResponse(treeDto)

        CASE "/api/v1/dashboard/assignees":
            acts = Repo.FetchActivitiesForWorkload(projNum, stateFilter, teamFilter)
            assignees = WorkloadAggregator.Aggregate(acts, TODAY)
            RETURN JsonResponse({ assignees: assignees })
```

---

## 5. 系統脈絡圖 (System Context Diagram)

```mermaid
flowchart LR
    PMO["PMO 管理層 / 部門總監"]
    PM["專案經理 (owned_by_id)"]
    Assignee["專案成員 (Activity2 Assignee)"]

    subgraph BDM["BDM 系統 (https://bco.openplm.com.tw/innovatorbw - Aras 12 SP9)"]
        Dashboard["PMO 專案進度狀態分析統計系統\n(TOC View Dashboard + C# RESTful Method)"]
        ArasPM["Program Management 核心與客製模組\n(Project cn_*/bcs_* / WBS Element / Activity2)"]
    end

    PMO -- "檢視全公司專案紅黃綠燈、團隊/PM SPI&CPI 與風險矩陣" --> Dashboard
    PM -- "檢視單一專案 Ph1~12、WBS 階段時程偏差與成員負荷" --> Dashboard
    Assignee -- "於 BDM 更新 Activity2 完成率與工時回報" --> ArasPM
    Dashboard -- "即時讀取 Project 客製欄位、Sub WBS 與 Activity2" --> ArasPM
```

---

## 6. 模組關係圖 (Module Relationship Diagram)

```mermaid
graph TD
    subgraph Frontend["前端模組 (frontend/)"]
        App["dashboardApp.js (主控制器與路由切換)"]
        Api["arasApiClient.js (Aras IOM / OData / Mock 配接器)"]
        Store["dashboardStore.js (篩選條件與回應快取)"]
        ViewSum["portfolioView.js (全域總覽 KPI、團隊/PM圖表、Ph1~12列表)"]
        ViewPrj["projectDetailView.js (單一專案 Ph1~12、WBS 階段偏差與里程碑)"]
        ViewAsg["assigneeWorkloadView.js (成員任務負荷堆疊圖與統計表)"]
        Charts["svgChartEngine.js (純 SVG/Canvas 圖表引擎：Bar/Pie/Gauge/Gantt)"]
    end

    subgraph Backend["後端模組 (backend/PMO_ProjectAnalytics_API.cs)"]
        Ctrl["ProjectAnalyticsController (RESTful 路由分發)"]
        Health["ProjectHealthCalculator (紅黃綠燈、EVM、完成率計算)"]
        Stage["WbsStageAnalyzer (Ph1~12 解析、Sub WBS 樹狀與時程偏差計算)"]
        Work["WorkloadAggregator (成員負荷與任務狀態彙總)"]
        Repo["ArasProjectRepository (AML/SQL 查詢與防注入轉義)"]
    end

    App --> Store
    App --> ViewSum
    App --> ViewPrj
    App --> ViewAsg
    ViewSum --> Charts
    ViewPrj --> Charts
    ViewAsg --> Charts
    Store --> Api
    Api ==> Ctrl
    Ctrl --> Health
    Ctrl --> Stage
    Ctrl --> Work
    Health --> Repo
    Stage --> Repo
    Work --> Repo
```

---

## 7. 序列圖 (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as PMO / 專案主管 / PM
    participant TOC as Aras 12 SP9 TOC Dashboard
    participant Method as C# Method (PMO_ProjectAnalytics_API)
    participant DB as Aras SQL Server (BWCS-CRM)

    User->>TOC: 開啟 TOC「PMO 專案進度分析儀表板」
    Note over TOC,DB: 【極速首頁 Fast Overview】僅查詢 Project 主檔，完全不讀取 WBS 與 Activity2
    TOC->>Method: 呼叫 route="/api/v1/dashboard/team-summary" (state="Active", project_type="1.Standard,2.Professional")
    Method->>DB: 快速統計各執行團隊 (team_id: TPS, ICS, PMO, SUS, SHS, Other) 啟動中專案數量
    DB-->>Method: 回傳團隊專案計數結果
    Method-->>TOC: 回傳 team-summary JSON (teams, total_active_projects)
    TOC-->>User: 極速渲染「各執行團隊 Active 專案數量長條統計圖」與首頁概況

    User->>TOC: 點擊統計圖上的團隊色塊 (例如 TPS 色塊)
    Note over TOC,DB: 【漸進式展開 Progressive Drill-down】針對選定團隊展開詳細分析
    TOC->>Method: 呼叫 route="/api/v1/dashboard/summary" (team_id="TPS", state="Active", project_type="1.Standard,2.Professional")
    Method->>DB: 查詢該團隊之 Project (含 cn_*, bcs_*, Ph1~12) 及對應 WBS / Activity2
    DB-->>Method: 回傳資料集
    Method->>Method: 計算各專案完成率、cn_plan_compl 落差、SPI/CPI 與紅黃綠燈
    Method-->>TOC: 回傳 summary JSON (rag_status, team_performance, projects)
    TOC-->>User: 向下展開該團隊健康度分佈與多專案總覽表 (第一欄專案編號具備下鑽連結)

    User->>TOC: 點擊總覽表第一欄專案編號 (如 proj_num=2127) 下鑽分析
    TOC->>Method: 呼叫 route="/api/v1/dashboard/project" (proj_num="2127")
    Method->>DB: 查詢 Sub WBS 關聯樹、WBS Element、Activity2 與 Assignment
    DB-->>Method: 回傳階段、里程碑與任務指派明細
    Method->>Method: WbsStageAnalyzer 計算各階段達成率與時程偏差天數
    Method->>Method: WorkloadAggregator 統計每位成員任務狀態與工時負荷
    Method-->>TOC: 回傳 JSON (project, phases_1_12, wbs_stages, milestones, assignees)
    TOC-->>User: 切換至第二頁籤渲染 Ph1~12 燈號軸、WBS 階段偏差圖、成員任務負荷圖
```

---

## 8. ER 圖 (Entity-Relationship Diagram)

```mermaid
erDiagram
    PROJECT ||--o| WBS_ELEMENT : "wbs_id (Root WBS)"
    PROJECT }o--|| IDENTITY : "owned_by_id (PM) / managed_by_id"
    PROJECT }o--|| TEAM : "team_id (執行團隊)"
    PROJECT }o--|| CUSTOMER : "cn_customer (客戶)"
    WBS_ELEMENT ||--o{ SUB_WBS : "source_id (父階 WBS)"
    WBS_ELEMENT ||--|| SUB_WBS : "related_id (子階 WBS)"
    WBS_ELEMENT ||--o{ WBS_ACTIVITY2 : "source_id (所屬階段)"
    ACTIVITY2 ||--|| WBS_ACTIVITY2 : "related_id (工作項目)"
    ACTIVITY2 ||--o{ ACTIVITY2_ASSIGNMENT : "source_id (指派關係)"
    IDENTITY ||--o{ ACTIVITY2_ASSIGNMENT : "related_id (負責成員 Assignee)"

    PROJECT {
        string id PK "32碼 GUID"
        int project_number UK "專案編號 (proj_num)"
        string name "專案名稱"
        string state "狀態 (Active/closed/pending)"
        string cn_project_type "類型 (1.Standard/2.Professional)"
        string territory "服務中心"
        string owned_by_id FK "專案經理 (Identity)"
        string team_id FK "執行團隊 (Team)"
        string wbs_id FK "Root WBS Element ID"
        int rollup_percent_compl "O/A Status 整體完成率"
        float cn_plan_compl "計劃進度 (%)"
        int cn_delay_days "延遲天數"
        int cn_pending_days "暫停天數"
        string cn_stall_reason "停滯原因 (wait_cust_system/commercial_dispute...)"
        string cn_stall_type "責任歸因 (EXTERNAL/COMMERCIAL/INTERNAL)"
        boolean is_substantially_completed "實質完工待驗收 (>=85%且剩餘任務<=2)"
        string operational_health "內部執行健康度 (GREEN/YELLOW/RED/BLOCKED/SUBSTANTIAL)"
        int adjusted_delay_days "校正後延遲工作日"
        float cn_spi "SPI 進度績效 (foreign)"
        float cn_cpi "CPI 成本績效 (foreign)"
        float cn_sv "SV 時程變異 (foreign)"
        float cn_cv "CV 成本變異 (foreign)"
        float bcs_total_workingtime_record "工時回報總工時 (AC)"
        int percent_compl_1_to_12 "Ph 1 ~ Ph 12 完成率"
        string status_1_to_12 "Ph 1 ~ Ph 12 狀態色碼"
    }

    WBS_ELEMENT {
        string id PK "32碼 GUID"
        int proj_num "所屬專案編號"
        string wbs_index "WBS 編碼"
        string name "階段名稱"
        boolean is_top "是否為 Root WBS"
        string classification "分類 (Phase/Milestone/Task)"
        int rollup_percent_compl "階段滾算完成率"
        datetime rollup_date_sched_start "預計開始日"
        datetime rollup_date_sched_due "預計完成日"
        int rollup_earned_value "EV 實獲值"
        int rollup_planned_value "PV 計畫值"
        float rollup_actual_work "AC 實際工時"
        float spi "階段 SPI"
        float cpi "階段 CPI"
    }

    ACTIVITY2 {
        string id PK "32碼 GUID"
        int proj_num "所屬專案編號"
        string name "任務名稱"
        string state "生命週期狀態"
        string status "執行狀態 (completed/in_progress/not_started)"
        boolean is_milestone "是否為里程碑"
        boolean is_critical "是否為要徑任務"
        float percent_compl "完成百分比 (0~100)"
        datetime date_start_sched "排程開始日"
        datetime date_due_sched "排程完成日"
        datetime date_due_act "實際完成日"
        int days_remaining "剩餘天數"
        float work_est "預估工時"
        float actual_work "實際工時"
        string owned_by_id FK "任務負責人 (Identity)"
    }

    ACTIVITY2_ASSIGNMENT {
        string id PK "32碼 GUID"
        string source_id FK "Activity2 ID"
        string related_id FK "Identity ID (Assignee)"
        int percent_load "負荷比例 (%)"
        float work_est "分攤預估工時"
        int percent_compl "個人回報完成率 (%)"
    }
```

---

## 9. 流程圖：專案與階段健康度綜合判定 (Flowchart)

```mermaid
flowchart TD
    Start(["開始計算專案進度與健康度"]) --> ExtractProj["讀取 Project 主檔屬性:\nrollup_percent_compl, cn_plan_compl,\ncn_delay_days, cn_spi, cn_cpi, Ph 1~12"]
    ExtractProj --> ExtractWbsAct["讀取 Root WBS 與 Activity2 列表:\n計算 TotalTasks, Completed, InProgress, NotStarted, Overdue, CriticalOverdue"]
    ExtractWbsAct --> CalcActual["決定實際完成率 Actual%:\n優先取 rollup_percent_compl，若無則取 Activity2 加權平均"]
    CalcActual --> CalcExpected["決定應有進度 Expected%:\n優先取 cn_plan_compl，若無則依 date_start_sched ~ date_due_sched 計算\n進度落差 Gap = Expected% - Actual%"]

    CalcExpected --> CheckRed{"是否符合紅燈 (RED) 條件?\n1. CriticalOverdue > 0\n2. Overdue / Total > 20%\n3. Gap > 20%\n4. (SPI > 0 且 SPI < 0.80)"}
    CheckRed -- "是" --> LightRed["HealthStatus = RED (原始排程紅燈)"]
    CheckRed -- "否" --> CheckYellow{"是否符合黃燈 (YELLOW) 條件?\n1. Overdue > 0\n2. 10% <= Gap <= 20%\n3. 3日內有未完成要徑任務\n4. (0.80 <= SPI < 0.95)"}
    CheckYellow -- "是" --> LightYellow["HealthStatus = YELLOW (原始排程黃燈)"]
    CheckYellow -- "否" --> LightGreen["HealthStatus = GREEN (原始排程綠燈)"]

    LightRed --> CheckDual{"判定雙軌責任歸因\n(Stall Attribution)"}
    LightYellow --> CheckDual
    LightGreen --> CheckDual

    CheckDual -- "實質完工 (Actual>=85%且未完成任務<=2)" --> DualSub["OperationalHealth = SUBSTANTIAL\n(實質完工待收尾，抽離落後池)"]
    CheckDual -- "外部/商務停滯 (StallType: EXTERNAL/COMMERCIAL)" --> DualBlocked["OperationalHealth = BLOCKED\n(外部受阻待協商，扣除停滯天數)"]
    CheckDual -- "無外部受阻或內部原因 (INTERNAL/NONE)" --> DualInternal["OperationalHealth = 繼承 HealthStatus\n(真實團隊執行戰況)"]

    DualSub --> Output(["輸出完整 ProjectSummaryDto\n(含雙軌健康度與校正延遲天數)"])
    DualBlocked --> Output
    DualInternal --> Output
```

---

## 10. 狀態圖：專案與任務統計狀態歸類 (State Diagram)

```mermaid
stateDiagram-v2
    [*] --> Active_Progressing : 專案啟動 (Active)

    state "正常推進 (Progressing)" as Active_Progressing {
        [*] --> Internal_Normal : 排程正常 (GREEN)
        Internal_Normal --> Internal_Lagging : 內部技術/工時延誤 (RED / YELLOW)
        Internal_Lagging --> Internal_Normal : 趕工復原
    }

    Active_Progressing --> Substantially_Completed : 實際完成度 >= 85% 且核心交付完成
    Active_Progressing --> Externally_Blocked : 遇到客戶周邊系統未上線 (wait_cust_system)
    Active_Progressing --> Commercial_Dispute : 遇到驗收款/合約追加款爭議 (commercial_dispute)
    Active_Progressing --> Customer_Hold : 客戶要求暫停 (cust_hold)

    Externally_Blocked --> Active_Progressing : 客戶系統就緒，重啟執行
    Commercial_Dispute --> Active_Progressing : 商務爭議化解，重啟執行
    Customer_Hold --> Active_Progressing : 客戶解凍專案

    Substantially_Completed --> Closed : 最終正式驗收完成 (closed)
    Externally_Blocked --> Closed : 專案協商終止或補簽結案
```

---

## 11. 後端關鍵類別圖與 RESTful API 規劃 (Class Diagram & RESTful Controller)

### 11.1 後端關鍵類別圖 (S.O.L.I.D 設計)
```mermaid
classDiagram
    class ProjectAnalyticsController {
        -IProjectRepository _repo
        -IProjectHealthCalculator _healthCalc
        -IWbsStageAnalyzer _stageAnalyzer
        -IWorkloadAggregator _workloadAggregator
        +Execute(Item requestItem, Innovator inn) Item
        +GetDashboardSummary(SummaryQuery query) string
        +GetTeamAnalysis(string teamId, SummaryQuery query) string
        +GetPmAnalysis(string pmId, SummaryQuery query) string
        +GetProjectAnalysis(int projNum) string
        +GetWbsAnalysis(int projNum) string
        +GetAssigneeWorkload(int projNum, string teamId) string
    }

    class IProjectRepository {
        <<interface>>
        +QueryProjects(SummaryQuery query) List~ProjectRecord~
        +QueryProjectByNumber(int projNum) ProjectRecord
        +QueryWbsElements(List~int~ projNums, List~string~ rootWbsIds) List~WbsRecord~
        +QueryActivities(List~int~ projNums) List~ActivityRecord~
    }

    class ArasProjectRepository {
        -Innovator _inn
        +QueryProjects(SummaryQuery query) List~ProjectRecord~
        +QueryProjectByNumber(int projNum) ProjectRecord
        +QueryWbsElements(List~int~ projNums, List~string~ rootWbsIds) List~WbsRecord~
        +QueryActivities(List~int~ projNums) List~ActivityRecord~
        +EscapeSql(string raw) string
    }

    class IProjectHealthCalculator {
        <<interface>>
        +ComputeProjectSummary(ProjectRecord proj, WbsRecord rootWbs, List~ActivityRecord~ acts, DateTime today) ProjectSummaryDto
        +ComputePortfolioSummary(List~ProjectSummaryDto~ projects) PortfolioDashboardDto
    }

    class ProjectHealthCalculator {
        +ComputeProjectSummary(ProjectRecord proj, WbsRecord rootWbs, List~ActivityRecord~ acts, DateTime today) ProjectSummaryDto
        +ComputePortfolioSummary(List~ProjectSummaryDto~ projects) PortfolioDashboardDto
        +EvaluateHealthLight(int totalTasks, int overdueTasks, int criticalOverdue, double progressGap, double spi) string
    }

    class IWbsStageAnalyzer {
        <<interface>>
        +ExtractPhases1To12(ProjectRecord proj) List~PhaseIndicatorDto~
        +AnalyzeStages(string rootWbsId, List~WbsRecord~ wbsList, List~ActivityRecord~ acts, DateTime today) List~WbsStageDto~
        +BuildWbsTree(string rootWbsId, List~WbsRecord~ wbsList, List~ActivityRecord~ acts, DateTime today) List~WbsTreeNodeDto~
    }

    class WbsStageAnalyzer {
        +ExtractPhases1To12(ProjectRecord proj) List~PhaseIndicatorDto~
        +AnalyzeStages(string rootWbsId, List~WbsRecord~ wbsList, List~ActivityRecord~ acts, DateTime today) List~WbsStageDto~
        +BuildWbsTree(string rootWbsId, List~WbsRecord~ wbsList, List~ActivityRecord~ acts, DateTime today) List~WbsTreeNodeDto~
    }

    class IWorkloadAggregator {
        <<interface>>
        +AggregateByAssignee(List~ActivityRecord~ acts, DateTime today) List~AssigneeWorkloadDto~
    }

    class WorkloadAggregator {
        +AggregateByAssignee(List~ActivityRecord~ acts, DateTime today) List~AssigneeWorkloadDto~
    }

    ProjectAnalyticsController --> IProjectRepository
    ProjectAnalyticsController --> IProjectHealthCalculator
    ProjectAnalyticsController --> IWbsStageAnalyzer
    ProjectAnalyticsController --> IWorkloadAggregator
    ArasProjectRepository ..|> IProjectRepository
    ProjectHealthCalculator ..|> IProjectHealthCalculator
    WbsStageAnalyzer ..|> IWbsStageAnalyzer
    WorkloadAggregator ..|> IWorkloadAggregator
```

### 11.2 RESTful API 路由規範 (對齊 `C:\TEST\pmomonthly`)
所有路由透過 `route` 參數分發（相容 FastAPI RESTful 路徑與 Aras Method `POST /server/odata/method.PMO_ProjectAnalytics_API`）：

| RESTful 路徑 (`route`) | 對應 Action 別名 | 查詢參數 | 回應內容摘要 |
| :--- | :--- | :--- | :--- |
| `GET /api/v1/dashboard/user-context` | `GET_USER_CONTEXT` | 無（自動讀取 `inn.getUserID()`） | 回傳當前登入使用者之 `user_id`、`login_name`、`user_name`、`team_code` (`user.team_id.keyed_name`)、`value_score`、`default_team_filter`、`is_team_restricted` (是否限制跨團隊查詢) |
| `GET /api/v1/dashboard/team-summary` | `GET_TEAM_SUMMARY` | `state` (預設 `Active`), `project_type` (預設 `1.Standard,2.Professional`), `territory`, `team_id`, `keyword`, `filter_blocked` | **首頁極速統計**：套用使用者團隊權限控管後，僅查詢 Project 主檔並依 `team_id/@keyed_name` 分組彙整各執行團隊專案數，一併回傳 `user_context` 與外部受阻統計 |
| `GET /api/v1/dashboard/summary` | `GET_PORTFOLIO_SUMMARY` | `state`, `project_type`, `territory`, `team_id`, `pm_id`, `health_status`, `keyword`, `filter_blocked` (`all`/`exclude_external`/`only_external`), `stall_reason`, `is_substantially_completed` | 套用使用者團隊權限控管後之多專案 KPI 彙總、原始排程紅黃綠燈 (`rag_status`)、**團隊執行健康度 (`operational_rag`)**、**外部停滯統計 (`stall_summary`)**、**實質完工數 (`substantially_completed_count`)**、EVM、`team_performance`、`pm_performance`、含阻礙原因膠囊與校正延遲天數之專案清單 |
| `GET /api/v1/dashboard/team/{team_id}` | `GET_TEAM_ANALYSIS` | `team_id`, `state` | 指定執行團隊 (`team_id`) 之專案進度、RAG 燈號分佈、PM 績效與風險專案明細 |
| `GET /api/v1/dashboard/pm/{pm_id}` | `GET_PM_ANALYSIS` | `pm_id`, `state` | 指定專案經理 (`owned_by_id`) 負責之所有專案完成率、時程偏差、EVM 與狀態統計 |
| `GET /api/v1/dashboard/project/{proj_num}` | `GET_PROJECT_DETAIL` | `proj_num` (專案編號或 ID) | 單一專案深度分析：基本與客製屬性、**雙軌健康度 (`operational_health`) 與停滯歸因標籤 (`stall_reason_label`)**、校正後延遲工作日、`Ph 1~12` 階段燈號、主階段 `WBS Element` 達成率與時程偏差天數、該專案成員任務負荷與工時回報統計 |
| `GET /api/v1/dashboard/wbs/{proj_num}` | `GET_WBS_ANALYSIS` | `proj_num` | 單一專案完整 `WBS Element` 遞迴樹狀結構 (`wbs_tree`)、各層級完成度、SPI/CPI、時程偏差與下轄任務狀態 |
| `GET /api/v1/dashboard/assignees` | `GET_ASSIGNEE_WORKLOAD` | `proj_num` (選填), `team_id` (選填), `state`, `project_type`, `territory`, `health_status`, `keyword` | 當前篩選條件下之成員 (`Activity2.managed_by_id` & `workingtime_record`) 任務負荷與**工時回報統計排行榜**：含總任務、各狀態任務數、預估工時、**工時回報總值 (`reported_work_hours` / `reported_work_days`)** 以及**該成員在各專案的工時回報明細 (`project_worktime_breakdowns`)** |
| `GET /api/v1/health` | `HEALTH_CHECK` | 無 | 系統健康檢查與版本資訊 |

---

## 12. Aras AML Package 封裝規範與部署架構 (Package Architecture & Deployment)

### 12.1 Aras Package 目錄結構規範
Aras Innovator 官方匯入工具 **`PackageImportExportUtilities`**（包含 `Import.exe` / `ConsoleUpgrade.exe`）採用標準目錄階層模型：
1. **清單檔 (`imports.mf`)**：
   定義包裹名稱與 AML 檔案所在目錄路徑：
   ```xml
   <imports>
     <package name="com.bdm.pmo.analytics" path="PMO_Analytics\Import" />
   </imports>
   ```
2. **ItemType 子目錄分割結構**：
   `Import.exe` 的 `LoadPackageDom` 核心引擎會執行 `Directory.GetDirectories(solutionPath)`。因此，匯入路徑下**嚴禁將 AML 檔案平鋪放置於根目錄**，必須依照欲建立/更新的 ItemType 類型劃分子資料夾：
   - `PMO_Analytics\Import\Method\PMO_ProjectAnalytics_API.xml`：封裝 C# RESTful Server Method。
   - `PMO_Analytics\Import\ItemType\PMO_Progress_Analytics.xml`：封裝全域多專案儀表板入口 ItemType 及其 TOC 關聯 (`TOC Access`、`TOC View`、`Allowed Permission`、`Can Add`)。

### 12.2 AML 動作屬性 (`action="add"` / `action="edit"`) 與 Merge 機制
- **標準動作宣告**：匯入 XML 根項目的 action 宣告需遵循以下原則：
  - 當建立全新物件時，使用 `action="add"`。
  - 當目標資料庫已存在該實體（如已透過 Web Client 或前次建立完成）時，根節點及其關聯子項目應指定為 `action="edit"`。
- **build.xsl 相依性排序機制**：
  Aras 工具在載入各子目錄的 AML 項目後，會透過內建 `build.xsl` 依據平台核心依賴順序重新排序。`build.xsl` 同時具備對 `AML/Item[@type='...'][@action='add']` 與 `AML/Item[@type='...'][@action='edit']` 的解析能力，會將 Method 與 ItemType 依照相依關係完整保留輸出。
- **避免重複建立引發之 CUI 衝突**：
  在 Aras 12 中，對已存在的 ItemType 執行 `action="add"` 會嘗試重新生成關聯之 `PresentationConfiguration`，進而觸發 SQL Primary Key 重複約束例外。將已就緒的 ItemType 宣告為 `action="edit"` 可直接執行就地安全屬性覆寫，並順利由 `Import.exe` 完成 PackageDefinition 的綁定與註冊。

### 12.3 TOC View 掛載機制與權限配置
`PMO_Progress_Analytics` ItemType 的目的為在 Aras Web Client 的左側目錄樹 (TOC) 中掛載進入點：
- **分類位置**：`Portfolio`。
- **檢視頁面**：`<start_page>../customer/pmo_static/index.html</start_page>`。
- **CUI 外觀配置顯式關聯 (`ITPresentationConfiguration`)**：
  在 Aras 12 SP9 CUI 機制中，若 ItemType 建立時未提供 `ITPresentationConfiguration` 關聯，Aras 核心事件會嘗試自動新增專屬之 `PresentationConfiguration`，此時常因系統預設範本或殘留孤立主鍵而引發 `PresentationConfiguration already exists. Violation of PRIMARY KEY constraint` 例外。本專案 AML 於建立時顯式關聯至目標資料庫既有之 `Global` Presentation Configuration，主動阻斷核心重複生成行為，確保 `action="add"` 匯入平順完成。
- **權限配置**：
  - `Allowed Permission`：關聯至目標資料庫 `Default Access` Permission（於 `BWCS-CRM` 中之標準 GUID 為 `9122CD065CF04141B8EFE263FC80BEA4`）。
  - `Can Add`：關聯至 `Administrators` Identity（GUID: `2618D6F5A90949BAA7E920D1B04C7EE1`）。
  - `TOC Access` / `TOC View`：授予 `World` Identity（GUID: `A73B655731924CD0B027E4F4D5FCC0A9`）。
- **依賴解析防護**：
  在 Aras 12 中，ItemType 建立時必須具備合法的 `Allowed Permission` 實體 ID，若參照不存在的 Permission ID，`Import.exe` 會將其標記為未解析參照 (Unresolved Reference) 並剝離該關聯，致使 Aras 核心 CUI `PresentationConfiguration` 自動生成邏輯因缺少預設權限而引發 SQL Primary Key 衝突例外。
- **運行模式**：使用者點擊 TOC 項目時，Aras Client 會在主工作區 iframe 內載入該 HTML5 儀表板，儀表板透過 `top.aras.applyMethod` 直接與後端 `PMO_ProjectAnalytics_API` 進行通訊。

### 12.4 前端靜態資源部署與 HTML 實體防重覆轉義規範
1. **靜態檔案伺服器位置**：
   - TOC View 載入之 `<start_page>../customer/pmo_static/index.html</start_page>` 對應於 Aras Innovator 伺服器之實體路徑：
     `...\Innovator\Client\customer\pmo_static\`
   - 前端發行新版本（包含停滯阻礙標籤、雙軌健康度視覺化等功能）時，除更新資料庫中的 Server Method (`PMO_ProjectAnalytics_API`) 外，亦須同步更新伺服器該目錄下之靜態資源 (`index.html`, `css/dashboard.css`, `js/arasApiClient.js`, `js/dashboardApp.js`, `js/dashboardStore.js`, `js/svgChartEngine.js`)。
2. **HTML 實體防重覆轉義 (Anti-Double-Escaping)**：
   - Aras AML 或資料庫內之專案名稱若含有 XML/HTML 實體（如 `&amp;`、`&lt;`、`&gt;`，例如專案 `2345 強茂FMEA&amp;專案模組導入`），前端 `escapeHtml` 函式在進行轉義前必須先還原既有實體再重新轉義，防止頁面渲染時將 `&amp;` 二次轉義為 `&amp;amp;` 導致使用者看到原始實體代碼。


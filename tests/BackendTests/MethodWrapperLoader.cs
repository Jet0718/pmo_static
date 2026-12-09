public class ArasMethodWrapper : Item
{
    public Item methodCode()
{
// ============================================================================
// 檔案名稱：PMO_ProjectAnalytics_API.cs
// 專案名稱：BDM 系統專案進度狀態分析統計模組 (Aras Innovator 12 SP9)
// 目標站台：https://bco.openplm.com.tw/innovatorbw (資料庫：BWCS-CRM)
// 設計原則：遵循 S.O.L.I.D 原則、Aras Server Method Wrapper 規範、防注入與全路徑回傳
// ============================================================================

// Aras Server Method 進入點 (由 ItemMethod.methodCode() 包裝執行)
Innovator inn = this.getInnovator();
try
{
    // 建立資料存取層與各領域分析服務實例 (符合依賴反轉原則 DIP)
    IProjectRepository repository = new ArasProjectRepository(inn);
    IBusinessCalendarService calendarService = new ArasBusinessCalendarService(inn);
    IProjectHealthCalculator healthCalculator = new ProjectHealthCalculator(calendarService);
    IWbsStageAnalyzer stageAnalyzer = new WbsStageAnalyzer(healthCalculator);
    IWorkloadAggregator workloadAggregator = new WorkloadAggregator();

    // 建立 RESTful 風格控制器並處理請求
    ProjectAnalyticsController controller = new ProjectAnalyticsController(
        repository,
        healthCalculator,
        stageAnalyzer,
        workloadAggregator
    );

    string jsonResponse = controller.HandleItemRequest(this, System.DateTime.Today);
    Item resultItem = inn.newResult(jsonResponse);
    return resultItem;
}
catch (System.Exception ex)
{
    // 全路徑回傳保證：捕捉未預期例外並回傳標準 Aras Error Item
    return inn.newError("PMO_ProjectAnalytics_API 執行異常: " + ex.Message);
}

// ============================================================================
// 以下為 S.O.L.I.D 領域模型、介面與服務類別定義 (結束 methodCode 與外層 Wrapper 後宣告)
// ============================================================================
}
}

/// <summary>
/// 專案進度分析查詢參數傳輸物件 (Query DTO)
/// </summary>
public class AnalyticsQueryDto
{
    // RESTful 路由路徑或 Action 名稱
    public string Route { get; set; }
    // 專案生命週期狀態篩選 (Active / closed / pending / All)
    public string StateFilter { get; set; }
    // 專案類型篩選 (1.Standard / 2.Professional / ALL)
    public string ProjectTypeFilter { get; set; }
    // 服務中心篩選 (territory)
    public string TerritoryFilter { get; set; }
    // 執行團隊 ID 篩選 (team_id)
    public string TeamId { get; set; }
    // 專案經理 ID 篩選 (owned_by_id)
    public string PmId { get; set; }
    // 健康度燈號篩選 (GREEN / YELLOW / RED / ALL)
    public string HealthFilter { get; set; }
    // 關鍵字搜尋 (比對專案編號或專案名稱)
    public string Keyword { get; set; }
    // 自然語言查詢原句 (NoUI 自然語言輸入字串)
    public string NaturalQuery { get; set; }
    // 指定查詢之專案編號 (project_number)
    public int ProjNum { get; set; }
    // 是否由客戶端顯式傳入 team_id 參數
    public bool HasExplicitTeamId { get; set; }
    // 外部受阻專案過濾 (all / exclude_external / only_external)
    public string FilterBlocked { get; set; }
    // 停滯阻礙原因篩選 (ALL / wait_cust_system / commercial_dispute / cust_hold / cust_scope_change / wait_data_completed / pending_follow_up / pending_cancel / internal_bottleneck)
    public string StallReasonFilter { get; set; }
    // 是否僅篩選實質完工待收尾專案 (true / false / 空白)
    public string IsSubstantialFilter { get; set; }

    /// <summary>
    /// 建構函式：初始化預設查詢條件
    /// </summary>
    public AnalyticsQueryDto()
    {
        this.Route = "/api/v1/dashboard/summary";
        this.StateFilter = "Active";
        this.ProjectTypeFilter = "1.Standard,2.Professional";
        this.TerritoryFilter = "ALL";
        this.TeamId = "ALL";
        this.PmId = "ALL";
        this.HealthFilter = "ALL";
        this.Keyword = "";
        this.NaturalQuery = "";
        this.ProjNum = 0;
        this.HasExplicitTeamId = false;
        this.FilterBlocked = "all";
        this.StallReasonFilter = "ALL";
        this.IsSubstantialFilter = "";
    }
}

/// <summary>
/// 當前登入使用者權限與執行團隊預讀資訊 DTO (對應 User.team_id.keyed_name 與 User.value_score)
/// </summary>
public class UserContextDto
{
    // 使用者 Aras User GUID
    public string UserId { get; set; }
    // 登入帳號 (login_name)
    public string LoginName { get; set; }
    // 顯示姓名 (keyed_name)
    public string UserName { get; set; }
    // 使用者所屬團隊 GUID (user.team_id)
    public string TeamId { get; set; }
    // 使用者所屬團隊名稱 (user.team_id.keyed_name)
    public string RawTeamKeyedName { get; set; }
    // 正規化後之團隊代碼 (TPS / SUS / SHS / ICS / PMO / Other)
    public string TeamCode { get; set; }
    // 使用者職等分數 (user.value_score，如 V8 / V9 / V10)
    public string ValueScore { get; set; }
    // 是否屬於四大受管執行團隊 (TPS / SUS / SHS / ICS)
    public bool IsManagedExecTeam { get; set; }
    // 是否為高階職等 (value_score == V9 或 V10)
    public bool IsHighPrivilegeScore { get; set; }
    // 是否限制僅能查詢自身所屬執行團隊 (當 IsManagedExecTeam 為 true 且 IsHighPrivilegeScore 為 false 時為 true)
    public bool IsTeamRestricted { get; set; }
    // 預設帶入之執行團隊篩選值 (若 IsManagedExecTeam 為 true 則為 TeamCode，否則為 ALL)
    public string DefaultTeamFilter { get; set; }

    /// <summary>
    /// 建構函式：初始化預設不受限之使用者上下文
    /// </summary>
    public UserContextDto()
    {
        this.UserId = "";
        this.LoginName = "";
        this.UserName = "";
        this.TeamId = "";
        this.RawTeamKeyedName = "";
        this.TeamCode = "";
        this.ValueScore = "";
        this.IsManagedExecTeam = false;
        this.IsHighPrivilegeScore = false;
        this.IsTeamRestricted = false;
        this.DefaultTeamFilter = "ALL";
    }
}

/// <summary>
/// 工時回報記錄實體模型 (對應 Aras workingtime_record ItemType)
/// </summary>
public class WorkTimeRecordEntry
{
    // workingtime_record GUID
    public string Id { get; set; }
    // 所屬專案 GUID (project)
    public string ProjectId { get; set; }
    // 所屬專案編號 (由 Project 映射或 keyed_name 解析)
    public int ProjNum { get; set; }
    // 所屬專案名稱
    public string ProjectName { get; set; }
    // 回報對應之任務名稱 (cn_act2)
    public string ActivityName { get; set; }
    // 回報人員 Identity ID (owned_by_id)
    public string MemberId { get; set; }
    // 回報人員顯示姓名 (owned_by_id/@keyed_name)
    public string MemberName { get; set; }
    // 回報工時數 (work_hour)
    public double WorkHours { get; set; }
    // 工作日期字串 (work_date)
    public string WorkDate { get; set; }
}

/// <summary>
/// 專案成員在單一專案之工時回報彙總明細 DTO (供點擊使用者工時連結下鑽檢視各專案總工時/工天)
/// </summary>
public class ProjectWorkTimeBreakdownDto
{
    // 專案 Aras 32碼 GUID (供點擊左側 Item Icon 開啟 Aras Project 畫面)
    public string ProjectId { get; set; }
    // 專案編號 (project_number)
    public int ProjNum { get; set; }
    // 專案名稱 (name)
    public string ProjectName { get; set; }
    // 該成員於本專案回報之總工時 (hr)
    public double ReportedHours { get; set; }
    // 該成員於本專案回報之總工天 (ReportedHours / 8.0，四捨五入至小數點後 2 位)
    public double ReportedDays { get; set; }
    // 回報記錄筆數或任務數
    public int RecordCount { get; set; }
}

/// <summary>
/// 專案主檔實體模型 (對應 Aras Project ItemType 含客製化欄位 cn_* / bcs_* / Ph 1~12)
/// </summary>
public class ProjectRecord
{
    // Aras 32碼 GUID
    public string Id { get; set; }
    // 專案編號 (project_number)
    public int ProjNum { get; set; }
    // 專案名稱 (name)
    public string Name { get; set; }
    // 生命週期狀態 (state: Active / closed / pending)
    public string State { get; set; }
    // 專案類型 (cn_project_type: 1.Standard / 2.Professional 等)
    public string ProjectType { get; set; }
    // 專案分類 (classification)
    public string Classification { get; set; }
    // 服務中心 (territory)
    public string Territory { get; set; }
    // 專案模式 (cn_pj_mode)
    public string ProjectMode { get; set; }
    // 客戶名稱 (cn_customer keyed_name)
    public string CustomerName { get; set; }
    // 訂單編號 (bcs_po_no)
    public string PoNumber { get; set; }
    // 專案經理 ID (owned_by_id)
    public string PmId { get; set; }
    // 專案經理名稱 (owned_by_id keyed_name)
    public string PmName { get; set; }
    // 專案主管 ID (managed_by_id)
    public string ManagerId { get; set; }
    // 專案主管名稱 (managed_by_id keyed_name)
    public string ManagerName { get; set; }
    // 執行團隊 ID (team_id)
    public string TeamId { get; set; }
    // 執行團隊名稱 (team_id keyed_name)
    public string TeamName { get; set; }
    // 根節點 WBS Element ID (wbs_id)
    public string WbsId { get; set; }
    // 排程開始日期 (date_start_sched)
    public System.DateTime? SchedStart { get; set; }
    // 排程完成日期 (date_due_sched)
    public System.DateTime? SchedDue { get; set; }
    // 目標起始日期 (date_start_target)
    public System.DateTime? TargetStart { get; set; }
    // 目標完成時間 (date_due_target)
    public System.DateTime? TargetDue { get; set; }
    // 實際開始日期 (date_start_act)
    public System.DateTime? ActStart { get; set; }
    // 實際完成日期 (date_due_act)
    public System.DateTime? ActFinish { get; set; }
    // 原訂計畫啟始日 (cn_init_plan_start)
    public System.DateTime? InitPlanStart { get; set; }
    // 原訂上線驗收日 (cn_init_plan_finish)
    public System.DateTime? InitPlanFinish { get; set; }
    // 原訂系統驗收日 (cn_initial_comp)
    public System.DateTime? InitialCompDate { get; set; }
    // 結案日 (cn_closed_date)
    public System.DateTime? ClosedDate { get; set; }
    // 系統滾算完成率 (rollup_percent_compl / bcs_rollup_percent_compl / cn_wbs_compl)
    public double? RollupPercentCompl { get; set; }
    // 計劃進度百分比 (cn_plan_compl)
    public double? PlanCompl { get; set; }
    // 系統原生狀態標籤 (bcs_project_status_label)
    public string BcsStatusLabel { get; set; }
    // 系統原生狀態色碼 (bcs_project_status)
    public string BcsStatusColor { get; set; }
    // 進度區間 (bcs_project_compl_cate)
    public string ComplCategory { get; set; }
    // 延遲天數 (cn_delay_days)
    public int DelayDays { get; set; }
    // 暫停天數 (cn_pending_days)
    public int PendingDays { get; set; }
    // 停滯阻礙原因 (cn_stall_reason: none / wait_cust_system / commercial_dispute / cust_hold / cust_scope_change / wait_data_completed / pending_follow_up / pending_cancel / internal_bottleneck)
    public string StallReason { get; set; }
    // 外部停滯天數
    public int StallDays { get; set; }
    // PV 計畫值 (cn_pv)
    public double PlannedValue { get; set; }
    // EV 實獲值 (cn_ev)
    public double EarnedValue { get; set; }
    // AC 實際成本/工時 (bcs_total_workingtime_record / cn_ac / bcs_total_work_time)
    public double ActualCost { get; set; }
    // SV 時程變異 (cn_sv)
    public double ScheduleVariance { get; set; }
    // CV 成本變異 (cn_cv)
    public double CostVariance { get; set; }
    // SPI 進度績效指標 (cn_spi)
    public double? Spi { get; set; }
    // CPI 成本績效指標 (cn_cpi)
    public double? Cpi { get; set; }
    // 原始規劃人天 (cn_exp_mandays)
    public double ExpMandays { get; set; }
    // 規劃預計工時 (cn_wbs_rolwrkest)
    public double RollupWorkEst { get; set; }
    // 剩餘工時 (cn_remainder)
    public double RemainderHours { get; set; }
    // 預算執行率 (cn_bug_imp_rate)
    public double BudgetExecRate { get; set; }
    // Ph 1 ~ Ph 12 階段完成率陣列 (長度 12，索引 0~11 對應 Ph 1~12)
    public int[] PhasePercentCompl { get; set; }
    // Ph 1 ~ Ph 12 階段色碼狀態陣列 (長度 12，索引 0~11 對應 status_1~12)
    public string[] PhaseStatusColor { get; set; }

    /// <summary>
    /// 建構函式：初始化陣列與預設屬性
    /// </summary>
    public ProjectRecord()
    {
        this.PhasePercentCompl = new int[12];
        this.PhaseStatusColor = new string[12];
        this.StallReason = "none";
        this.StallDays = 0;
        for (int i = 0; i < 12; i++)
        {
            this.PhasePercentCompl[i] = 0;
            this.PhaseStatusColor[i] = "";
        }
    }
}

/// <summary>
/// WBS Element 階段工作分解結構實體模型
/// </summary>
public class WbsRecord
{
    // WBS Element GUID
    public string Id { get; set; }
    // 所屬專案編號 (proj_num)
    public int ProjNum { get; set; }
    // WBS 編碼索引 (wbs_index)
    public string WbsIndex { get; set; }
    // 階段名稱 (name)
    public string Name { get; set; }
    // 是否為頂層節點 (is_top)
    public bool IsTop { get; set; }
    // 分類 (Phase / Milestone / Task)
    public string Classification { get; set; }
    // 父階 WBS ID (由 Sub WBS Relationship 解析注入)
    public string ParentWbsId { get; set; }
    // 階段滾算狀態 (rollup_status)
    public string RollupStatus { get; set; }
    // 階段滾算完成度 (rollup_percent_compl)
    public double RollupPercentCompl { get; set; }
    // 預計開始日 (rollup_date_sched_start)
    public System.DateTime? SchedStart { get; set; }
    // 預計完成日 (rollup_date_sched_due)
    public System.DateTime? SchedDue { get; set; }
    // 實際開始日 (rollup_date_start_act)
    public System.DateTime? ActStart { get; set; }
    // 實獲值 EV (rollup_earned_value)
    public double EarnedValue { get; set; }
    // 計畫值 PV (rollup_planned_value)
    public double PlannedValue { get; set; }
    // 預計工時 (rollup_work_est)
    public double WorkEst { get; set; }
    // 實際工時 AC (rollup_actual_work)
    public double ActualWork { get; set; }
    // 階段 SPI
    public double? Spi { get; set; }
    // 階段 CPI
    public double? Cpi { get; set; }
    // 階段時程變異 (cn_sv)
    public double ScheduleVariance { get; set; }
    // 階段成本變異 (cn_cv)
    public double CostVariance { get; set; }
}

/// <summary>
/// Activity2 工作任務與指派明細實體模型
/// </summary>
public class ActivityRecord
{
    // Activity2 GUID
    public string Id { get; set; }
    // 所屬專案編號 (proj_num)
    public int ProjNum { get; set; }
    // 所屬父階 WBS Element ID (由 WBS Activity2 關聯注入)
    public string ParentWbsId { get; set; }
    // 任務名稱 (name)
    public string Name { get; set; }
    // 生命週期狀態 (state: Pending / Active / Complete)
    public string State { get; set; }
    // 執行狀態 (status: not_started / in_progress / completed)
    public string Status { get; set; }
    // 是否為里程碑 (is_milestone)
    public bool IsMilestone { get; set; }
    // 是否為要徑任務 (is_critical)
    public bool IsCritical { get; set; }
    // 完成百分比 (percent_compl: 0~100)
    public double PercentCompl { get; set; }
    // 排程開始日 (date_start_sched)
    public System.DateTime? SchedStart { get; set; }
    // 排程完成日 (date_due_sched)
    public System.DateTime? SchedDue { get; set; }
    // 實際開始日 (date_start_act)
    public System.DateTime? ActStart { get; set; }
    // 實際完成日 (date_due_act)
    public System.DateTime? ActFinish { get; set; }
    // 剩餘天數 (days_remaining)
    public int? DaysRemaining { get; set; }
    // 預估工時 (work_est)
    public double WorkEst { get; set; }
    // 實際工時 (actual_work)
    public double ActualWork { get; set; }
    // 實獲值 EV (earned_value)
    public double EarnedValue { get; set; }
    // 計畫值 PV (planned_value)
    public double PlannedValue { get; set; }
    // 負責人/指派成員 ID (優先取 Activity2 Assignment related_id，回退取 owned_by_id)
    public string AssigneeId { get; set; }
    // 負責人/指派成員姓名
    public string AssigneeName { get; set; }
    // 所屬團隊 ID (team_id)
    public string TeamId { get; set; }
}

/// <summary>
/// 單一專案計算後之進度與健康度統計 DTO
/// </summary>
public class ProjectSummaryDto
{
    public string Id { get; set; }
    public int ProjNum { get; set; }
    public string ProjectName { get; set; }
    public string ProjectType { get; set; }
    public string Classification { get; set; }
    public string Territory { get; set; }
    public string ProjectMode { get; set; }
    public string CustomerName { get; set; }
    public string PoNumber { get; set; }
    public string State { get; set; }
    public string PmId { get; set; }
    public string PmName { get; set; }
    public string ManagerName { get; set; }
    public string TeamId { get; set; }
    public string TeamName { get; set; }
    public string WbsId { get; set; }
    // 整體實際完成率 (0~100)
    public double ActualProgress { get; set; }
    // 應有計劃進度 (0~100)
    public double ExpectedProgress { get; set; }
    // 進度落差 (Expected - Actual，正值代表落後)
    public double ProgressGap { get; set; }
    // 統一健康度燈號 (GREEN / YELLOW / RED)
    public string HealthStatus { get; set; }
    // 相容 pmomonthly 之 rag_status (Green / Amber / Red)
    public string RagStatus { get; set; }
    // 專案自帶狀態標籤與色碼
    public string BcsStatusLabel { get; set; }
    public string BcsStatusColor { get; set; }
    public string ComplCategory { get; set; }
    // 延遲與暫停天數
    public int DelayDays { get; set; }
    public int PendingDays { get; set; }
    // 停滯阻礙原因代碼 (none / wait_cust_system / commercial_dispute / cust_hold / cust_scope_change / wait_data_completed / pending_follow_up / pending_cancel / internal_bottleneck)
    public string StallReason { get; set; }
    // 歸因責任主體 (NONE / EXTERNAL / COMMERCIAL / INTERNAL)
    public string StallType { get; set; }
    // 停滯阻礙原因中文標籤
    public string StallReasonLabel { get; set; }
    // 是否實質完工待驗收 (完成率 >= 85% 且剩餘任務 <= 2)
    public bool IsSubstantiallyCompleted { get; set; }
    // 雙軌內部團隊執行健康度 (GREEN / YELLOW / RED / BLOCKED / SUBSTANTIAL)
    public string OperationalHealth { get; set; }
    // 內部執行健康度 RAG 標籤 (Green / Amber / Red / Blocked / Substantial)
    public string OperationalRag { get; set; }
    // 校正後延遲工作天數 (扣除外部停滯天數，防數據污染)
    public int AdjustedDelayDays { get; set; }
    // EVM 與工時指標
    public double Spi { get; set; }
    public double Cpi { get; set; }
    public double PlannedValue { get; set; }
    public double EarnedValue { get; set; }
    public double ActualCost { get; set; }
    public double ScheduleVariance { get; set; }
    public double CostVariance { get; set; }
    public double ExpMandays { get; set; }
    public double RollupWorkEst { get; set; }
    public double RemainderHours { get; set; }
    public double BudgetExecRate { get; set; }
    // 任務狀態計數統計
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int NotStartedTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int CriticalTaskCount { get; set; }
    public int CriticalOverdueCount { get; set; }
    public int MilestoneCount { get; set; }
    public int MilestoneCompletedCount { get; set; }
    // 關鍵日期字串 (yyyy-MM-dd)
    public string SchedStart { get; set; }
    public string SchedDue { get; set; }
    public string InitPlanStart { get; set; }
    public string InitPlanFinish { get; set; }
    public string ActStart { get; set; }
    public string ActFinish { get; set; }
    // Ph 1 ~ Ph 12 階段摘要列表
    public System.Collections.Generic.List<PhaseIndicatorDto> Phases { get; set; }

    public ProjectSummaryDto()
    {
        this.Phases = new System.Collections.Generic.List<PhaseIndicatorDto>();
        this.StallReason = "none";
        this.StallType = "NONE";
        this.StallReasonLabel = "正常推進";
        this.IsSubstantiallyCompleted = false;
        this.OperationalHealth = "GREEN";
        this.OperationalRag = "Green";
        this.AdjustedDelayDays = 0;
    }
}

/// <summary>
/// Ph 1 ~ Ph 12 專案主檔階段進度與色塊指標 DTO
/// </summary>
public class PhaseIndicatorDto
{
    // 階段序號 (1 ~ 12)
    public int PhaseNumber { get; set; }
    // 階段標籤 (Ph 1 ~ Ph 12)
    public string PhaseLabel { get; set; }
    // 完成百分比 (0 ~ 100)
    public int PercentCompl { get; set; }
    // 原始狀態色碼或文字 (status_1 ~ 12)
    public string RawStatusColor { get; set; }
    // 正規化健康度燈號 (GREEN / YELLOW / RED / GRAY)
    public string NormalizedLight { get; set; }
    // 轉譯後之標準 CSS 色碼
    public string DisplayHexColor { get; set; }
}

/// <summary>
/// WBS 階段進度達成率與時程偏差分析 DTO
/// </summary>
public class WbsStageAnalyticsDto
{
    public string WbsId { get; set; }
    public string ParentWbsId { get; set; }
    public string WbsCode { get; set; }
    public string StageName { get; set; }
    public string Classification { get; set; }
    public int Level { get; set; }
    // 階段實際完成度 (0~100)
    public double ActualCompletion { get; set; }
    // 階段應有進度基準 (0~100)
    public double ExpectedCompletion { get; set; }
    // 階段進度偏差 (Actual - Expected，負值表示進度落後)
    public double CompletionVariance { get; set; }
    // 階段時程偏差天數 (正值表示延遲天數，負值或 0 表示提前/準時)
    public int ScheduleVarianceDays { get; set; }
    public string SchedStart { get; set; }
    public string SchedDue { get; set; }
    public string ActStart { get; set; }
    public double Ev { get; set; }
    public double Pv { get; set; }
    public double Ac { get; set; }
    public double Spi { get; set; }
    public double Cpi { get; set; }
    public double Sv { get; set; }
    public double Cv { get; set; }
    public string RollupStatus { get; set; }
    public string RagStatus { get; set; }
    public string HealthLight { get; set; }
    // 下轄任務統計
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int NotStartedTasks { get; set; }
    public int OverdueTasks { get; set; }
    public System.Collections.Generic.List<WbsStageAnalyticsDto> Children { get; set; }

    public WbsStageAnalyticsDto()
    {
        this.Children = new System.Collections.Generic.List<WbsStageAnalyticsDto>();
    }
}

/// <summary>
/// 專案成員 (Assignee) 任務負荷、完成狀態與工時回報統計 DTO
/// </summary>
public class AssigneeWorkloadDto
{
    // 成員 Identity ID
    public string AssigneeId { get; set; }
    // 成員姓名
    public string AssigneeName { get; set; }
    // 總指派任務數
    public int TotalTasks { get; set; }
    // 已完成任務數
    public int CompletedTasks { get; set; }
    // 進行中正常任務數
    public int InProgressTasks { get; set; }
    // 未開始正常任務數
    public int NotStartedTasks { get; set; }
    // 已逾期未完成任務數
    public int OverdueTasks { get; set; }
    // 負責之要徑任務數
    public int CriticalTasks { get; set; }
    // 個人任務完成率 (%)
    public double CompletionRate { get; set; }
    // 個人逾期率 (%)
    public double OverdueRate { get; set; }
    // 總預估工時 (hr)
    public double TotalEstHours { get; set; }
    // 總實際投入工時 (hr)
    public double TotalActualHours { get; set; }
    // 剩餘未完成預估工時 (hr)
    public double RemainingEstHours { get; set; }
    // 使用者工時回報統計總工時 (hr)
    public double ReportedWorkHours { get; set; }
    // 使用者工時回報統計總工天 (ReportedWorkHours / 8.0)
    public double ReportedWorkDays { get; set; }
    // 負荷狀態等級 (OVERLOAD / HIGH / NORMAL / LOW)
    public string LoadLevel { get; set; }
    // 參與之專案數量
    public int ProjectCount { get; set; }
    // 該成員在各專案的工時回報總工時/工天明細清單
    public System.Collections.Generic.List<ProjectWorkTimeBreakdownDto> ProjectWorkTimeBreakdowns { get; set; }

    public AssigneeWorkloadDto()
    {
        this.ProjectWorkTimeBreakdowns = new System.Collections.Generic.List<ProjectWorkTimeBreakdownDto>();
    }
}

// ============================================================================
// 介面定義 (遵循介面隔離原則 ISP 與依賴反轉原則 DIP)
// ============================================================================

/// <summary>
/// 企業行事曆與工作日計算器介面 (遵循 cn_Project_ScheduleUpdated 之商業日曆規則)
/// </summary>
public interface IBusinessCalendarService
{
    int GetDiffDay(string date1, string date2);
    int GetDiffDay(System.DateTime date1, System.DateTime date2);
}

/// <summary>
/// 專案資料存取儲存庫介面
/// </summary>
public interface IProjectRepository
{
    UserContextDto GetCurrentUserContext();
    System.Collections.Generic.List<ProjectRecord> GetProjects(AnalyticsQueryDto query);
    ProjectRecord GetProjectByNumber(int projNum);
    System.Collections.Generic.List<WbsRecord> GetWbsHierarchy(System.Collections.Generic.List<int> projNums, System.Collections.Generic.List<string> rootWbsIds);
    System.Collections.Generic.List<ActivityRecord> GetActivitiesWithAssignments(System.Collections.Generic.List<int> projNums);
    System.Collections.Generic.List<WorkTimeRecordEntry> GetWorkTimeRecords(System.Collections.Generic.List<ProjectRecord> projects);
}

/// <summary>
/// 專案健康度與完成率計算引擎介面
/// </summary>
public interface IProjectHealthCalculator
{
    ProjectSummaryDto ComputeProjectSummary(
        ProjectRecord proj,
        WbsRecord rootWbs,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    );
    string DetermineHealthLight(
        int totalTasks,
        int overdueTasks,
        int criticalOverdueCount,
        int upcomingCriticalCount,
        double progressGap,
        double spi,
        int projectDelayDays
    );
    PhaseIndicatorDto NormalizePhaseIndicator(int phaseNumber, int percentCompl, string rawColor);
}

/// <summary>
/// WBS 階段進度達成率與時程偏差分析器介面
/// </summary>
public interface IWbsStageAnalyzer
{
    System.Collections.Generic.List<PhaseIndicatorDto> ExtractPhases1To12(ProjectRecord proj);
    System.Collections.Generic.List<WbsStageAnalyticsDto> AnalyzeMainStages(
        string rootWbsId,
        System.Collections.Generic.List<WbsRecord> allWbs,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    );
    System.Collections.Generic.List<WbsStageAnalyticsDto> BuildWbsTree(
        string rootWbsId,
        System.Collections.Generic.List<WbsRecord> allWbs,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    );
}

/// <summary>
/// 專案成員工作負荷與工時回報統計器介面
/// </summary>
public interface IWorkloadAggregator
{
    System.Collections.Generic.List<AssigneeWorkloadDto> AggregateByAssignee(
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    );
    System.Collections.Generic.List<AssigneeWorkloadDto> AggregateByAssigneeWithWorkTime(
        System.Collections.Generic.List<ProjectRecord> projects,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.Collections.Generic.List<WorkTimeRecordEntry> workTimeRecords,
        System.DateTime asOfDate
    );
}

// ============================================================================
// 核心領域服務實作 (遵循單一職責原則 SRP 與開放封閉原則 OCP)
// ============================================================================

/// <summary>
/// 企業行事曆與工作日計算服務 (完全遵循 Aras 原生 Method cn_Project_ScheduleUpdated 之商業日曆規則)
/// SQL: select ((DATEDIFF(DAY,'{0}','{1}')) - (SELECT count(*) FROM [innovator].[BUSINESS_CALENDAR] where (day_date>='{0}' and day_date<='{1}') and DAY_NUMBER<0))
/// </summary>
public class ArasBusinessCalendarService : IBusinessCalendarService
{
    private readonly Innovator _inn;
    private System.Collections.Generic.HashSet<string> _nonWorkingDaysCache;
    private bool _cacheLoaded = false;

    public ArasBusinessCalendarService(Innovator inn)
    {
        this._inn = inn;
    }

    public ArasBusinessCalendarService(System.Collections.Generic.IEnumerable<string> nonWorkingDays)
    {
        this._inn = null;
        this._nonWorkingDaysCache = new System.Collections.Generic.HashSet<string>();
        if (nonWorkingDays != null)
        {
            foreach (string d in nonWorkingDays)
            {
                if (!string.IsNullOrEmpty(d)) this._nonWorkingDaysCache.Add(d.Trim());
            }
        }
        this._cacheLoaded = true;
    }

    private void EnsureCalendarLoaded()
    {
        if (this._cacheLoaded) return;
        this._nonWorkingDaysCache = new System.Collections.Generic.HashSet<string>();
        if (this._inn != null)
        {
            try
            {
                Item res = this._inn.applySQL("SELECT convert(varchar(10), day_date, 120) d FROM [innovator].[BUSINESS_CALENDAR] WHERE DAY_NUMBER < 0");
                if (res != null && !res.isError())
                {
                    int cnt = res.getItemCount();
                    for (int i = 0; i < cnt; i++)
                    {
                        Item r = res.getItemByIndex(i);
                        string dt = r.getProperty("d", "");
                        if (!string.IsNullOrEmpty(dt))
                        {
                            this._nonWorkingDaysCache.Add(dt.Trim());
                        }
                    }
                }
            }
            catch {}
        }
        this._cacheLoaded = true;
    }

    public int GetDiffDay(System.DateTime date1, System.DateTime date2)
    {
        return GetDiffDay(date1.ToString("yyyy-MM-dd"), date2.ToString("yyyy-MM-dd"));
    }

    public int GetDiffDay(string date1, string date2)
    {
        if (string.IsNullOrEmpty(date1) || string.IsNullOrEmpty(date2) || date1 == date2)
            return 0;

        System.DateTime d1;
        System.DateTime d2;
        if (!System.DateTime.TryParse(date1, out d1) || !System.DateTime.TryParse(date2, out d2))
        {
            return 0;
        }

        string s1 = d1.ToString("yyyy-MM-dd");
        string s2 = d2.ToString("yyyy-MM-dd");
        if (s1 == s2) return 0;

        if (d1 > d2)
        {
            return -GetDiffDay(s2, s1);
        }

        EnsureCalendarLoaded();

        if (this._nonWorkingDaysCache != null && this._nonWorkingDaysCache.Count > 0)
        {
            int totalCalDays = (int)(d2.Date - d1.Date).TotalDays;
            int nonWorkingCount = 0;
            System.DateTime cur = d1.Date;
            while (cur <= d2.Date)
            {
                if (this._nonWorkingDaysCache.Contains(cur.ToString("yyyy-MM-dd")))
                {
                    nonWorkingCount++;
                }
                cur = cur.AddDays(1);
            }
            int diff = totalCalDays - nonWorkingCount;
            return diff > 0 ? diff : 0;
        }

        if (this._inn != null)
        {
            try
            {
                Item resItem = this._inn.applySQL(string.Format(
                    "select ((DATEDIFF(DAY,'{0}','{1}')) - (SELECT count(*) FROM [innovator].[BUSINESS_CALENDAR] where (day_date>='{0}' and day_date<='{1}') and DAY_NUMBER<0))",
                    s1, s2
                ));
                if (resItem != null && !resItem.isError() && !string.IsNullOrEmpty(resItem.getResult()))
                {
                    int res = int.Parse(resItem.getResult());
                    if (res < 0)
                        res = -GetDiffDay(s2, s1);
                    return res > 0 ? res : 0;
                }
            }
            catch {}
        }

        // 離線回退運算：排除週末週六週日
        int fallbackWorkdays = 0;
        System.DateTime step = d1.Date.AddDays(1);
        while (step <= d2.Date)
        {
            if (step.DayOfWeek != System.DayOfWeek.Saturday && step.DayOfWeek != System.DayOfWeek.Sunday)
            {
                fallbackWorkdays++;
            }
            step = step.AddDays(1);
        }
        return fallbackWorkdays;
    }
}

/// <summary>
/// 專案健康度、整體完成率、EVM 與 Ph 1~12 燈號計算引擎
/// </summary>
public class ProjectHealthCalculator : IProjectHealthCalculator
{
    private readonly IBusinessCalendarService _calendarService;

    public ProjectHealthCalculator() : this(null)
    {
    }

    public ProjectHealthCalculator(IBusinessCalendarService calendarService)
    {
        this._calendarService = calendarService;
    }

    private int GetTaskDiffWorkdays(System.DateTime schedDue, System.DateTime asOfDate)
    {
        if (this._calendarService != null)
        {
            return this._calendarService.GetDiffDay(schedDue, asOfDate);
        }
        if (schedDue.Date >= asOfDate.Date) return 0;
        int workdays = 0;
        System.DateTime cur = schedDue.Date.AddDays(1);
        while (cur <= asOfDate.Date)
        {
            if (cur.DayOfWeek != System.DayOfWeek.Saturday && cur.DayOfWeek != System.DayOfWeek.Sunday)
            {
                workdays++;
            }
            cur = cur.AddDays(1);
        }
        return workdays;
    }
    /// <summary>
    /// 計算單一專案之完整進度指標、任務狀態分佈與健康度燈號
    /// </summary>
    public ProjectSummaryDto ComputeProjectSummary(
        ProjectRecord proj,
        WbsRecord rootWbs,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    )
    {
        ProjectSummaryDto dto = new ProjectSummaryDto();
        if (proj == null)
        {
            return dto;
        }

        // 1. 基本識別與客製化欄位複製
        dto.Id = proj.Id ?? "";
        dto.ProjNum = proj.ProjNum;
        dto.ProjectName = proj.Name ?? "";
        dto.ProjectType = proj.ProjectType ?? "";
        dto.Classification = proj.Classification ?? "";
        dto.Territory = proj.Territory ?? "";
        dto.ProjectMode = proj.ProjectMode ?? "";
        dto.CustomerName = proj.CustomerName ?? "";
        dto.PoNumber = proj.PoNumber ?? "";
        dto.State = proj.State ?? "Active";
        dto.PmId = proj.PmId ?? "";
        dto.PmName = string.IsNullOrEmpty(proj.PmName) ? "未指定" : proj.PmName;
        dto.ManagerName = proj.ManagerName ?? "";
        dto.TeamId = proj.TeamId ?? "";
        dto.TeamName = string.IsNullOrEmpty(proj.TeamName) ? "未指定團隊" : proj.TeamName;
        dto.WbsId = proj.WbsId ?? "";
        dto.BcsStatusLabel = proj.BcsStatusLabel ?? "";
        dto.BcsStatusColor = proj.BcsStatusColor ?? "";
        dto.ComplCategory = proj.ComplCategory ?? "";
        dto.DelayDays = 0; // 延遲天數稍後統一依據未完成逾期任務之最大延遲天數計算，不採用資料庫累加之 cn_delay_days
        dto.PendingDays = proj.PendingDays;
        dto.ExpMandays = proj.ExpMandays;
        dto.RemainderHours = proj.RemainderHours;
        dto.BudgetExecRate = System.Math.Round(proj.BudgetExecRate, 1);

        dto.SchedStart = FormatDate(proj.SchedStart ?? (rootWbs != null ? rootWbs.SchedStart : null));
        dto.SchedDue = FormatDate(proj.SchedDue ?? (rootWbs != null ? rootWbs.SchedDue : null));
        dto.InitPlanStart = FormatDate(proj.InitPlanStart);
        dto.InitPlanFinish = FormatDate(proj.InitPlanFinish);
        dto.ActStart = FormatDate(proj.ActStart ?? (rootWbs != null ? rootWbs.ActStart : null));
        dto.ActFinish = FormatDate(proj.ActFinish);

        // 2. 統計 Activity2 各狀態數量與工時加權進度
        // 規則：各專案任務狀態中的計劃皆不計 is_milestone 的任務；
        // 延遲天數亦只記錄該專案非里程碑任務中延遲迄今最多的任務天數，不使用累加值。
        int totalTasks = 0;
        int completedTasks = 0;
        int inProgressTasks = 0;
        int notStartedTasks = 0;
        int overdueTasks = 0;
        int criticalTasks = 0;
        int criticalOverdue = 0;
        int upcomingCritical = 0;
        int milestoneCount = 0;
        int milestoneCompleted = 0;
        int maxTaskDelayDays = 0;

        double weightedComplSum = 0.0;
        double weightSum = 0.0;
        double simpleComplSum = 0.0;
        double actEvSum = 0.0;
        double actPvSum = 0.0;
        double actWorkEstSum = 0.0;
        double actActualWorkSum = 0.0;

        if (activities != null)
        {
            for (int i = 0; i < activities.Count; i++)
            {
                ActivityRecord act = activities[i];
                if (act == null) continue;

                bool isDone = IsActivityCompleted(act);
                bool isOverdue = !isDone && IsActivityOverdue(act, asOfDate);

                // 里程碑任務單獨計入里程碑統計，計劃之工作任務狀態不計 is_milestone 任務
                if (act.IsMilestone)
                {
                    milestoneCount++;
                    if (isDone) milestoneCompleted++;
                    continue;
                }

                totalTasks++;

                if (act.IsCritical)
                {
                    criticalTasks++;
                }

                if (isDone)
                {
                    completedTasks++;
                }
                else if (isOverdue)
                {
                    overdueTasks++;
                    // 若為逾期任務，同時依是否已啟動計入進行中或未開始，並更新最大延遲天數
                    if (act.PercentCompl > 0 || IsStatusInProgress(act))
                    {
                        inProgressTasks++;
                    }
                    else
                    {
                        notStartedTasks++;
                    }

                    if (act.SchedDue.HasValue)
                    {
                        int delay = this.GetTaskDiffWorkdays(act.SchedDue.Value.Date, asOfDate.Date);
                        if (delay > maxTaskDelayDays) maxTaskDelayDays = delay;
                    }

                    if (act.IsCritical)
                    {
                        criticalOverdue++;
                    }
                }
                else
                {
                    // 未完成且未逾期：檢查是否為 3 日內即將到期之要徑任務
                    if (act.IsCritical && act.SchedDue.HasValue)
                    {
                        int daysLeft = (int)(act.SchedDue.Value.Date - asOfDate.Date).TotalDays;
                        if (daysLeft >= 0 && daysLeft <= 3)
                        {
                            upcomingCritical++;
                        }
                    }

                    if (act.PercentCompl > 0 || IsStatusInProgress(act))
                    {
                        inProgressTasks++;
                    }
                    else
                    {
                        notStartedTasks++;
                    }
                }

                double pct = ClampPercent(isDone ? 100.0 : act.PercentCompl);
                simpleComplSum += pct;
                if (act.WorkEst > 0)
                {
                    weightedComplSum += pct * act.WorkEst;
                    weightSum += act.WorkEst;
                }

                actEvSum += act.EarnedValue;
                actPvSum += act.PlannedValue;
                actWorkEstSum += act.WorkEst;
                actActualWorkSum += act.ActualWork;
            }
        }

        dto.TotalTasks = totalTasks;
        dto.CompletedTasks = completedTasks;
        dto.InProgressTasks = inProgressTasks;
        dto.NotStartedTasks = notStartedTasks;
        dto.OverdueTasks = overdueTasks;
        dto.CriticalTaskCount = criticalTasks;
        dto.CriticalOverdueCount = criticalOverdue;
        dto.MilestoneCount = milestoneCount;
        dto.MilestoneCompletedCount = milestoneCompleted;
        // 延遲天數以工作日計算（比照 cn_Project_ScheduleUpdated 演算法），只記錄該專案任務中工作日延遲最多天數，並扣除暫停天數 (PendingDays)
        int netDelayDays = maxTaskDelayDays - proj.PendingDays;
        if (netDelayDays <= 0 && (activities == null || activities.Count == 0) && proj.DelayDays > 0)
        {
            netDelayDays = proj.DelayDays - proj.PendingDays;
        }
        if (netDelayDays < 0) netDelayDays = 0;
        dto.DelayDays = netDelayDays;

        // 3. 決定專案整體實際完成率 ActualProgress (%)
        double actualProgress = 0.0;
        if (proj.RollupPercentCompl.HasValue && proj.RollupPercentCompl.Value > 0)
        {
            actualProgress = ClampPercent(proj.RollupPercentCompl.Value);
        }
        else if (rootWbs != null && rootWbs.RollupPercentCompl > 0)
        {
            actualProgress = ClampPercent(rootWbs.RollupPercentCompl);
        }
        else if (weightSum > 0)
        {
            actualProgress = ClampPercent(weightedComplSum / weightSum);
        }
        else if (totalTasks > 0)
        {
            actualProgress = ClampPercent(simpleComplSum / totalTasks);
        }
        else if (proj.RollupPercentCompl.HasValue)
        {
            actualProgress = ClampPercent(proj.RollupPercentCompl.Value);
        }
        dto.ActualProgress = System.Math.Round(actualProgress, 1);

        // 4. 決定應有計劃進度 ExpectedProgress (%) 與進度落差 ProgressGap
        double expectedProgress = 0.0;
        if (proj.PlanCompl.HasValue && proj.PlanCompl.Value > 0)
        {
            expectedProgress = ClampPercent(proj.PlanCompl.Value);
        }
        else
        {
            System.DateTime? startDt = proj.SchedStart ?? (rootWbs != null ? rootWbs.SchedStart : null);
            System.DateTime? dueDt = proj.SchedDue ?? (rootWbs != null ? rootWbs.SchedDue : null);
            expectedProgress = ComputeLinearExpectedProgress(startDt, dueDt, asOfDate, dto.ActualProgress, dto.State);
        }
        dto.ExpectedProgress = System.Math.Round(expectedProgress, 1);
        dto.ProgressGap = System.Math.Round(dto.ExpectedProgress - dto.ActualProgress, 1);

        // 5. 整合 EVM 指標 (優先取 Project foreign / Root WBS，若無則由 Activity2 彙總回退)
        dto.PlannedValue = System.Math.Round(
            proj.PlannedValue > 0 ? proj.PlannedValue : (rootWbs != null && rootWbs.PlannedValue > 0 ? rootWbs.PlannedValue : actPvSum),
            2
        );
        dto.EarnedValue = System.Math.Round(
            proj.EarnedValue > 0 ? proj.EarnedValue : (rootWbs != null && rootWbs.EarnedValue > 0 ? rootWbs.EarnedValue : actEvSum),
            2
        );
        dto.ActualCost = System.Math.Round(
            proj.ActualCost > 0 ? proj.ActualCost : (rootWbs != null && rootWbs.ActualWork > 0 ? rootWbs.ActualWork : actActualWorkSum),
            2
        );
        dto.RollupWorkEst = System.Math.Round(
            proj.RollupWorkEst > 0 ? proj.RollupWorkEst : (rootWbs != null && rootWbs.WorkEst > 0 ? rootWbs.WorkEst : actWorkEstSum),
            2
        );
        dto.ScheduleVariance = System.Math.Round(
            proj.ScheduleVariance != 0 ? proj.ScheduleVariance : (rootWbs != null && rootWbs.ScheduleVariance != 0 ? rootWbs.ScheduleVariance : (dto.EarnedValue - dto.PlannedValue)),
            2
        );
        dto.CostVariance = System.Math.Round(
            proj.CostVariance != 0 ? proj.CostVariance : (rootWbs != null && rootWbs.CostVariance != 0 ? rootWbs.CostVariance : (dto.EarnedValue - dto.ActualCost)),
            2
        );

        double spi = 1.0;
        if (proj.Spi.HasValue && proj.Spi.Value > 0)
        {
            spi = proj.Spi.Value;
        }
        else if (rootWbs != null && rootWbs.Spi.HasValue && rootWbs.Spi.Value > 0)
        {
            spi = rootWbs.Spi.Value;
        }
        else if (dto.PlannedValue > 0)
        {
            spi = dto.EarnedValue / dto.PlannedValue;
        }
        else if (dto.ExpectedProgress > 0)
        {
            spi = dto.ActualProgress / dto.ExpectedProgress;
        }
        dto.Spi = System.Math.Round(SanitizeDouble(spi, 1.0), 2);

        double cpi = 1.0;
        if (proj.Cpi.HasValue && proj.Cpi.Value > 0)
        {
            cpi = proj.Cpi.Value;
        }
        else if (rootWbs != null && rootWbs.Cpi.HasValue && rootWbs.Cpi.Value > 0)
        {
            cpi = rootWbs.Cpi.Value;
        }
        else if (dto.ActualCost > 0 && dto.EarnedValue > 0)
        {
            cpi = dto.EarnedValue / dto.ActualCost;
        }
        dto.Cpi = System.Math.Round(SanitizeDouble(cpi, 1.0), 2);

        // 6. 轉換 Ph 1 ~ Ph 12 階段指標
        for (int pIdx = 0; pIdx < 12; pIdx++)
        {
            int pPct = (proj.PhasePercentCompl != null && pIdx < proj.PhasePercentCompl.Length) ? proj.PhasePercentCompl[pIdx] : 0;
            string pCol = (proj.PhaseStatusColor != null && pIdx < proj.PhaseStatusColor.Length) ? proj.PhaseStatusColor[pIdx] : "";
            dto.Phases.Add(NormalizePhaseIndicator(pIdx + 1, pPct, pCol));
        }

        // 7. 判定健康度燈號 (GREEN / YELLOW / RED)
        if (string.Equals(dto.State, "closed", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dto.State, "Completed", System.StringComparison.OrdinalIgnoreCase))
        {
            dto.HealthStatus = "GREEN";
        }
        else
        {
            dto.HealthStatus = DetermineHealthLight(
                dto.TotalTasks,
                dto.OverdueTasks,
                dto.CriticalOverdueCount,
                upcomingCritical,
                dto.ProgressGap,
                dto.Spi,
                dto.DelayDays
            );
        }

        dto.RagStatus = MapHealthToRagStatus(dto.HealthStatus);

        // 8. 判定停滯歸因、責任分離與雙軌內部執行健康度 (OperationalHealth)
        string normalizedStallReason;
        string stallType;
        string stallLabel;
        ClassifyStallReason(proj.StallReason, out normalizedStallReason, out stallType, out stallLabel);

        dto.StallReason = normalizedStallReason;
        dto.StallType = stallType;
        dto.StallReasonLabel = stallLabel;

        // 判定是否為「暫停-待追蹤」或「暫停-待取消」（配合專案狀態，不計入實質完工且不影響延遲統計）
        bool isPendingStall = (
            normalizedStallReason == "pending_follow_up" ||
            normalizedStallReason == "pending_cancel"
        );

        // 判定實質完工待驗收 (Substantially Completed)
        // 條件：實際進度 >= 85%，且未完成工作任務 <= 2，且歸因非 INTERNAL 且非暫停追蹤/取消
        int unfinishedTasks = dto.TotalTasks - dto.CompletedTasks;
        bool isSubstantial = (dto.ActualProgress >= 85.0 && unfinishedTasks <= 2 && stallType != "INTERNAL" && !isPendingStall);
        dto.IsSubstantiallyCompleted = isSubstantial;

        // 判定內部團隊執行健康度 OperationalHealth
        if (string.Equals(dto.State, "closed", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dto.State, "Completed", System.StringComparison.OrdinalIgnoreCase))
        {
            dto.OperationalHealth = "GREEN";
        }
        else if (isSubstantial)
        {
            dto.OperationalHealth = "SUBSTANTIAL";
        }
        else if (stallType == "EXTERNAL" || stallType == "COMMERCIAL")
        {
            dto.OperationalHealth = "BLOCKED";
        }
        else
        {
            dto.OperationalHealth = dto.HealthStatus;
        }
        dto.OperationalRag = MapOperationalHealthToRag(dto.OperationalHealth);

        // 校正後延遲工作日 AdjustedDelayDays (扣除外部停滯天數，防數據污染)
        if (stallType == "EXTERNAL" || stallType == "COMMERCIAL")
        {
            dto.AdjustedDelayDays = 0;
        }
        else
        {
            dto.AdjustedDelayDays = dto.DelayDays;
        }

        return dto;
    }

    /// <summary>
    /// 依據 Project.cn_stall_reason 原始值解析標準停滯代碼、責任歸因類別與繁體中文標籤
    /// 供 ComputeProjectSummary 與 GetTeamSummaryJson 共用，確保統計邏輯 100% 一致
    /// </summary>
    public static void ClassifyStallReason(
        string rawReason,
        out string normalizedReason,
        out string stallType,
        out string stallLabel
    )
    {
        string raw = (rawReason ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(raw))
        {
            normalizedReason = "none";
            stallType = "NONE";
            stallLabel = "正常推進";
            return;
        }

        normalizedReason = raw;
        stallType = "NONE";
        stallLabel = "正常推進";

        if (raw == "wait_cust_system" || raw.Contains("cust_system") || raw.Contains("wait_customer"))
        {
            normalizedReason = "wait_cust_system";
            stallType = "EXTERNAL";
            stallLabel = "等待客戶系統一併上線";
        }
        else if (raw == "commercial_dispute" || raw.Contains("dispute") || raw.Contains("commercial"))
        {
            normalizedReason = "commercial_dispute";
            stallType = "COMMERCIAL";
            stallLabel = "商務/合約爭議";
        }
        else if (raw == "cust_hold" || raw.Contains("hold"))
        {
            normalizedReason = "cust_hold";
            stallType = "EXTERNAL";
            stallLabel = "客戶端要求暫停";
        }
        else if (raw == "cust_scope_change" || raw.Contains("scope"))
        {
            normalizedReason = "cust_scope_change";
            stallType = "EXTERNAL";
            stallLabel = "客戶需求變更評估中";
        }
        else if (raw == "wait_data_completed" || raw.Contains("data_completed") || raw.Contains("待結案資料整理"))
        {
            normalizedReason = "wait_data_completed";
            stallType = "EXTERNAL";
            stallLabel = "待結案資料整理";
        }
        else if (raw == "pending_follow_up" || raw.Contains("follow_up") || raw.Contains("待追蹤"))
        {
            normalizedReason = "pending_follow_up";
            stallType = "EXTERNAL";
            stallLabel = "暫停-待追蹤";
        }
        else if (raw == "pending_cancel" || raw.Contains("pending_cancel") || raw.Contains("待取消"))
        {
            normalizedReason = "pending_cancel";
            stallType = "EXTERNAL";
            stallLabel = "暫停-待取消";
        }
        else if (raw == "internal_bottleneck" || raw.Contains("internal"))
        {
            normalizedReason = "internal_bottleneck";
            stallType = "INTERNAL";
            stallLabel = "內部技術/資源瓶頸";
        }
    }

    /// <summary>
    /// 將 OperationalHealth 轉換為相容前端之 RAG 語意標籤
    /// </summary>
    public static string MapOperationalHealthToRag(string opHealth)
    {
        if (string.Equals(opHealth, "RED", System.StringComparison.OrdinalIgnoreCase)) return "Red";
        if (string.Equals(opHealth, "YELLOW", System.StringComparison.OrdinalIgnoreCase)) return "Amber";
        if (string.Equals(opHealth, "BLOCKED", System.StringComparison.OrdinalIgnoreCase)) return "Blocked";
        if (string.Equals(opHealth, "SUBSTANTIAL", System.StringComparison.OrdinalIgnoreCase)) return "Substantial";
        return "Green";
    }

    /// <summary>
    /// 依據規格閾值判定專案健康度燈號 (GREEN / YELLOW / RED)
    /// </summary>
    public string DetermineHealthLight(
        int totalTasks,
        int overdueTasks,
        int criticalOverdueCount,
        int upcomingCriticalCount,
        double progressGap,
        double spi,
        int projectDelayDays
    )
    {
        double overdueRatio = totalTasks > 0 ? ((double)overdueTasks / (double)totalTasks) * 100.0 : 0.0;

        // 紅燈條件：
        // 1. 存在逾期之里程碑或要徑任務 (criticalOverdueCount > 0)
        // 2. 逾期任務佔比 > 20%
        // 3. 整體實際進度落後應有進度 > 20% (progressGap > 20.0)
        // 4. SPI > 0 且 SPI < 0.80
        if (criticalOverdueCount > 0 ||
            overdueRatio > 20.0 ||
            progressGap > 20.0 ||
            (spi > 0.0 && spi < 0.80))
        {
            return "RED";
        }

        // 黃燈條件：
        // 1. 存在逾期任務 (overdueTasks > 0) 或專案延遲天數 > 0
        // 2. 整體進度落差介於 10% ~ 20%
        // 3. 3 日內有即將到期之未完成要徑任務
        // 4. SPI 介於 0.80 ~ 0.95
        if (overdueTasks > 0 ||
            projectDelayDays > 0 ||
            progressGap >= 10.0 ||
            upcomingCriticalCount > 0 ||
            (spi > 0.0 && spi < 0.95))
        {
            return "YELLOW";
        }

        return "GREEN";
    }

    /// <summary>
    /// 正規化 Ph 1 ~ Ph 12 的完成度與狀態色碼 (防止色碼直接顯示為亂碼文字)
    /// </summary>
    public PhaseIndicatorDto NormalizePhaseIndicator(int phaseNumber, int percentCompl, string rawColor)
    {
        PhaseIndicatorDto indicator = new PhaseIndicatorDto();
        indicator.PhaseNumber = phaseNumber;
        indicator.PhaseLabel = "Ph " + phaseNumber.ToString();
        indicator.PercentCompl = (int)ClampPercent(percentCompl);
        indicator.RawStatusColor = rawColor ?? "";

        string c = (rawColor ?? "").Trim().ToUpperInvariant();
        if (c.Contains("FF0000") || c.Contains("F56C6C") || c.Contains("DC2626") || c.Contains("E53935") || c == "RED" || c == "紅" || c == "危險" || c == "DELAYED")
        {
            indicator.NormalizedLight = "RED";
            indicator.DisplayHexColor = "#EF4444";
        }
        else if (c.Contains("FFD800") || c.Contains("FFFF00") || c.Contains("E6A23C") || c.Contains("F59E0B") || c.Contains("FFA500") || c == "YELLOW" || c == "AMBER" || c == "黃" || c == "注意")
        {
            indicator.NormalizedLight = "YELLOW";
            indicator.DisplayHexColor = "#F59E0B";
        }
        else if (c.Contains("00FF00") || c.Contains("008000") || c.Contains("67C23A") || c.Contains("10B981") || c.Contains("22C55E") || c == "GREEN" || c == "綠" || c == "正常")
        {
            indicator.NormalizedLight = "GREEN";
            indicator.DisplayHexColor = "#10B981";
        }
        else if (indicator.PercentCompl >= 100)
        {
            indicator.NormalizedLight = "GREEN";
            indicator.DisplayHexColor = "#10B981";
        }
        else if (indicator.PercentCompl > 0)
        {
            // 若有色碼為合法 Hex 但未命中上述特定色，保留原色碼並標為 GREEN
            if (c.StartsWith("#") && (c.Length == 7 || c.Length == 4))
            {
                indicator.NormalizedLight = "GREEN";
                indicator.DisplayHexColor = c;
            }
            else
            {
                indicator.NormalizedLight = "GREEN";
                indicator.DisplayHexColor = "#3B82F6";
            }
        }
        else
        {
            indicator.NormalizedLight = "GRAY";
            indicator.DisplayHexColor = "#94A3B8";
        }

        return indicator;
    }

    /// <summary>
    /// 判斷任務是否已完成
    /// </summary>
    public static bool IsActivityCompleted(ActivityRecord act)
    {
        if (act == null) return false;
        if (act.PercentCompl >= 100.0) return true;
        string st = (act.State ?? "").Trim().ToLowerInvariant();
        string status = (act.Status ?? "").Trim().ToLowerInvariant();
        return st == "complete" || st == "completed" || st == "closed" ||
               status == "complete" || status == "completed" || status == "closed";
    }

    /// <summary>
    /// 判斷任務是否進行中
    /// </summary>
    public static bool IsStatusInProgress(ActivityRecord act)
    {
        if (act == null) return false;
        string st = (act.State ?? "").Trim().ToLowerInvariant();
        string status = (act.Status ?? "").Trim().ToLowerInvariant();
        return st == "active" || st == "in progress" || status == "in_progress" || status == "active";
    }

    /// <summary>
    /// 判斷未完成任務是否已逾期
    /// </summary>
    public static bool IsActivityOverdue(ActivityRecord act, System.DateTime asOfDate)
    {
        if (act == null) return false;
        if (act.SchedDue.HasValue && act.SchedDue.Value.Date < asOfDate.Date)
        {
            return true;
        }
        if (act.DaysRemaining.HasValue && act.DaysRemaining.Value < 0)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// 根據排程起訖日線性計算時間軸應有進度基準 (%)
    /// </summary>
    public static double ComputeLinearExpectedProgress(
        System.DateTime? schedStart,
        System.DateTime? schedDue,
        System.DateTime asOfDate,
        double fallbackActual,
        string state
    )
    {
        if (string.Equals(state, "closed", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(state, "Completed", System.StringComparison.OrdinalIgnoreCase))
        {
            return 100.0;
        }
        if (!schedStart.HasValue || !schedDue.HasValue)
        {
            return fallbackActual;
        }
        if (asOfDate.Date <= schedStart.Value.Date)
        {
            return 0.0;
        }
        if (asOfDate.Date >= schedDue.Value.Date)
        {
            return 100.0;
        }
        double totalDays = (schedDue.Value.Date - schedStart.Value.Date).TotalDays;
        if (totalDays <= 0)
        {
            return 100.0;
        }
        double elapsedDays = (asOfDate.Date - schedStart.Value.Date).TotalDays;
        return ClampPercent((elapsedDays / totalDays) * 100.0);
    }

    public static double ClampPercent(double val)
    {
        if (double.IsNaN(val) || double.IsInfinity(val)) return 0.0;
        if (val < 0.0) return 0.0;
        if (val > 100.0) return 100.0;
        return val;
    }

    public static double SanitizeDouble(double val, double fallback)
    {
        if (double.IsNaN(val) || double.IsInfinity(val)) return fallback;
        return val;
    }

    public static string MapHealthToRagStatus(string healthStatus)
    {
        if (healthStatus == "RED") return "Red";
        if (healthStatus == "YELLOW") return "Amber";
        return "Green";
    }

    public static string FormatDate(System.DateTime? dt)
    {
        if (!dt.HasValue) return "";
        return dt.Value.ToString("yyyy-MM-dd");
    }
}

/// <summary>
/// WBS 階段進度達成率、樹狀結構與時程偏差分析服務
/// </summary>
public class WbsStageAnalyzer : IWbsStageAnalyzer
{
    /// <summary>
    /// 自然排序比較函式：優先提取前綴數值進行升冪比較 (如 "10 啟動階段" < "20 需求分析" < "60 系統上線")
    /// </summary>
    public static int CompareStageNamesNatural(string a, string b)
    {
        string s1 = (a ?? "").Trim();
        string s2 = (b ?? "").Trim();
        if (s1 == s2) return 0;
        if (string.IsNullOrEmpty(s1)) return -1;
        if (string.IsNullOrEmpty(s2)) return 1;

        // 提取開頭連續數字
        int num1 = ExtractLeadingInt(s1);
        int num2 = ExtractLeadingInt(s2);
        if (num1 != -1 && num2 != -1 && num1 != num2)
        {
            return num1.CompareTo(num2);
        }

        return string.Compare(s1, s2, System.StringComparison.OrdinalIgnoreCase);
    }

    private static int ExtractLeadingInt(string s)
    {
        int i = 0;
        while (i < s.Length && char.IsDigit(s[i])) i++;
        if (i > 0)
        {
            int val;
            if (int.TryParse(s.Substring(0, i), out val)) return val;
        }
        return -1;
    }

    private readonly IProjectHealthCalculator _healthCalculator;

    public WbsStageAnalyzer(IProjectHealthCalculator healthCalculator)
    {
        this._healthCalculator = healthCalculator;
    }

    /// <summary>
    /// 提取 Project 主檔上之 Ph 1 ~ Ph 12 階段進度與狀態燈號
    /// </summary>
    public System.Collections.Generic.List<PhaseIndicatorDto> ExtractPhases1To12(ProjectRecord proj)
    {
        System.Collections.Generic.List<PhaseIndicatorDto> list = new System.Collections.Generic.List<PhaseIndicatorDto>();
        if (proj == null) return list;

        for (int i = 0; i < 12; i++)
        {
            int pct = (proj.PhasePercentCompl != null && i < proj.PhasePercentCompl.Length) ? proj.PhasePercentCompl[i] : 0;
            string col = (proj.PhaseStatusColor != null && i < proj.PhaseStatusColor.Length) ? proj.PhaseStatusColor[i] : "";
            list.Add(this._healthCalculator.NormalizePhaseIndicator(i + 1, pct, col));
        }
        return list;
    }

    /// <summary>
    /// 分析專案第一階主階段 (Main Stages: parent_wbs_id == rootWbsId) 之達成率與時程偏差 (自然升冪排序)
    /// </summary>
    public System.Collections.Generic.List<WbsStageAnalyticsDto> AnalyzeMainStages(
        string rootWbsId,
        System.Collections.Generic.List<WbsRecord> allWbs,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    )
    {
        System.Collections.Generic.List<WbsStageAnalyticsDto> fullTree = BuildWbsTree(rootWbsId, allWbs, activities, asOfDate);
        System.Collections.Generic.List<WbsStageAnalyticsDto> stages;
        // 若 fullTree 只有一個 Root WBS 節點且包含子節點，回傳其第一層主階段子節點
        if (fullTree.Count == 1 && fullTree[0].Children != null && fullTree[0].Children.Count > 0)
        {
            stages = fullTree[0].Children;
        }
        else
        {
            stages = fullTree;
        }

        // 依據使用者規範：嚴格按階段名稱 (StageName) 升冪 (如 10 啟動階段 -> 20 需求分析 -> 60 系統上線)
        stages.Sort(delegate(WbsStageAnalyticsDto a, WbsStageAnalyticsDto b)
        {
            return CompareStageNamesNatural(a.StageName, b.StageName);
        });

        return stages;
    }

    /// <summary>
    /// 建構完整 WBS 遞迴樹狀分析結構，計算每個階段之達成率、應有進度、時程偏差天數與下轄任務狀態
    /// </summary>
    public System.Collections.Generic.List<WbsStageAnalyticsDto> BuildWbsTree(
        string rootWbsId,
        System.Collections.Generic.List<WbsRecord> allWbs,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    )
    {
        System.Collections.Generic.List<WbsStageAnalyticsDto> roots = new System.Collections.Generic.List<WbsStageAnalyticsDto>();
        if (allWbs == null || allWbs.Count == 0)
        {
            return roots;
        }

        // 建立 WBS ID 映射表與父子關係表
        System.Collections.Generic.Dictionary<string, WbsStageAnalyticsDto> nodeMap =
            new System.Collections.Generic.Dictionary<string, WbsStageAnalyticsDto>();
        System.Collections.Generic.Dictionary<string, WbsRecord> rawMap =
            new System.Collections.Generic.Dictionary<string, WbsRecord>();

        for (int i = 0; i < allWbs.Count; i++)
        {
            WbsRecord w = allWbs[i];
            if (w == null || string.IsNullOrEmpty(w.Id)) continue;
            rawMap[w.Id] = w;
            nodeMap[w.Id] = CreateStageNode(w, asOfDate);
        }

        // 組裝父子樹狀階層
        System.Collections.Generic.HashSet<string> childAttached = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < allWbs.Count; i++)
        {
            WbsRecord w = allWbs[i];
            if (w == null || string.IsNullOrEmpty(w.Id)) continue;
            WbsStageAnalyticsDto current = nodeMap[w.Id];

            if (!string.IsNullOrEmpty(w.ParentWbsId) && nodeMap.ContainsKey(w.ParentWbsId) && w.ParentWbsId != w.Id)
            {
                nodeMap[w.ParentWbsId].Children.Add(current);
                childAttached.Add(w.Id);
            }
        }

        // 找出根節點
        if (!string.IsNullOrEmpty(rootWbsId) && nodeMap.ContainsKey(rootWbsId))
        {
            roots.Add(nodeMap[rootWbsId]);
        }
        else
        {
            for (int i = 0; i < allWbs.Count; i++)
            {
                WbsRecord w = allWbs[i];
                if (w != null && !string.IsNullOrEmpty(w.Id) && !childAttached.Contains(w.Id))
                {
                    roots.Add(nodeMap[w.Id]);
                }
            }
        }

        // 將 Activity2 掛載統計至所屬 WBS 節點，並由下而上彙總任務計數
        System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<ActivityRecord>> actsByWbs =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<ActivityRecord>>();

        if (activities != null)
        {
            for (int i = 0; i < activities.Count; i++)
            {
                ActivityRecord act = activities[i];
                if (act == null) continue;
                string targetWbsId = !string.IsNullOrEmpty(act.ParentWbsId) && nodeMap.ContainsKey(act.ParentWbsId)
                    ? act.ParentWbsId
                    : (roots.Count > 0 ? roots[0].WbsId : "");

                if (!string.IsNullOrEmpty(targetWbsId))
                {
                    if (!actsByWbs.ContainsKey(targetWbsId))
                    {
                        actsByWbs[targetWbsId] = new System.Collections.Generic.List<ActivityRecord>();
                    }
                    actsByWbs[targetWbsId].Add(act);
                }
            }
        }

        // 遞迴計算層級、任務統計與健康度燈號
        for (int i = 0; i < roots.Count; i++)
        {
            RollupStageMetricsRecursive(roots[i], 0, actsByWbs, asOfDate);
        }

        return roots;
    }

    private WbsStageAnalyticsDto CreateStageNode(WbsRecord w, System.DateTime asOfDate)
    {
        WbsStageAnalyticsDto dto = new WbsStageAnalyticsDto();
        dto.WbsId = w.Id ?? "";
        dto.ParentWbsId = w.ParentWbsId ?? "";
        dto.WbsCode = w.WbsIndex ?? "";
        dto.StageName = w.Name ?? "";
        dto.Classification = string.IsNullOrEmpty(w.Classification) ? "Phase" : w.Classification;
        dto.ActualCompletion = System.Math.Round(ProjectHealthCalculator.ClampPercent(w.RollupPercentCompl), 1);
        dto.ExpectedCompletion = System.Math.Round(
            ProjectHealthCalculator.ComputeLinearExpectedProgress(
                w.SchedStart,
                w.SchedDue,
                asOfDate,
                dto.ActualCompletion,
                w.RollupStatus
            ),
            1
        );
        dto.CompletionVariance = System.Math.Round(dto.ActualCompletion - dto.ExpectedCompletion, 1);

        // 計算階段時程偏差天數 (ScheduleVarianceDays)
        int varDays = 0;
        if (w.SchedDue.HasValue)
        {
            if (dto.ActualCompletion < 100.0 && asOfDate.Date > w.SchedDue.Value.Date)
            {
                varDays = (int)(asOfDate.Date - w.SchedDue.Value.Date).TotalDays;
            }
        }
        dto.ScheduleVarianceDays = varDays;

        dto.SchedStart = ProjectHealthCalculator.FormatDate(w.SchedStart);
        dto.SchedDue = ProjectHealthCalculator.FormatDate(w.SchedDue);
        dto.ActStart = ProjectHealthCalculator.FormatDate(w.ActStart);
        dto.Ev = System.Math.Round(w.EarnedValue, 2);
        dto.Pv = System.Math.Round(w.PlannedValue, 2);
        dto.Ac = System.Math.Round(w.ActualWork, 2);
        dto.Sv = System.Math.Round(w.ScheduleVariance != 0 ? w.ScheduleVariance : (dto.Ev - dto.Pv), 2);
        dto.Cv = System.Math.Round(w.CostVariance != 0 ? w.CostVariance : (dto.Ev - dto.Ac), 2);

        double spi = w.Spi.HasValue && w.Spi.Value > 0
            ? w.Spi.Value
            : (dto.Pv > 0 ? dto.Ev / dto.Pv : (dto.ExpectedCompletion > 0 ? dto.ActualCompletion / dto.ExpectedCompletion : 1.0));
        double cpi = w.Cpi.HasValue && w.Cpi.Value > 0
            ? w.Cpi.Value
            : (dto.Ac > 0 && dto.Ev > 0 ? dto.Ev / dto.Ac : 1.0);

        dto.Spi = System.Math.Round(ProjectHealthCalculator.SanitizeDouble(spi, 1.0), 2);
        dto.Cpi = System.Math.Round(ProjectHealthCalculator.SanitizeDouble(cpi, 1.0), 2);
        dto.RollupStatus = string.IsNullOrEmpty(w.RollupStatus)
            ? (dto.ActualCompletion >= 100.0 ? "Completed" : (dto.ActualCompletion > 0 ? "Active" : "Pending"))
            : w.RollupStatus;

        return dto;
    }

    private void RollupStageMetricsRecursive(
        WbsStageAnalyticsDto node,
        int level,
        System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<ActivityRecord>> actsByWbs,
        System.DateTime asOfDate
    )
    {
        node.Level = level;
        int total = 0;
        int completed = 0;
        int inProg = 0;
        int notStarted = 0;
        int overdue = 0;
        int critOverdue = 0;

        // 1. 直接掛載於此 WBS 的任務 (扣除 is_milestone 任務)
        if (actsByWbs.ContainsKey(node.WbsId))
        {
            System.Collections.Generic.List<ActivityRecord> directActs = actsByWbs[node.WbsId];
            for (int i = 0; i < directActs.Count; i++)
            {
                ActivityRecord act = directActs[i];
                if (act == null || act.IsMilestone) continue;

                total++;
                bool isDone = ProjectHealthCalculator.IsActivityCompleted(act);
                bool isOvd = !isDone && ProjectHealthCalculator.IsActivityOverdue(act, asOfDate);

                if (isDone)
                {
                    completed++;
                }
                else
                {
                    if (isOvd)
                    {
                        overdue++;
                        if (act.IsCritical) critOverdue++;
                    }
                    if (act.PercentCompl > 0 || ProjectHealthCalculator.IsStatusInProgress(act))
                    {
                        inProg++;
                    }
                    else
                    {
                        notStarted++;
                    }
                }
            }
        }

        // 2. 子 WBS 節點遞迴累加
        for (int i = 0; i < node.Children.Count; i++)
        {
            WbsStageAnalyticsDto child = node.Children[i];
            RollupStageMetricsRecursive(child, level + 1, actsByWbs, asOfDate);
            total += child.TotalTasks;
            completed += child.CompletedTasks;
            inProg += child.InProgressTasks;
            notStarted += child.NotStartedTasks;
            overdue += child.OverdueTasks;
            if (child.ScheduleVarianceDays > node.ScheduleVarianceDays)
            {
                node.ScheduleVarianceDays = child.ScheduleVarianceDays;
            }
        }

        node.TotalTasks = total;
        node.CompletedTasks = completed;
        node.InProgressTasks = inProg;
        node.NotStartedTasks = notStarted;
        node.OverdueTasks = overdue;

        double gap = node.ExpectedCompletion - node.ActualCompletion;
        node.HealthLight = this._healthCalculator.DetermineHealthLight(
            node.TotalTasks,
            node.OverdueTasks,
            critOverdue,
            0,
            gap,
            node.Spi,
            node.ScheduleVarianceDays
        );
        node.RagStatus = ProjectHealthCalculator.MapHealthToRagStatus(node.HealthLight);
    }
}

/// <summary>
/// 專案成員 (Assignee) 任務負荷、完成狀態與工時回報統計服務
/// </summary>
public class WorkloadAggregator : IWorkloadAggregator
{
    /// <summary>
    /// 依指派成員 (Assignee) 分組統計各狀態任務數、完成率、逾期率與預估/實際工時負荷 (無額外工時回報表時之回退相容介面)
    /// </summary>
    public System.Collections.Generic.List<AssigneeWorkloadDto> AggregateByAssignee(
        System.Collections.Generic.List<ActivityRecord> activities,
        System.DateTime asOfDate
    )
    {
        return AggregateByAssigneeWithWorkTime(null, activities, null, asOfDate);
    }

    /// <summary>
    /// 整合專案清單、Activity2 任務與 workingtime_record 工時回報記錄，統計各成員任務負荷及跨專案工時/工天回報明細
    /// </summary>
    public System.Collections.Generic.List<AssigneeWorkloadDto> AggregateByAssigneeWithWorkTime(
        System.Collections.Generic.List<ProjectRecord> projects,
        System.Collections.Generic.List<ActivityRecord> activities,
        System.Collections.Generic.List<WorkTimeRecordEntry> workTimeRecords,
        System.DateTime asOfDate
    )
    {
        System.Collections.Generic.List<AssigneeWorkloadDto> result =
            new System.Collections.Generic.List<AssigneeWorkloadDto>();

        // 建立專案編號與專案 GUID 之映射字典 (供組裝各專案工時回報明細與開啟 Aras 專案畫面)
        System.Collections.Generic.Dictionary<int, ProjectRecord> projByNum =
            new System.Collections.Generic.Dictionary<int, ProjectRecord>();
        System.Collections.Generic.Dictionary<string, ProjectRecord> projById =
            new System.Collections.Generic.Dictionary<string, ProjectRecord>(System.StringComparer.OrdinalIgnoreCase);

        if (projects != null)
        {
            for (int i = 0; i < projects.Count; i++)
            {
                ProjectRecord pr = projects[i];
                if (pr == null) continue;
                if (pr.ProjNum > 0 && !projByNum.ContainsKey(pr.ProjNum))
                {
                    projByNum[pr.ProjNum] = pr;
                }
                if (!string.IsNullOrEmpty(pr.Id) && !projById.ContainsKey(pr.Id))
                {
                    projById[pr.Id] = pr;
                }
            }
        }

        System.Collections.Generic.Dictionary<string, AssigneeWorkloadDto> map =
            new System.Collections.Generic.Dictionary<string, AssigneeWorkloadDto>(System.StringComparer.OrdinalIgnoreCase);
        // 姓名反查 Key，避免 workingtime_record 與 Activity2 使用不同 Identity ID 但同一姓名時分裂
        System.Collections.Generic.Dictionary<string, string> nameToKeyMap =
            new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
        System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<int>> projSetMap =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<int>>(System.StringComparer.OrdinalIgnoreCase);

        // 記錄每位成員在各專案由 Activity2 任務滾算之實報工時 (當該成員無 workingtime_record 時作為回退明細)
        System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>> actWorkBreakdownMap =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>>(System.StringComparer.OrdinalIgnoreCase);

        if (activities != null)
        {
            for (int i = 0; i < activities.Count; i++)
            {
                ActivityRecord act = activities[i];
                // 扣除里程碑任務 (is_milestone == '1') 忽略不計，僅統計實際工作任務之指派成員
                if (act == null || act.IsMilestone) continue;

                string assigneeId = string.IsNullOrEmpty(act.AssigneeId) ? "UNASSIGNED" : act.AssigneeId.Trim();
                string assigneeName = string.IsNullOrEmpty(act.AssigneeName)
                    ? (assigneeId == "UNASSIGNED" ? "未指派成員" : assigneeId)
                    : act.AssigneeName.Trim();

                if (!map.ContainsKey(assigneeId))
                {
                    AssigneeWorkloadDto item = new AssigneeWorkloadDto();
                    item.AssigneeId = assigneeId;
                    item.AssigneeName = assigneeName;
                    map[assigneeId] = item;
                    projSetMap[assigneeId] = new System.Collections.Generic.HashSet<int>();
                    actWorkBreakdownMap[assigneeId] = new System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>();
                    if (!string.IsNullOrEmpty(assigneeName) && !nameToKeyMap.ContainsKey(assigneeName))
                    {
                        nameToKeyMap[assigneeName] = assigneeId;
                    }
                }

                AssigneeWorkloadDto dto = map[assigneeId];
                if (act.ProjNum > 0)
                {
                    projSetMap[assigneeId].Add(act.ProjNum);
                }

                dto.TotalTasks++;
                if (act.IsCritical)
                {
                    dto.CriticalTasks++;
                }

                bool isDone = ProjectHealthCalculator.IsActivityCompleted(act);
                bool isOverdue = !isDone && ProjectHealthCalculator.IsActivityOverdue(act, asOfDate);

                if (isDone)
                {
                    dto.CompletedTasks++;
                }
                else
                {
                    if (isOverdue)
                    {
                        dto.OverdueTasks++;
                    }
                    if (act.PercentCompl > 0 || ProjectHealthCalculator.IsStatusInProgress(act))
                    {
                        dto.InProgressTasks++;
                    }
                    else
                    {
                        dto.NotStartedTasks++;
                    }
                }

                dto.TotalEstHours += act.WorkEst;
                dto.TotalActualHours += act.ActualWork;
                if (!isDone && act.WorkEst > 0)
                {
                    double remainRatio = (100.0 - ProjectHealthCalculator.ClampPercent(act.PercentCompl)) / 100.0;
                    dto.RemainingEstHours += act.WorkEst * remainRatio;
                }

                // 累計該成員在該專案之 Activity2 實報工時明細
                if (act.ProjNum > 0 && act.ActualWork > 0)
                {
                    System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto> pMap = actWorkBreakdownMap[assigneeId];
                    if (!pMap.ContainsKey(act.ProjNum))
                    {
                        ProjectRecord pr = projByNum.ContainsKey(act.ProjNum) ? projByNum[act.ProjNum] : null;
                        ProjectWorkTimeBreakdownDto bDto = new ProjectWorkTimeBreakdownDto();
                        bDto.ProjNum = act.ProjNum;
                        bDto.ProjectId = pr != null ? (pr.Id ?? "") : "";
                        bDto.ProjectName = pr != null ? (pr.Name ?? ("專案 " + act.ProjNum.ToString())) : ("專案 " + act.ProjNum.ToString());
                        bDto.ReportedHours = 0.0;
                        bDto.RecordCount = 0;
                        pMap[act.ProjNum] = bDto;
                    }
                    pMap[act.ProjNum].ReportedHours += act.ActualWork;
                    pMap[act.ProjNum].RecordCount++;
                }
            }
        }

        // 聚合 workingtime_record 工時回報記錄，並記錄哪些專案已有 workingtime_record 實體回報
        System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>> wtBreakdownMap =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>>(System.StringComparer.OrdinalIgnoreCase);
        System.Collections.Generic.HashSet<int> projectsWithWtRecords =
            new System.Collections.Generic.HashSet<int>();

        if (workTimeRecords != null && workTimeRecords.Count > 0)
        {
            for (int i = 0; i < workTimeRecords.Count; i++)
            {
                WorkTimeRecordEntry wt = workTimeRecords[i];
                if (wt == null || wt.WorkHours <= 0) continue;

                string memberId = (wt.MemberId ?? "").Trim();
                string memberName = (wt.MemberName ?? "").Trim();
                if (string.IsNullOrEmpty(memberId) && string.IsNullOrEmpty(memberName)) continue;

                string targetKey = memberId;
                if (string.IsNullOrEmpty(targetKey) || !map.ContainsKey(targetKey))
                {
                    if (!string.IsNullOrEmpty(memberName) && nameToKeyMap.ContainsKey(memberName))
                    {
                        targetKey = nameToKeyMap[memberName];
                    }
                    else if (string.IsNullOrEmpty(targetKey))
                    {
                        targetKey = memberName;
                    }
                }

                if (!map.ContainsKey(targetKey))
                {
                    AssigneeWorkloadDto newMember = new AssigneeWorkloadDto();
                    newMember.AssigneeId = targetKey;
                    newMember.AssigneeName = string.IsNullOrEmpty(memberName) ? targetKey : memberName;
                    map[targetKey] = newMember;
                    projSetMap[targetKey] = new System.Collections.Generic.HashSet<int>();
                    actWorkBreakdownMap[targetKey] = new System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>();
                    if (!string.IsNullOrEmpty(newMember.AssigneeName) && !nameToKeyMap.ContainsKey(newMember.AssigneeName))
                    {
                        nameToKeyMap[newMember.AssigneeName] = targetKey;
                    }
                }

                if (!wtBreakdownMap.ContainsKey(targetKey))
                {
                    wtBreakdownMap[targetKey] = new System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>();
                }

                int pNum = wt.ProjNum;
                string pId = wt.ProjectId ?? "";
                string pName = wt.ProjectName ?? "";
                if (pNum <= 0 && !string.IsNullOrEmpty(pId) && projById.ContainsKey(pId))
                {
                    pNum = projById[pId].ProjNum;
                    pName = projById[pId].Name;
                }
                else if (pNum > 0 && projByNum.ContainsKey(pNum))
                {
                    if (string.IsNullOrEmpty(pId)) pId = projByNum[pNum].Id;
                    if (string.IsNullOrEmpty(pName)) pName = projByNum[pNum].Name;
                }

                if (pNum > 0)
                {
                    projectsWithWtRecords.Add(pNum);
                    projSetMap[targetKey].Add(pNum);
                    System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto> mProjMap = wtBreakdownMap[targetKey];
                    if (!mProjMap.ContainsKey(pNum))
                    {
                        ProjectWorkTimeBreakdownDto bDto = new ProjectWorkTimeBreakdownDto();
                        bDto.ProjNum = pNum;
                        bDto.ProjectId = pId;
                        bDto.ProjectName = string.IsNullOrEmpty(pName) ? ("專案 " + pNum.ToString()) : pName;
                        bDto.ReportedHours = 0.0;
                        bDto.RecordCount = 0;
                        mProjMap[pNum] = bDto;
                    }
                    mProjMap[pNum].ReportedHours += wt.WorkHours;
                    mProjMap[pNum].RecordCount++;
                }
            }
        }

        foreach (System.Collections.Generic.KeyValuePair<string, AssigneeWorkloadDto> kv in map)
        {
            string key = kv.Key;
            AssigneeWorkloadDto dto = kv.Value;
            dto.ProjectCount = projSetMap[key].Count;
            dto.TotalEstHours = System.Math.Round(dto.TotalEstHours, 1);
            dto.TotalActualHours = System.Math.Round(dto.TotalActualHours, 1);
            dto.RemainingEstHours = System.Math.Round(dto.RemainingEstHours, 1);

            // 組裝該成員各專案工時回報明細：
            // 1. 優先放入該成員於 workingtime_record 實際回報之各專案工時。
            // 2. 針對完全無 workingtime_record 紀錄之專案 (即 !projectsWithWtRecords.Contains(pNum))，才回退取 Activity2 實報工時明細，
            //    防止某專案已有 workingtime_record 時，將他人回報在任務上的 rollup_actual_work 重複冠給未報工的任務指派人。
            System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto> mergedBreakdown =
                new System.Collections.Generic.Dictionary<int, ProjectWorkTimeBreakdownDto>();

            if (wtBreakdownMap.ContainsKey(key))
            {
                foreach (System.Collections.Generic.KeyValuePair<int, ProjectWorkTimeBreakdownDto> wtKv in wtBreakdownMap[key])
                {
                    mergedBreakdown[wtKv.Key] = wtKv.Value;
                }
            }
            if (actWorkBreakdownMap.ContainsKey(key))
            {
                foreach (System.Collections.Generic.KeyValuePair<int, ProjectWorkTimeBreakdownDto> actKv in actWorkBreakdownMap[key])
                {
                    if (!projectsWithWtRecords.Contains(actKv.Key) && !mergedBreakdown.ContainsKey(actKv.Key))
                    {
                        mergedBreakdown[actKv.Key] = actKv.Value;
                    }
                }
            }

            double totalReportedHrs = 0.0;
            if (mergedBreakdown.Count > 0)
            {
                foreach (System.Collections.Generic.KeyValuePair<int, ProjectWorkTimeBreakdownDto> bKv in mergedBreakdown)
                {
                    ProjectWorkTimeBreakdownDto bItem = bKv.Value;
                    bItem.ReportedHours = System.Math.Round(bItem.ReportedHours, 1);
                    bItem.ReportedDays = System.Math.Round(bItem.ReportedHours / 8.0, 2, System.MidpointRounding.AwayFromZero);
                    totalReportedHrs += bItem.ReportedHours;
                    dto.ProjectWorkTimeBreakdowns.Add(bItem);
                }
                // 按該專案回報工時降冪排序
                dto.ProjectWorkTimeBreakdowns.Sort(delegate(ProjectWorkTimeBreakdownDto x, ProjectWorkTimeBreakdownDto y)
                {
                    int cmp = y.ReportedHours.CompareTo(x.ReportedHours);
                    if (cmp != 0) return cmp;
                    return y.ProjNum.CompareTo(x.ProjNum);
                });
            }
            else if (projectsWithWtRecords.Count == 0 && dto.TotalActualHours > 0)
            {
                totalReportedHrs = dto.TotalActualHours;
            }

            dto.ReportedWorkHours = System.Math.Round(totalReportedHrs, 1);
            dto.ReportedWorkDays = System.Math.Round(dto.ReportedWorkHours / 8.0, 2, System.MidpointRounding.AwayFromZero);
            // 若該專案已有 workingtime_record，使 TotalActualHours 與實際回報工時一致，避免前端顯示矛盾
            if (projectsWithWtRecords.Count > 0 || dto.TotalActualHours <= 0)
            {
                dto.TotalActualHours = dto.ReportedWorkHours;
            }

            dto.CompletionRate = dto.TotalTasks > 0
                ? System.Math.Round(((double)dto.CompletedTasks / (double)dto.TotalTasks) * 100.0, 1)
                : 0.0;
            dto.OverdueRate = dto.TotalTasks > 0
                ? System.Math.Round(((double)dto.OverdueTasks / (double)dto.TotalTasks) * 100.0, 1)
                : 0.0;

            int activeBacklog = dto.InProgressTasks + dto.NotStartedTasks;
            if (dto.OverdueTasks >= 3 || activeBacklog >= 10 || dto.RemainingEstHours >= 120.0)
            {
                dto.LoadLevel = "OVERLOAD";
            }
            else if (dto.OverdueTasks >= 1 || activeBacklog >= 6 || dto.RemainingEstHours >= 60.0)
            {
                dto.LoadLevel = "HIGH";
            }
            else if (activeBacklog >= 2 || dto.RemainingEstHours >= 16.0)
            {
                dto.LoadLevel = "NORMAL";
            }
            else
            {
                dto.LoadLevel = "LOW";
            }

            result.Add(dto);
        }

        // 依逾期任務數降冪、總任務數降冪、工時回報總值降冪排序
        result.Sort(delegate(AssigneeWorkloadDto a, AssigneeWorkloadDto b)
        {
            int cmp = b.OverdueTasks.CompareTo(a.OverdueTasks);
            if (cmp != 0) return cmp;
            int tCmp = b.TotalTasks.CompareTo(a.TotalTasks);
            if (tCmp != 0) return tCmp;
            return b.ReportedWorkHours.CompareTo(a.ReportedWorkHours);
        });

        return result;
    }
}

// ============================================================================
// 資料存取儲存庫實作 (Aras IOM / AML 資料查詢與 SQL 防注入保護)
// ============================================================================

/// <summary>
/// Aras Innovator 12 SP9 專案資料存取儲存庫
/// </summary>
public class ArasProjectRepository : IProjectRepository
{
    /// <summary>
    /// 正規化執行團隊代碼：支援雙參數無序傳入與 BDM 團隊 GUID 映射字典
    /// 精確歸納至 TPS, ICS, PMO, SUS, SHS，無法對應者歸為 Other
    /// </summary>
    public static string NormalizeTeamCode(string teamName, string teamId)
    {
        string s1 = (teamName ?? "").Trim();
        string s2 = (teamId ?? "").Trim();
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return "Other";

        string u1 = s1.ToUpperInvariant();
        string u2 = s2.ToUpperInvariant();

        // 1. 比對已知 BDM 團隊 GUID
        if (u1 == "604F804DDA84451CA3B6CB54CD905BC9" || u2 == "604F804DDA84451CA3B6CB54CD905BC9") return "TPS";
        if (u1 == "0DE0880740CF41E68518D86891A9B83A" || u2 == "0DE0880740CF41E68518D86891A9B83A") return "ICS";
        if (u1 == "CDE4225D27224672B7CDDD497486C5AA" || u2 == "CDE4225D27224672B7CDDD497486C5AA") return "PMO";
        if (u1 == "ABBACF8E3BEB4D87AFFE86D1608BA5E3" || u2 == "ABBACF8E3BEB4D87AFFE86D1608BA5E3") return "SUS";
        if (u1 == "BF5B92B912DD4865966731F946091ABA" || u2 == "BF5B92B912DD4865966731F946091ABA") return "SHS";

        // 2. 比對文字代碼
        string combined = u1 + " " + u2;
        if (combined.Contains("TPS")) return "TPS";
        if (combined.Contains("ICS")) return "ICS";
        if (combined.Contains("PMO")) return "PMO";
        if (combined.Contains("SUS")) return "SUS";
        if (combined.Contains("SHS")) return "SHS";
        return "Other";
    }

    /// <summary>
    /// 依據使用者團隊名稱與 value_score 建構使用者權限上下文 (供實機與單元測試共用)
    /// 規則：
    /// 1. 若 user.team_id.keyed_name 為 TPS / SUS / SHS / ICS，則 IsManagedExecTeam = true，預設篩選條件加上該執行團隊 (DefaultTeamFilter = TeamCode)。
    /// 2. 若符合上述執行團隊，且 user.value_score 不等於 V9 且不等於 V10，則 IsTeamRestricted = true (限制查詢其他執行團隊)。
    /// </summary>
    public static UserContextDto BuildUserContextFromFields(
        string userId,
        string loginName,
        string userName,
        string teamId,
        string teamKeyedName,
        string valueScore
    )
    {
        UserContextDto ctx = new UserContextDto();
        ctx.UserId = (userId ?? "").Trim();
        ctx.LoginName = (loginName ?? "").Trim();
        ctx.UserName = (userName ?? "").Trim();
        ctx.TeamId = (teamId ?? "").Trim();
        ctx.RawTeamKeyedName = (teamKeyedName ?? "").Trim();
        ctx.ValueScore = (valueScore ?? "").Trim().ToUpperInvariant();

        string normTeam = NormalizeTeamCode(ctx.RawTeamKeyedName, ctx.TeamId);
        // 若 RawTeamKeyedName 本身就是非五大團隊的代碼（如 BCO, WHS），保留原名稱但非五大團隊
        ctx.TeamCode = normTeam;

        bool isFourManagedTeam =
            string.Equals(normTeam, "TPS", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normTeam, "SUS", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normTeam, "SHS", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normTeam, "ICS", System.StringComparison.OrdinalIgnoreCase);

        bool isV9OrV10 =
            string.Equals(ctx.ValueScore, "V9", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ctx.ValueScore, "V10", System.StringComparison.OrdinalIgnoreCase);

        ctx.IsManagedExecTeam = isFourManagedTeam;
        ctx.IsHighPrivilegeScore = isV9OrV10;
        ctx.DefaultTeamFilter = isFourManagedTeam ? normTeam : "ALL";
        ctx.IsTeamRestricted = isFourManagedTeam && !isV9OrV10;

        return ctx;
    }

    /// <summary>
    /// 預讀當前登入 Aras 使用者之 team_id.keyed_name 與 value_score 欄位
    /// </summary>
    public UserContextDto GetCurrentUserContext()
    {
        if (this._inn == null)
        {
            return new UserContextDto();
        }

        try
        {
            string currentUserId = this._inn.getUserID();
            if (string.IsNullOrEmpty(currentUserId))
            {
                return new UserContextDto();
            }

            Item uQry = this._inn.newItem("User", "get");
            uQry.setID(SanitizeInput(currentUserId));
            uQry.setAttribute("select", "id,login_name,keyed_name,team_id,value_score");
            Item uRes = uQry.apply();
            if (uRes.isError() || uRes.getItemCount() <= 0)
            {
                return new UserContextDto();
            }

            Item uItem = uRes.getItemByIndex(0);
            string loginName = uItem.getProperty("login_name", "");
            string userName = uItem.getProperty("keyed_name", loginName);
            string teamId = uItem.getProperty("team_id", "");
            string teamKeyedName = uItem.getPropertyAttribute("team_id", "keyed_name", "");
            string valueScore = uItem.getProperty("value_score", "");

            // 若 team_id 有 GUID 但屬性 keyed_name 未附帶且不在預設字典內，查詢 Team ItemType 取得 keyed_name
            if (!string.IsNullOrEmpty(teamId) && string.IsNullOrEmpty(teamKeyedName))
            {
                string quickCheck = NormalizeTeamCode("", teamId);
                if (quickCheck != "Other")
                {
                    teamKeyedName = quickCheck;
                }
                else
                {
                    Item tQry = this._inn.newItem("Team", "get");
                    tQry.setID(SanitizeInput(teamId));
                    tQry.setAttribute("select", "id,name,keyed_name");
                    Item tRes = tQry.apply();
                    if (!tRes.isError() && tRes.getItemCount() > 0)
                    {
                        Item tItem = tRes.getItemByIndex(0);
                        teamKeyedName = tItem.getProperty("keyed_name", tItem.getProperty("name", ""));
                    }
                }
            }

            return BuildUserContextFromFields(currentUserId, loginName, userName, teamId, teamKeyedName, valueScore);
        }
        catch (System.Exception)
        {
            return new UserContextDto();
        }
    }

    private readonly Innovator _inn;

    public ArasProjectRepository(Innovator inn)
    {
        this._inn = inn;
    }

    /// <summary>
    /// 防注入安全轉義函式：將單引號轉義為雙單引號
    /// </summary>
    public static string SanitizeInput(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        return input.Replace("'", "''").Trim();
    }

    /// <summary>
    /// 依據篩選條件查詢 Project 清單 (包含 cn_* / bcs_* / Ph 1~12 客製屬性)
    /// </summary>
    public System.Collections.Generic.List<ProjectRecord> GetProjects(AnalyticsQueryDto query)
    {
        System.Collections.Generic.List<ProjectRecord> list = new System.Collections.Generic.List<ProjectRecord>();
        if (this._inn == null) return list;

        Item qry = this._inn.newItem("Project", "get");
        qry.setAttribute("select",
            "id,project_number,name,state,cn_project_type,classification,territory,cn_pj_mode,cn_customer,bcs_po_no," +
            "owned_by_id,managed_by_id,team_id,wbs_id," +
            "date_start_sched,date_due_sched,date_start_target,date_due_target,date_start_act,date_due_act," +
            "cn_init_plan_start,cn_init_plan_finish,cn_initial_comp,cn_closed_date," +
            "rollup_percent_compl,bcs_rollup_percent_compl,cn_wbs_compl,cn_plan_compl," +
            "bcs_project_status_label,bcs_project_status,bcs_project_compl_cate," +
            "cn_delay_days,cn_pending_days,cn_stall_reason,cn_pv,cn_ev,cn_ac,bcs_total_work_time,bcs_total_workingtime_record," +
            "cn_sv,cn_cv,cn_spi,cn_cpi,cn_exp_mandays,cn_wbs_rolwrkest,cn_remainder,cn_bug_imp_rate," +
            "percent_compl_1,status_1,percent_compl_2,status_2,percent_compl_3,status_3,percent_compl_4,status_4," +
            "percent_compl_5,status_5,percent_compl_6,status_6,percent_compl_7,status_7,percent_compl_8,status_8," +
            "percent_compl_9,status_9,percent_compl_10,status_10,percent_compl_11,status_11,percent_compl_12,status_12"
        );
        qry.setAttribute("orderBy", "project_number DESC");

        if (query != null)
        {
            if (!string.IsNullOrEmpty(query.StateFilter) &&
                !string.Equals(query.StateFilter, "ALL", System.StringComparison.OrdinalIgnoreCase))
            {
                qry.setProperty("state", SanitizeInput(query.StateFilter));
            }
            if (!string.IsNullOrEmpty(query.ProjectTypeFilter) &&
                !string.Equals(query.ProjectTypeFilter, "ALL", System.StringComparison.OrdinalIgnoreCase))
            {
                string[] typeParts = query.ProjectTypeFilter.Split(new char[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (typeParts.Length == 1)
                {
                    qry.setProperty("cn_project_type", SanitizeInput(typeParts[0]));
                }
                else if (typeParts.Length > 1)
                {
                    System.Collections.Generic.List<string> sanitizedTypes = new System.Collections.Generic.List<string>();
                    for (int t = 0; t < typeParts.Length; t++)
                    {
                        sanitizedTypes.Add("'" + SanitizeInput(typeParts[t]) + "'");
                    }
                    qry.setProperty("cn_project_type", string.Join(",", sanitizedTypes.ToArray()));
                    qry.setPropertyAttribute("cn_project_type", "condition", "in");
                }
            }
            if (!string.IsNullOrEmpty(query.TerritoryFilter) &&
                !string.Equals(query.TerritoryFilter, "ALL", System.StringComparison.OrdinalIgnoreCase))
            {
                qry.setProperty("territory", SanitizeInput(query.TerritoryFilter));
            }

            if (!string.IsNullOrEmpty(query.PmId) &&
                !string.Equals(query.PmId, "ALL", System.StringComparison.OrdinalIgnoreCase))
            {
                qry.setProperty("owned_by_id", SanitizeInput(query.PmId));
            }
            if (query.ProjNum > 0)
            {
                qry.setProperty("project_number", query.ProjNum.ToString());
            }
        }

        Item res = qry.apply();
        if (res.isError())
        {
            return list;
        }

        int count = res.getItemCount();
        for (int i = 0; i < count; i++)
        {
            ProjectRecord rec = MapItemToProjectRecord(res.getItemByIndex(i));
            if (query != null && !string.IsNullOrEmpty(query.TeamId) &&
                !string.Equals(query.TeamId, "ALL", System.StringComparison.OrdinalIgnoreCase))
            {
                string normTeam = NormalizeTeamCode(rec.TeamName, rec.TeamId);
                if (!string.Equals(normTeam, query.TeamId.Trim(), System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }
            if (query != null && !string.IsNullOrEmpty(query.Keyword))
            {
                string kw = query.Keyword.Trim().ToLowerInvariant();
                bool matchNum = rec.ProjNum.ToString().Contains(kw);
                bool matchName = (rec.Name ?? "").ToLowerInvariant().Contains(kw);
                bool matchPm = (rec.PmName ?? "").ToLowerInvariant().Contains(kw);
                if (!matchNum && !matchName && !matchPm)
                {
                    continue;
                }
            }
            list.Add(rec);
        }
        return list;
    }

    /// <summary>
    /// 依據專案編號查詢單一 Project
    /// </summary>
    public ProjectRecord GetProjectByNumber(int projNum)
    {
        AnalyticsQueryDto q = new AnalyticsQueryDto();
        q.StateFilter = "ALL";
        q.ProjNum = projNum;
        System.Collections.Generic.List<ProjectRecord> list = GetProjects(q);
        return list.Count > 0 ? list[0] : null;
    }

    /// <summary>
    /// 查詢指定專案集合之 WBS Element 與 Sub WBS 父子關聯階層
    /// </summary>
    public System.Collections.Generic.List<WbsRecord> GetWbsHierarchy(
        System.Collections.Generic.List<int> projNums,
        System.Collections.Generic.List<string> rootWbsIds
    )
    {
        System.Collections.Generic.List<WbsRecord> wbsList = new System.Collections.Generic.List<WbsRecord>();
        if (this._inn == null || projNums == null || projNums.Count == 0)
        {
            return wbsList;
        }

        // 1. 依 proj_num 批次查詢 WBS Element
        System.Text.StringBuilder sbNums = new System.Text.StringBuilder();
        for (int i = 0; i < projNums.Count; i++)
        {
            if (i > 0) sbNums.Append(",");
            sbNums.Append("'").Append(projNums[i].ToString()).Append("'");
        }

        Item wbsQry = this._inn.newItem("WBS Element", "get");
        wbsQry.setAttribute("select",
            "id,proj_num,wbs_index,name,is_top,classification,rollup_status,rollup_percent_compl," +
            "rollup_date_sched_start,rollup_date_sched_due,rollup_date_start_act," +
            "rollup_earned_value,rollup_planned_value,rollup_work_est,rollup_actual_work,spi,cpi,cn_sv,cn_cv"
        );
        wbsQry.setAttribute("where", "[WBS_ELEMENT].proj_num IN (" + sbNums.ToString() + ")");
        Item wbsRes = wbsQry.apply();
        if (wbsRes.isError())
        {
            return wbsList;
        }

        System.Collections.Generic.List<string> allWbsIds = new System.Collections.Generic.List<string>();
        int count = wbsRes.getItemCount();
        for (int i = 0; i < count; i++)
        {
            Item item = wbsRes.getItemByIndex(i);
            WbsRecord rec = new WbsRecord();
            rec.Id = item.getID();
            rec.ProjNum = ParseInt(item.getProperty("proj_num", "0"), 0);
            rec.WbsIndex = item.getProperty("wbs_index", "");
            rec.Name = item.getProperty("name", "");
            rec.IsTop = item.getProperty("is_top", "0") == "1";
            rec.Classification = item.getProperty("classification", "");
            rec.RollupStatus = item.getProperty("rollup_status", "");
            rec.RollupPercentCompl = ParseDouble(item.getProperty("rollup_percent_compl", "0"), 0.0);
            rec.SchedStart = ParseDate(item.getProperty("rollup_date_sched_start", ""));
            rec.SchedDue = ParseDate(item.getProperty("rollup_date_sched_due", ""));
            rec.ActStart = ParseDate(item.getProperty("rollup_date_start_act", ""));
            rec.EarnedValue = ParseDouble(item.getProperty("rollup_earned_value", "0"), 0.0);
            rec.PlannedValue = ParseDouble(item.getProperty("rollup_planned_value", "0"), 0.0);
            rec.WorkEst = ParseDouble(item.getProperty("rollup_work_est", "0"), 0.0);
            rec.ActualWork = ParseDouble(item.getProperty("rollup_actual_work", "0"), 0.0);
            rec.Spi = ParseNullableDouble(item.getProperty("spi", ""));
            rec.Cpi = ParseNullableDouble(item.getProperty("cpi", ""));
            rec.ScheduleVariance = ParseDouble(item.getProperty("cn_sv", "0"), 0.0);
            rec.CostVariance = ParseDouble(item.getProperty("cn_cv", "0"), 0.0);

            wbsList.Add(rec);
            if (!string.IsNullOrEmpty(rec.Id))
            {
                allWbsIds.Add("'" + SanitizeInput(rec.Id) + "'");
            }
        }

        // 2. 查詢 Sub WBS Relationship 以注入 ParentWbsId (因為 WBS Element 無 parent_wbs_id 屬性)
        if (allWbsIds.Count > 0)
        {
            Item subQry = this._inn.newItem("Sub WBS", "get");
            subQry.setAttribute("select", "source_id,related_id");
            subQry.setAttribute("where", "[SUB_WBS].source_id IN (" + string.Join(",", allWbsIds.ToArray()) + ")");
            Item subRes = subQry.apply();
            if (!subRes.isError())
            {
                System.Collections.Generic.Dictionary<string, string> parentMap =
                    new System.Collections.Generic.Dictionary<string, string>();
                int relCount = subRes.getItemCount();
                for (int r = 0; r < relCount; r++)
                {
                    Item rel = subRes.getItemByIndex(r);
                    string sid = rel.getProperty("source_id", "");
                    string rid = rel.getProperty("related_id", "");
                    if (!string.IsNullOrEmpty(sid) && !string.IsNullOrEmpty(rid))
                    {
                        parentMap[rid] = sid;
                    }
                }
                for (int i = 0; i < wbsList.Count; i++)
                {
                    if (parentMap.ContainsKey(wbsList[i].Id))
                    {
                        wbsList[i].ParentWbsId = parentMap[wbsList[i].Id];
                    }
                }
            }
        }

        return wbsList;
    }

    /// <summary>
    /// 查詢指定專案集合之 Activity2 任務、所屬 WBS 關聯與 Activity2 Assignment 指派成員
    /// </summary>
    public System.Collections.Generic.List<ActivityRecord> GetActivitiesWithAssignments(
        System.Collections.Generic.List<int> projNums
    )
    {
        System.Collections.Generic.List<ActivityRecord> actList = new System.Collections.Generic.List<ActivityRecord>();
        if (this._inn == null || projNums == null || projNums.Count == 0)
        {
            return actList;
        }

        System.Text.StringBuilder sbNums = new System.Text.StringBuilder();
        for (int i = 0; i < projNums.Count; i++)
        {
            if (i > 0) sbNums.Append(",");
            sbNums.Append("'").Append(projNums[i].ToString()).Append("'");
        }

        Item actQry = this._inn.newItem("Activity2", "get");
        actQry.setAttribute("select",
            "id,proj_num,name,state,status,is_milestone,is_critical,percent_compl," +
            "date_start_sched,date_due_sched,date_start_act,date_due_act,days_remaining," +
            "work_est,actual_work,rollup_actual_work,earned_value,planned_value,owned_by_id,managed_by_id,team_id"
        );
        actQry.setAttribute("where", "[ACTIVITY2].proj_num IN (" + sbNums.ToString() + ")");
        Item actRes = actQry.apply();
        if (actRes.isError())
        {
            return actList;
        }

        System.Collections.Generic.List<string> actIds = new System.Collections.Generic.List<string>();
        System.Collections.Generic.Dictionary<string, string> fallbackOwnerIdMap =
            new System.Collections.Generic.Dictionary<string, string>();
        System.Collections.Generic.Dictionary<string, string> fallbackOwnerNameMap =
            new System.Collections.Generic.Dictionary<string, string>();

        int count = actRes.getItemCount();
        for (int i = 0; i < count; i++)
        {
            Item item = actRes.getItemByIndex(i);
            ActivityRecord rec = new ActivityRecord();
            rec.Id = item.getID();
            rec.ProjNum = ParseInt(item.getProperty("proj_num", "0"), 0);
            rec.Name = item.getProperty("name", "");
            rec.State = item.getProperty("state", "");
            rec.Status = item.getProperty("status", "");
            string msRaw = item.getProperty("is_milestone", "0");
            rec.IsMilestone = (msRaw == "1" || string.Equals(msRaw, "true", System.StringComparison.OrdinalIgnoreCase));
            rec.IsCritical = item.getProperty("is_critical", "0") == "1";
            rec.PercentCompl = ParseDouble(item.getProperty("percent_compl", "0"), 0.0);
            rec.SchedStart = ParseDate(item.getProperty("date_start_sched", ""));
            rec.SchedDue = ParseDate(item.getProperty("date_due_sched", ""));
            rec.ActStart = ParseDate(item.getProperty("date_start_act", ""));
            rec.ActFinish = ParseDate(item.getProperty("date_due_act", ""));
            rec.DaysRemaining = ParseNullableInt(item.getProperty("days_remaining", ""));
            rec.WorkEst = ParseDouble(item.getProperty("work_est", "0"), 0.0);
            double rollupActWork = ParseDouble(item.getProperty("rollup_actual_work", "0"), 0.0);
            double rawActWork = ParseDouble(item.getProperty("actual_work", "0"), 0.0);
            rec.ActualWork = rollupActWork > 0.0 ? rollupActWork : rawActWork;
            rec.EarnedValue = ParseDouble(item.getProperty("earned_value", "0"), 0.0);
            rec.PlannedValue = ParseDouble(item.getProperty("planned_value", "0"), 0.0);

            // 優先讀取 Activity2.managed_by_id 作為任務指派對象 (Assignee)
            string managedId = item.getProperty("managed_by_id", "");
            string managedName = item.getPropertyAttribute("managed_by_id", "keyed_name", "");
            string ownerId = item.getProperty("owned_by_id", "");
            string ownerName = item.getPropertyAttribute("owned_by_id", "keyed_name", "");

            rec.AssigneeId = managedId;
            rec.AssigneeName = managedName;
            if (!string.IsNullOrEmpty(rec.Id) && !string.IsNullOrEmpty(ownerId))
            {
                fallbackOwnerIdMap[rec.Id] = ownerId;
                fallbackOwnerNameMap[rec.Id] = ownerName;
            }
            rec.TeamId = item.getProperty("team_id", "");

            actList.Add(rec);
            if (!string.IsNullOrEmpty(rec.Id))
            {
                actIds.Add("'" + SanitizeInput(rec.Id) + "'");
            }
        }

        if (actIds.Count > 0)
        {
            string idClause = string.Join(",", actIds.ToArray());

            // 查詢 WBS Activity2 以映射每個 Activity2 的所屬父 WBS
            Item wbsActQry = this._inn.newItem("WBS Activity2", "get");
            wbsActQry.setAttribute("select", "source_id,related_id");
            wbsActQry.setAttribute("where", "[WBS_ACTIVITY2].related_id IN (" + idClause + ")");
            Item wbsActRes = wbsActQry.apply();
            if (!wbsActRes.isError())
            {
                System.Collections.Generic.Dictionary<string, string> actParentWbsMap =
                    new System.Collections.Generic.Dictionary<string, string>();
                int waCount = wbsActRes.getItemCount();
                for (int w = 0; w < waCount; w++)
                {
                    Item wa = wbsActRes.getItemByIndex(w);
                    string sid = wa.getProperty("source_id", "");
                    string rid = wa.getProperty("related_id", "");
                    if (!string.IsNullOrEmpty(sid) && !string.IsNullOrEmpty(rid))
                    {
                        actParentWbsMap[rid] = sid;
                    }
                }
                for (int i = 0; i < actList.Count; i++)
                {
                    if (actParentWbsMap.ContainsKey(actList[i].Id))
                    {
                        actList[i].ParentWbsId = actParentWbsMap[actList[i].Id];
                    }
                }
            }

            // 查詢 Activity2 Assignment 覆蓋或補充指派成員
            Item asgnQry = this._inn.newItem("Activity2 Assignment", "get");
            asgnQry.setAttribute("select", "source_id,related_id,work_est,percent_compl");
            asgnQry.setAttribute("where", "[ACTIVITY2_ASSIGNMENT].source_id IN (" + idClause + ")");
            Item asgnRes = asgnQry.apply();
            if (!asgnRes.isError())
            {
                System.Collections.Generic.Dictionary<string, string> asgnIdMap =
                    new System.Collections.Generic.Dictionary<string, string>();
                System.Collections.Generic.Dictionary<string, string> asgnNameMap =
                    new System.Collections.Generic.Dictionary<string, string>();

                int aCount = asgnRes.getItemCount();
                for (int a = 0; a < aCount; a++)
                {
                    Item asgn = asgnRes.getItemByIndex(a);
                    string sid = asgn.getProperty("source_id", "");
                    string rid = asgn.getProperty("related_id", "");
                    string rName = asgn.getPropertyAttribute("related_id", "keyed_name", "");
                    if (!string.IsNullOrEmpty(sid) && !string.IsNullOrEmpty(rid) && !asgnIdMap.ContainsKey(sid))
                    {
                        asgnIdMap[sid] = rid;
                        asgnNameMap[sid] = rName;
                    }
                }
                for (int i = 0; i < actList.Count; i++)
                {
                    // 僅當 Activity2.managed_by_id 為空時，才由 Activity2 Assignment 補充指派成員，絕不覆蓋 managed_by_id
                    if (string.IsNullOrEmpty(actList[i].AssigneeId) && asgnIdMap.ContainsKey(actList[i].Id))
                    {
                        actList[i].AssigneeId = asgnIdMap[actList[i].Id];
                        actList[i].AssigneeName = asgnNameMap[actList[i].Id];
                    }
                }
            }

            // 若 managed_by_id 與 Activity2 Assignment 皆為空，最後才回退至 owned_by_id
            for (int i = 0; i < actList.Count; i++)
            {
                if (string.IsNullOrEmpty(actList[i].AssigneeId) &&
                    !string.IsNullOrEmpty(actList[i].Id) &&
                    fallbackOwnerIdMap.ContainsKey(actList[i].Id))
                {
                    actList[i].AssigneeId = fallbackOwnerIdMap[actList[i].Id];
                    actList[i].AssigneeName = fallbackOwnerNameMap[actList[i].Id];
                }
            }

            // 若 AssigneeId 有值但 AssigneeName 為空，批次反查 Identity 補齊 keyed_name / name
            System.Collections.Generic.List<string> missingIdentityIds = new System.Collections.Generic.List<string>();
            for (int i = 0; i < actList.Count; i++)
            {
                if (!string.IsNullOrEmpty(actList[i].AssigneeId) && string.IsNullOrEmpty(actList[i].AssigneeName))
                {
                    string safeId = "'" + SanitizeInput(actList[i].AssigneeId) + "'";
                    if (!missingIdentityIds.Contains(safeId))
                    {
                        missingIdentityIds.Add(safeId);
                    }
                }
            }
            if (missingIdentityIds.Count > 0)
            {
                Item idQry = this._inn.newItem("Identity", "get");
                idQry.setAttribute("select", "id,keyed_name,name");
                idQry.setAttribute("where", "[IDENTITY].id IN (" + string.Join(",", missingIdentityIds.ToArray()) + ")");
                Item idRes = idQry.apply();
                if (!idRes.isError())
                {
                    System.Collections.Generic.Dictionary<string, string> idNameMap =
                        new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                    int idCnt = idRes.getItemCount();
                    for (int k = 0; k < idCnt; k++)
                    {
                        Item idItem = idRes.getItemByIndex(k);
                        string iid = idItem.getID();
                        string iName = idItem.getProperty("keyed_name", "");
                        if (string.IsNullOrEmpty(iName)) iName = idItem.getProperty("name", "");
                        if (!string.IsNullOrEmpty(iid) && !string.IsNullOrEmpty(iName))
                        {
                            idNameMap[iid] = iName;
                        }
                    }
                    for (int i = 0; i < actList.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(actList[i].AssigneeId) &&
                            string.IsNullOrEmpty(actList[i].AssigneeName) &&
                            idNameMap.ContainsKey(actList[i].AssigneeId))
                        {
                            actList[i].AssigneeName = idNameMap[actList[i].AssigneeId];
                        }
                    }
                }
            }
        }

        return actList;
    }

    /// <summary>
    /// 查詢指定專案集合下之 workingtime_record 工時回報記錄 (供統計各成員於各專案之回報總工時與工天)
    /// </summary>
    public System.Collections.Generic.List<WorkTimeRecordEntry> GetWorkTimeRecords(
        System.Collections.Generic.List<ProjectRecord> projects
    )
    {
        System.Collections.Generic.List<WorkTimeRecordEntry> list =
            new System.Collections.Generic.List<WorkTimeRecordEntry>();
        if (this._inn == null || projects == null || projects.Count == 0)
        {
            return list;
        }

        System.Collections.Generic.List<string> projIdClauses = new System.Collections.Generic.List<string>();
        System.Collections.Generic.Dictionary<string, ProjectRecord> projById =
            new System.Collections.Generic.Dictionary<string, ProjectRecord>(System.StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < projects.Count; i++)
        {
            ProjectRecord p = projects[i];
            if (p == null || string.IsNullOrEmpty(p.Id)) continue;
            if (!projById.ContainsKey(p.Id))
            {
                projById[p.Id] = p;
                projIdClauses.Add("'" + SanitizeInput(p.Id) + "'");
            }
        }

        if (projIdClauses.Count == 0)
        {
            return list;
        }

        Item wtQry = this._inn.newItem("workingtime_record", "get");
        wtQry.setAttribute("select", "id,source_id,project,cn_act2,work_hour,work_date,owned_by_id,created_by_id");
        wtQry.setAttribute("where", "[WORKINGTIME_RECORD].project IN (" + string.Join(",", projIdClauses.ToArray()) + ")");
        Item wtRes = wtQry.apply();
        if (wtRes.isError())
        {
            return list;
        }

        System.Collections.Generic.List<string> missingIdentityIds = new System.Collections.Generic.List<string>();
        System.Collections.Generic.Dictionary<int, string> recordSourceCardIdMap =
            new System.Collections.Generic.Dictionary<int, string>();
        System.Collections.Generic.List<string> missingSourceCardIds = new System.Collections.Generic.List<string>();

        int count = wtRes.getItemCount();
        for (int i = 0; i < count; i++)
        {
            Item item = wtRes.getItemByIndex(i);
            double hrs = ParseDouble(item.getProperty("work_hour", "0"), 0.0);
            if (hrs <= 0.0) continue;

            WorkTimeRecordEntry entry = new WorkTimeRecordEntry();
            entry.Id = item.getID();
            entry.ProjectId = item.getProperty("project", "");
            if (!string.IsNullOrEmpty(entry.ProjectId) && projById.ContainsKey(entry.ProjectId))
            {
                entry.ProjNum = projById[entry.ProjectId].ProjNum;
                entry.ProjectName = projById[entry.ProjectId].Name;
            }
            else
            {
                entry.ProjectName = item.getPropertyAttribute("project", "keyed_name", "");
            }

            entry.ActivityName = item.getProperty("cn_act2", "");
            entry.WorkHours = hrs;
            entry.WorkDate = item.getProperty("work_date", "");

            string ownerId = item.getProperty("owned_by_id", "");
            string ownerName = item.getPropertyAttribute("owned_by_id", "keyed_name", "");
            string sourceCardId = item.getProperty("source_id", "");

            if (string.IsNullOrEmpty(ownerId) && string.IsNullOrEmpty(ownerName))
            {
                if (!string.IsNullOrEmpty(sourceCardId))
                {
                    recordSourceCardIdMap[list.Count] = sourceCardId;
                    string safeCardId = "'" + SanitizeInput(sourceCardId) + "'";
                    if (!missingSourceCardIds.Contains(safeCardId))
                    {
                        missingSourceCardIds.Add(safeCardId);
                    }
                }
                else
                {
                    ownerId = item.getProperty("created_by_id", "");
                    ownerName = item.getPropertyAttribute("created_by_id", "keyed_name", "");
                }
            }

            entry.MemberId = ownerId;
            entry.MemberName = ownerName;
            if (!string.IsNullOrEmpty(entry.MemberId) && string.IsNullOrEmpty(entry.MemberName))
            {
                string safeId = "'" + SanitizeInput(entry.MemberId) + "'";
                if (!missingIdentityIds.Contains(safeId))
                {
                    missingIdentityIds.Add(safeId);
                }
            }

            list.Add(entry);
        }

        // 若有紀錄未直接填寫 owned_by_id，由母表 WorkingTime (工時卡) 反查 owned_by_id 與 owner_name
        if (missingSourceCardIds.Count > 0)
        {
            Item cardQry = this._inn.newItem("WorkingTime", "get");
            cardQry.setAttribute("select", "id,owned_by_id,owner_name,keyed_name");
            cardQry.setAttribute("where", "[WORKINGTIME].id IN (" + string.Join(",", missingSourceCardIds.ToArray()) + ")");
            Item cardRes = cardQry.apply();
            if (!cardRes.isError())
            {
                System.Collections.Generic.Dictionary<string, string> cardOwnerIdMap =
                    new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                System.Collections.Generic.Dictionary<string, string> cardOwnerNameMap =
                    new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                int cCnt = cardRes.getItemCount();
                for (int c = 0; c < cCnt; c++)
                {
                    Item cItem = cardRes.getItemByIndex(c);
                    string cid = cItem.getID();
                    string cOwnerId = cItem.getProperty("owned_by_id", "");
                    string cOwnerName = cItem.getPropertyAttribute("owned_by_id", "keyed_name", cItem.getProperty("owner_name", ""));
                    if (!string.IsNullOrEmpty(cid))
                    {
                        cardOwnerIdMap[cid] = cOwnerId;
                        cardOwnerNameMap[cid] = cOwnerName;
                    }
                }
                foreach (System.Collections.Generic.KeyValuePair<int, string> kv in recordSourceCardIdMap)
                {
                    int idx = kv.Key;
                    string cid = kv.Value;
                    if (idx >= 0 && idx < list.Count && cardOwnerIdMap.ContainsKey(cid))
                    {
                        list[idx].MemberId = cardOwnerIdMap[cid];
                        list[idx].MemberName = cardOwnerNameMap[cid];
                        if (!string.IsNullOrEmpty(list[idx].MemberId) && string.IsNullOrEmpty(list[idx].MemberName))
                        {
                            string safeId = "'" + SanitizeInput(list[idx].MemberId) + "'";
                            if (!missingIdentityIds.Contains(safeId))
                            {
                                missingIdentityIds.Add(safeId);
                            }
                        }
                    }
                }
            }
        }

        // 若 MemberId 有值但 MemberName 為空，批次反查 Identity 與 User 補齊顯示姓名
        if (missingIdentityIds.Count > 0)
        {
            string idInClause = string.Join(",", missingIdentityIds.ToArray());
            System.Collections.Generic.Dictionary<string, string> idNameMap =
                new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);

            Item idQry = this._inn.newItem("Identity", "get");
            idQry.setAttribute("select", "id,keyed_name,name");
            idQry.setAttribute("where", "[IDENTITY].id IN (" + idInClause + ")");
            Item idRes = idQry.apply();
            if (!idRes.isError())
            {
                int idCnt = idRes.getItemCount();
                for (int k = 0; k < idCnt; k++)
                {
                    Item idItem = idRes.getItemByIndex(k);
                    string iid = idItem.getID();
                    string iName = idItem.getProperty("keyed_name", idItem.getProperty("name", ""));
                    if (!string.IsNullOrEmpty(iid) && !string.IsNullOrEmpty(iName))
                    {
                        idNameMap[iid] = iName;
                    }
                }
            }

            // 若有部分 ID 為 User.id (來自 created_by_id)，再查詢 User 補齊 keyed_name
            if (idNameMap.Count < missingIdentityIds.Count)
            {
                Item usrQry = this._inn.newItem("User", "get");
                usrQry.setAttribute("select", "id,keyed_name,login_name");
                usrQry.setAttribute("where", "[USER].id IN (" + idInClause + ")");
                Item usrRes = usrQry.apply();
                if (!usrRes.isError())
                {
                    int uCnt = usrRes.getItemCount();
                    for (int u = 0; u < uCnt; u++)
                    {
                        Item uItem = usrRes.getItemByIndex(u);
                        string uid = uItem.getID();
                        string uName = uItem.getProperty("keyed_name", uItem.getProperty("login_name", ""));
                        if (!string.IsNullOrEmpty(uid) && !string.IsNullOrEmpty(uName) && !idNameMap.ContainsKey(uid))
                        {
                            idNameMap[uid] = uName;
                        }
                    }
                }
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (!string.IsNullOrEmpty(list[i].MemberId) &&
                    string.IsNullOrEmpty(list[i].MemberName) &&
                    idNameMap.ContainsKey(list[i].MemberId))
                {
                    list[i].MemberName = idNameMap[list[i].MemberId];
                }
            }
        }

        return list;
    }

    private static ProjectRecord MapItemToProjectRecord(Item item)
    {
        ProjectRecord rec = new ProjectRecord();
        rec.Id = item.getID();
        rec.ProjNum = ParseInt(item.getProperty("project_number", "0"), 0);
        rec.Name = item.getProperty("name", "");
        rec.State = item.getProperty("state", "Active");
        rec.ProjectType = item.getProperty("cn_project_type", "");
        rec.Classification = item.getProperty("classification", "");
        rec.Territory = item.getProperty("territory", "");
        rec.ProjectMode = item.getProperty("cn_pj_mode", "");
        rec.CustomerName = item.getPropertyAttribute("cn_customer", "keyed_name", item.getProperty("cn_customer", ""));
        rec.PoNumber = item.getProperty("bcs_po_no", "");

        rec.PmId = item.getProperty("owned_by_id", "");
        rec.PmName = item.getPropertyAttribute("owned_by_id", "keyed_name", rec.PmId);
        rec.ManagerId = item.getProperty("managed_by_id", "");
        rec.ManagerName = item.getPropertyAttribute("managed_by_id", "keyed_name", rec.ManagerId);
        rec.TeamId = item.getProperty("team_id", "");
        rec.TeamName = item.getPropertyAttribute("team_id", "keyed_name", rec.TeamId);
        rec.WbsId = item.getProperty("wbs_id", "");

        rec.SchedStart = ParseDate(item.getProperty("date_start_sched", ""));
        rec.SchedDue = ParseDate(item.getProperty("date_due_sched", ""));
        rec.TargetStart = ParseDate(item.getProperty("date_start_target", ""));
        rec.TargetDue = ParseDate(item.getProperty("date_due_target", ""));
        rec.ActStart = ParseDate(item.getProperty("date_start_act", ""));
        rec.ActFinish = ParseDate(item.getProperty("date_due_act", ""));
        rec.InitPlanStart = ParseDate(item.getProperty("cn_init_plan_start", ""));
        rec.InitPlanFinish = ParseDate(item.getProperty("cn_init_plan_finish", ""));
        rec.InitialCompDate = ParseDate(item.getProperty("cn_initial_comp", ""));
        rec.ClosedDate = ParseDate(item.getProperty("cn_closed_date", ""));

        double? oaCompl = ParseNullableDouble(item.getProperty("rollup_percent_compl", ""));
        if (!oaCompl.HasValue) oaCompl = ParseNullableDouble(item.getProperty("bcs_rollup_percent_compl", ""));
        if (!oaCompl.HasValue) oaCompl = ParseNullableDouble(item.getProperty("cn_wbs_compl", ""));
        rec.RollupPercentCompl = oaCompl;
        rec.PlanCompl = ParseNullableDouble(item.getProperty("cn_plan_compl", ""));

        rec.BcsStatusLabel = item.getProperty("bcs_project_status_label", "");
        rec.BcsStatusColor = item.getProperty("bcs_project_status", "");
        rec.ComplCategory = item.getProperty("bcs_project_compl_cate", "");

        rec.DelayDays = ParseInt(item.getProperty("cn_delay_days", "0"), 0);
        rec.PendingDays = ParseInt(item.getProperty("cn_pending_days", "0"), 0);
        rec.StallReason = item.getProperty("cn_stall_reason", "none");
        rec.PlannedValue = ParseDouble(item.getProperty("cn_pv", "0"), 0.0);
        rec.EarnedValue = ParseDouble(item.getProperty("cn_ev", "0"), 0.0);

        double ac = ParseDouble(item.getProperty("bcs_total_workingtime_record", "0"), 0.0);
        if (ac <= 0) ac = ParseDouble(item.getProperty("cn_ac", "0"), 0.0);
        if (ac <= 0) ac = ParseDouble(item.getProperty("bcs_total_work_time", "0"), 0.0);
        rec.ActualCost = ac;

        rec.ScheduleVariance = ParseDouble(item.getProperty("cn_sv", "0"), 0.0);
        rec.CostVariance = ParseDouble(item.getProperty("cn_cv", "0"), 0.0);
        rec.Spi = ParseNullableDouble(item.getProperty("cn_spi", ""));
        rec.Cpi = ParseNullableDouble(item.getProperty("cn_cpi", ""));
        rec.ExpMandays = ParseDouble(item.getProperty("cn_exp_mandays", "0"), 0.0);
        rec.RollupWorkEst = ParseDouble(item.getProperty("cn_wbs_rolwrkest", "0"), 0.0);
        rec.RemainderHours = ParseDouble(item.getProperty("cn_remainder", "0"), 0.0);
        rec.BudgetExecRate = ParseDouble(item.getProperty("cn_bug_imp_rate", "0"), 0.0);

        for (int p = 1; p <= 12; p++)
        {
            rec.PhasePercentCompl[p - 1] = ParseInt(item.getProperty("percent_compl_" + p.ToString(), "0"), 0);
            rec.PhaseStatusColor[p - 1] = item.getProperty("status_" + p.ToString(), "");
        }

        return rec;
    }

    public static int ParseInt(string raw, int fallback)
    {
        if (string.IsNullOrEmpty(raw)) return fallback;
        int val;
        if (int.TryParse(raw, out val)) return val;
        double dVal;
        if (double.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out dVal))
        {
            return (int)System.Math.Round(dVal);
        }
        return fallback;
    }

    public static int? ParseNullableInt(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        int val;
        if (int.TryParse(raw, out val)) return val;
        return null;
    }

    public static double ParseDouble(string raw, double fallback)
    {
        if (string.IsNullOrEmpty(raw)) return fallback;
        double val;
        if (double.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out val))
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) return fallback;
            return val;
        }
        return fallback;
    }

    public static double? ParseNullableDouble(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        double val;
        if (double.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out val))
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) return null;
            return val;
        }
        return null;
    }

    public static System.DateTime? ParseDate(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        System.DateTime dt;
        if (System.DateTime.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
        {
            return dt;
        }
        return null;
    }
}

// ============================================================================
// RESTful 風格控制器 (ProjectAnalyticsController - 對齊 pmomonthly 路由設計)
// ============================================================================

/// <summary>
/// PMO 專案進度狀態分析統計 RESTful 控制器
/// </summary>
public class ProjectAnalyticsController
{
    private readonly IProjectRepository _repo;
    private readonly IProjectHealthCalculator _healthCalc;
    private readonly IWbsStageAnalyzer _stageAnalyzer;
    private readonly IWorkloadAggregator _workloadAggregator;

    public ProjectAnalyticsController(
        IProjectRepository repo,
        IProjectHealthCalculator healthCalc,
        IWbsStageAnalyzer stageAnalyzer,
        IWorkloadAggregator workloadAggregator
    )
    {
        this._repo = repo;
        this._healthCalc = healthCalc;
        this._stageAnalyzer = stageAnalyzer;
        this._workloadAggregator = workloadAggregator;
    }

    /// <summary>
    /// 解析 Aras Request Item 並分發至對應 RESTful 路由處理函式
    /// </summary>
    public string HandleItemRequest(Item requestItem, System.DateTime asOfDate)
    {
        AnalyticsQueryDto query = new AnalyticsQueryDto();
        if (requestItem != null)
        {
            string route = requestItem.getProperty("route", "");
            if (string.IsNullOrEmpty(route))
            {
                route = requestItem.getProperty("action", "/api/v1/dashboard/summary");
            }
            query.Route = route;
            query.StateFilter = requestItem.getProperty("state", "Active");
            query.ProjectTypeFilter = requestItem.getProperty("project_type", "1.Standard,2.Professional");
            query.TerritoryFilter = requestItem.getProperty("territory", "ALL");

            string rawTeamProp = requestItem.getProperty("team_id", "");
            if (!string.IsNullOrEmpty(rawTeamProp))
            {
                query.TeamId = rawTeamProp;
                query.HasExplicitTeamId = true;
            }
            else
            {
                query.TeamId = "ALL";
                query.HasExplicitTeamId = false;
            }

            query.PmId = requestItem.getProperty("pm_id", "ALL");
            query.HealthFilter = requestItem.getProperty("health_status", "ALL");
            query.FilterBlocked = requestItem.getProperty("filter_blocked", "all");
            query.StallReasonFilter = requestItem.getProperty("stall_reason", "ALL");
            query.IsSubstantialFilter = requestItem.getProperty("is_substantially_completed", "");
            query.Keyword = requestItem.getProperty("keyword", "");
            query.NaturalQuery = requestItem.getProperty("natural_query", "");
            query.ProjNum = ArasProjectRepository.ParseInt(requestItem.getProperty("proj_num", "0"), 0);
        }

        return ExecuteRoute(query, asOfDate);
    }

    /// <summary>
    /// 依據當前登入使用者之 team_id.keyed_name 與 value_score 套用執行團隊篩選與權限限制
    /// 規則：
    /// 1. 若 user.team_id.keyed_name 為 TPS / SUS / SHS / ICS，預設篩選條件自動帶入該執行團隊。
    /// 2. 若符合上述執行團隊，且 user.value_score 不等於 V9 且不等於 V10，強制限制僅能查詢自身執行團隊 (覆寫 TeamId = userCtx.TeamCode)。
    /// </summary>
    public UserContextDto ApplyUserTeamAccessPolicy(AnalyticsQueryDto query)
    {
        UserContextDto userCtx = this._repo != null ? this._repo.GetCurrentUserContext() : new UserContextDto();
        if (userCtx == null)
        {
            userCtx = new UserContextDto();
        }
        if (query == null)
        {
            return userCtx;
        }

        if (userCtx.IsManagedExecTeam && !string.IsNullOrEmpty(userCtx.TeamCode))
        {
            if (userCtx.IsTeamRestricted)
            {
                // 非 V9/V10 之受管執行團隊成員：強制鎖定僅能查詢自身執行團隊
                query.TeamId = userCtx.TeamCode;
            }
            else if (!query.HasExplicitTeamId)
            {
                // V9/V10 之受管執行團隊成員：當未顯式指定 team_id 時，預設帶入自身執行團隊
                query.TeamId = userCtx.TeamCode;
            }
        }
        return userCtx;
    }

    /// <summary>
    /// 依據 AnalyticsQueryDto 執行 RESTful 路由分發並回傳 JSON 字串
    /// </summary>
    public string ExecuteRoute(AnalyticsQueryDto query, System.DateTime asOfDate)
    {
        if (query == null) query = new AnalyticsQueryDto();
        string route = (query.Route ?? "/api/v1/dashboard/summary").Trim();

        if (route.Equals("/api/v1/health", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("HEALTH_CHECK", System.StringComparison.OrdinalIgnoreCase))
        {
            return "{\"status\":\"healthy\",\"version\":\"1.1.0\",\"system\":\"PMO_ProjectAnalytics_API\"}";
        }

        if (route.StartsWith("/api/v1/dashboard/user-context", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_USER_CONTEXT", System.StringComparison.OrdinalIgnoreCase))
        {
            UserContextDto uCtx = this._repo != null ? this._repo.GetCurrentUserContext() : new UserContextDto();
            return "{\"status\":\"success\",\"user_context\":" + SerializeUserContext(uCtx) + "}";
        }

        if (route.StartsWith("/api/v1/dashboard/team-summary", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_TEAM_SUMMARY", System.StringComparison.OrdinalIgnoreCase))
        {
            return GetTeamSummaryJson(query, asOfDate);
        }

        if (route.StartsWith("/api/v1/dashboard/project", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_PROJECT_DETAIL", System.StringComparison.OrdinalIgnoreCase))
        {
            return GetProjectDetailJson(query.ProjNum, asOfDate);
        }

        if (route.StartsWith("/api/v1/dashboard/wbs", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_WBS_ANALYSIS", System.StringComparison.OrdinalIgnoreCase))
        {
            return GetWbsAnalysisJson(query.ProjNum, asOfDate);
        }

        if (route.StartsWith("/api/v1/dashboard/assignees", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_ASSIGNEE_WORKLOAD", System.StringComparison.OrdinalIgnoreCase))
        {
            return GetAssigneeWorkloadJson(query, asOfDate);
        }

        if (route.StartsWith("/api/v1/dashboard/team", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_TEAM_ANALYSIS", System.StringComparison.OrdinalIgnoreCase))
        {
            return GetPortfolioSummaryJson(query, asOfDate);
        }

        if (route.StartsWith("/api/v1/dashboard/pm", System.StringComparison.OrdinalIgnoreCase) ||
            route.Equals("GET_PM_ANALYSIS", System.StringComparison.OrdinalIgnoreCase))
        {
            return GetPortfolioSummaryJson(query, asOfDate);
        }

        // 預設路由：/api/v1/dashboard/summary (GET_PORTFOLIO_SUMMARY)
        return GetPortfolioSummaryJson(query, asOfDate);
    }

    /// <summary>
    /// 路由 0：GET /api/v1/dashboard/team-summary — 首頁極速統計各執行團隊 (TPS, ICS, PMO, SUS, SHS, Other) 專案數
    /// 效能保證：一般查詢（含狀態、類型、服務中心、團隊、關鍵字、阻礙歸因 stall_reason 與外部受阻 filter_blocked）
    ///           僅檢索 Project 主檔，完全不讀取 WBS 與 Activity2；
    ///           僅當顯式指定 health_status 或 is_substantially_completed 時才補算專案健康度以確保與明細 100% 一致
    /// </summary>
    public string GetTeamSummaryJson(AnalyticsQueryDto query, System.DateTime asOfDate)
    {
        if (query == null) query = new AnalyticsQueryDto();
        if (string.IsNullOrEmpty(query.StateFilter)) query.StateFilter = "Active";
        UserContextDto userCtx = ApplyUserTeamAccessPolicy(query);

        System.Collections.Generic.List<ProjectRecord> projects = this._repo.GetProjects(query);

        // 先依 Project 主檔即可判定的阻礙歸因條件 (filter_blocked / stall_reason) 過濾候選專案
        System.Collections.Generic.List<ProjectRecord> filteredProjects =
            new System.Collections.Generic.List<ProjectRecord>();
        for (int i = 0; i < projects.Count; i++)
        {
            ProjectRecord p = projects[i];
            string normReason;
            string stallType;
            string stallLabel;
            ProjectHealthCalculator.ClassifyStallReason(p.StallReason, out normReason, out stallType, out stallLabel);

            // 外部受阻過濾 (filter_blocked: exclude_external / only_external)
            if (!string.IsNullOrEmpty(query.FilterBlocked))
            {
                string fb = query.FilterBlocked.Trim().ToLowerInvariant();
                if (fb == "exclude_external" && (stallType == "EXTERNAL" || stallType == "COMMERCIAL"))
                {
                    continue;
                }
                if (fb == "only_external" && stallType != "EXTERNAL" && stallType != "COMMERCIAL")
                {
                    continue;
                }
            }

            // 停滯阻礙歸因過濾 (stall_reason，例如 pending_follow_up / pending_cancel / wait_cust_system 等)
            if (!string.IsNullOrEmpty(query.StallReasonFilter) &&
                !string.Equals(query.StallReasonFilter, "ALL", System.StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(normReason, query.StallReasonFilter.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            filteredProjects.Add(p);
        }

        // 若另指定健康度燈號 (health_status) 或實質完工 (is_substantially_completed)，需對候選專案進行精確計算過濾
        bool hasHealthFilter = !string.IsNullOrEmpty(query.HealthFilter) &&
            !string.Equals(query.HealthFilter, "ALL", System.StringComparison.OrdinalIgnoreCase);
        bool hasSubstantialFilter = !string.IsNullOrEmpty(query.IsSubstantialFilter);

        if ((hasHealthFilter || hasSubstantialFilter) && filteredProjects.Count > 0)
        {
            System.Collections.Generic.List<int> projNums = new System.Collections.Generic.List<int>();
            System.Collections.Generic.List<string> rootWbsIds = new System.Collections.Generic.List<string>();
            for (int i = 0; i < filteredProjects.Count; i++)
            {
                if (filteredProjects[i].ProjNum > 0) projNums.Add(filteredProjects[i].ProjNum);
                if (!string.IsNullOrEmpty(filteredProjects[i].WbsId)) rootWbsIds.Add(filteredProjects[i].WbsId);
            }

            System.Collections.Generic.List<WbsRecord> allWbs = this._repo.GetWbsHierarchy(projNums, rootWbsIds);
            System.Collections.Generic.List<ActivityRecord> allActs = this._repo.GetActivitiesWithAssignments(projNums);

            System.Collections.Generic.Dictionary<int, WbsRecord> rootWbsByProj =
                new System.Collections.Generic.Dictionary<int, WbsRecord>();
            for (int i = 0; i < allWbs.Count; i++)
            {
                if (allWbs[i].IsTop && !rootWbsByProj.ContainsKey(allWbs[i].ProjNum))
                {
                    rootWbsByProj[allWbs[i].ProjNum] = allWbs[i];
                }
            }

            System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ActivityRecord>> actsByProj =
                new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ActivityRecord>>();
            for (int i = 0; i < allActs.Count; i++)
            {
                int pNum = allActs[i].ProjNum;
                if (!actsByProj.ContainsKey(pNum))
                {
                    actsByProj[pNum] = new System.Collections.Generic.List<ActivityRecord>();
                }
                actsByProj[pNum].Add(allActs[i]);
            }

            System.Collections.Generic.List<ProjectRecord> computedFiltered =
                new System.Collections.Generic.List<ProjectRecord>();
            for (int i = 0; i < filteredProjects.Count; i++)
            {
                ProjectRecord p = filteredProjects[i];
                WbsRecord rWbs = rootWbsByProj.ContainsKey(p.ProjNum) ? rootWbsByProj[p.ProjNum] : null;
                System.Collections.Generic.List<ActivityRecord> pActs = actsByProj.ContainsKey(p.ProjNum)
                    ? actsByProj[p.ProjNum]
                    : new System.Collections.Generic.List<ActivityRecord>();

                ProjectSummaryDto dto = this._healthCalc.ComputeProjectSummary(p, rWbs, pActs, asOfDate);

                if (hasSubstantialFilter)
                {
                    bool reqSub = string.Equals(query.IsSubstantialFilter, "true", System.StringComparison.OrdinalIgnoreCase);
                    if (dto.IsSubstantiallyCompleted != reqSub)
                    {
                        continue;
                    }
                }

                if (hasHealthFilter)
                {
                    bool matchRaw = string.Equals(dto.HealthStatus, query.HealthFilter, System.StringComparison.OrdinalIgnoreCase);
                    bool matchOp = string.Equals(dto.OperationalHealth, query.HealthFilter, System.StringComparison.OrdinalIgnoreCase);
                    if (!matchRaw && !matchOp)
                    {
                        continue;
                    }
                }

                computedFiltered.Add(p);
            }
            filteredProjects = computedFiltered;
        }

        // 初始化六大團隊計數器 (TPS, ICS, PMO, SUS, SHS, Other)
        System.Collections.Generic.Dictionary<string, int> teamCounts =
            new System.Collections.Generic.Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "TPS", 0 },
                { "ICS", 0 },
                { "PMO", 0 },
                { "SUS", 0 },
                { "SHS", 0 },
                { "Other", 0 }
            };

        int totalProjects = 0;
        for (int i = 0; i < filteredProjects.Count; i++)
        {
            ProjectRecord p = filteredProjects[i];
            totalProjects++;
            // 透過 NormalizeTeamCode 解析 GUID 或 keyed_name，精確歸類六大團隊
            string normTeam = ArasProjectRepository.NormalizeTeamCode(p.TeamName, p.TeamId);
            if (teamCounts.ContainsKey(normTeam))
            {
                teamCounts[normTeam]++;
            }
            else
            {
                teamCounts["Other"]++;
            }
        }

        // 組裝高速回應 JSON (支援動態狀態篩選與使用者團隊權限資訊)
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"status\":\"success\",");
        sb.Append("\"route\":\"/api/v1/dashboard/team-summary\",");
        sb.Append("\"as_of_date\":\"").Append(asOfDate.ToString("yyyy-MM-dd")).Append("\",");
        sb.Append("\"user_context\":").Append(SerializeUserContext(userCtx)).Append(",");
        sb.Append("\"effective_team_filter\":\"").Append(EscapeJson(query.TeamId ?? "ALL")).Append("\",");
        sb.Append("\"total_projects\":").Append(totalProjects).Append(",");
        sb.Append("\"total_active_projects\":").Append(totalProjects).Append(",");
        sb.Append("\"teams\":[");

        string[] teamKeys = new string[] { "TPS", "ICS", "PMO", "SUS", "SHS", "Other" };
        string[] teamNames = new string[] { "TPS", "ICS", "PMO", "SUS", "SHS", "Other" };
        string[] teamColors = new string[] { "#2563eb", "#0ea5e9", "#8b5cf6", "#10b981", "#f59e0b", "#64748b" };

        for (int k = 0; k < teamKeys.Length; k++)
        {
            if (k > 0) sb.Append(",");
            string key = teamKeys[k];
            sb.Append("{");
            sb.Append("\"team_id\":\"").Append(key).Append("\",");
            sb.Append("\"team_name\":\"").Append(teamNames[k]).Append("\",");
            sb.Append("\"project_count\":").Append(teamCounts[key]).Append(",");
            sb.Append("\"active_count\":").Append(teamCounts[key]).Append(",");
            sb.Append("\"color\":\"").Append(teamColors[k]).Append("\"");
            sb.Append("}");
        }
        sb.Append("]");
        sb.Append("}");

        return sb.ToString();
    }

    /// <summary>
    /// 路由 1：GET /api/v1/dashboard/summary — 全域多專案進度統計與健康度總覽
    /// </summary>
    public string GetPortfolioSummaryJson(AnalyticsQueryDto query, System.DateTime asOfDate)
    {
        if (query == null) query = new AnalyticsQueryDto();
        UserContextDto userCtx = ApplyUserTeamAccessPolicy(query);
        System.Collections.Generic.List<ProjectRecord> projects = this._repo.GetProjects(query);
        System.Collections.Generic.List<int> projNums = new System.Collections.Generic.List<int>();
        System.Collections.Generic.List<string> rootWbsIds = new System.Collections.Generic.List<string>();

        for (int i = 0; i < projects.Count; i++)
        {
            if (projects[i].ProjNum > 0) projNums.Add(projects[i].ProjNum);
            if (!string.IsNullOrEmpty(projects[i].WbsId)) rootWbsIds.Add(projects[i].WbsId);
        }

        System.Collections.Generic.List<WbsRecord> allWbs = this._repo.GetWbsHierarchy(projNums, rootWbsIds);
        System.Collections.Generic.List<ActivityRecord> allActs = this._repo.GetActivitiesWithAssignments(projNums);

        System.Collections.Generic.Dictionary<int, WbsRecord> rootWbsByProj =
            new System.Collections.Generic.Dictionary<int, WbsRecord>();
        for (int i = 0; i < allWbs.Count; i++)
        {
            if (allWbs[i].IsTop && !rootWbsByProj.ContainsKey(allWbs[i].ProjNum))
            {
                rootWbsByProj[allWbs[i].ProjNum] = allWbs[i];
            }
        }

        System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ActivityRecord>> actsByProj =
            new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ActivityRecord>>();
        for (int i = 0; i < allActs.Count; i++)
        {
            int pNum = allActs[i].ProjNum;
            if (!actsByProj.ContainsKey(pNum))
            {
                actsByProj[pNum] = new System.Collections.Generic.List<ActivityRecord>();
            }
            actsByProj[pNum].Add(allActs[i]);
        }

        System.Collections.Generic.List<ProjectSummaryDto> summaries =
            new System.Collections.Generic.List<ProjectSummaryDto>();

        int greenCount = 0;
        int yellowCount = 0;
        int redCount = 0;
        int activeCount = 0;
        int closedCount = 0;
        int pendingCount = 0;
        int totalOverdueTasks = 0;

        int opGreenCount = 0;
        int opAmberCount = 0;
        int opRedCount = 0;
        int opBlockedCount = 0;
        int opSubstantialCount = 0;

        int stallWaitSystemCount = 0;
        int stallDisputeCount = 0;
        int stallHoldCount = 0;
        int stallScopeCount = 0;
        int stallWaitDataCompletedCount = 0;
        int stallPendingFollowUpCount = 0;
        int stallPendingCancelCount = 0;
        int stallInternalCount = 0;
        int substantialTotalCount = 0;

        double sumProgress = 0.0;
        double sumSpi = 0.0;
        double sumCpi = 0.0;
        double sumPv = 0.0;
        double sumEv = 0.0;
        double sumAc = 0.0;
        double sumSv = 0.0;
        double sumCv = 0.0;

        System.Collections.Generic.HashSet<string> pmSet = new System.Collections.Generic.HashSet<string>();
        System.Collections.Generic.HashSet<string> teamSet = new System.Collections.Generic.HashSet<string>();

        for (int i = 0; i < projects.Count; i++)
        {
            ProjectRecord p = projects[i];
            WbsRecord rWbs = rootWbsByProj.ContainsKey(p.ProjNum) ? rootWbsByProj[p.ProjNum] : null;
            System.Collections.Generic.List<ActivityRecord> pActs = actsByProj.ContainsKey(p.ProjNum)
                ? actsByProj[p.ProjNum]
                : new System.Collections.Generic.List<ActivityRecord>();

            ProjectSummaryDto dto = this._healthCalc.ComputeProjectSummary(p, rWbs, pActs, asOfDate);

            // 若有外部受阻專案過濾 (filter_blocked)
            if (query != null && !string.IsNullOrEmpty(query.FilterBlocked))
            {
                string fb = query.FilterBlocked.Trim().ToLowerInvariant();
                if (fb == "exclude_external" && (dto.StallType == "EXTERNAL" || dto.StallType == "COMMERCIAL"))
                {
                    continue;
                }
                if (fb == "only_external" && dto.StallType != "EXTERNAL" && dto.StallType != "COMMERCIAL")
                {
                    continue;
                }
            }

            // 停滯原因篩選
            if (query != null &&
                !string.IsNullOrEmpty(query.StallReasonFilter) &&
                !string.Equals(query.StallReasonFilter, "ALL", System.StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(dto.StallReason, query.StallReasonFilter.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // 實質完工待收尾篩選
            if (query != null && !string.IsNullOrEmpty(query.IsSubstantialFilter))
            {
                bool reqSub = string.Equals(query.IsSubstantialFilter, "true", System.StringComparison.OrdinalIgnoreCase);
                if (dto.IsSubstantiallyCompleted != reqSub)
                {
                    continue;
                }
            }

            // 若有指定健康度燈號篩選，於此處過濾 (支援依整體燈號或內部執行燈號比對)
            if (query != null &&
                !string.IsNullOrEmpty(query.HealthFilter) &&
                !string.Equals(query.HealthFilter, "ALL", System.StringComparison.OrdinalIgnoreCase))
            {
                bool matchRaw = string.Equals(dto.HealthStatus, query.HealthFilter, System.StringComparison.OrdinalIgnoreCase);
                bool matchOp = string.Equals(dto.OperationalHealth, query.HealthFilter, System.StringComparison.OrdinalIgnoreCase);
                if (!matchRaw && !matchOp)
                {
                    continue;
                }
            }

            summaries.Add(dto);
            if (!string.IsNullOrEmpty(dto.PmId)) pmSet.Add(dto.PmId);
            if (!string.IsNullOrEmpty(dto.TeamId)) teamSet.Add(dto.TeamId);

            string stLower = (dto.State ?? "").ToLowerInvariant();
            if (stLower == "active") activeCount++;
            else if (stLower == "closed" || stLower == "completed") closedCount++;
            else pendingCount++;

            if (dto.HealthStatus == "RED") redCount++;
            else if (dto.HealthStatus == "YELLOW") yellowCount++;
            else greenCount++;

            // 內部執行健康度統計
            if (dto.OperationalHealth == "RED") opRedCount++;
            else if (dto.OperationalHealth == "YELLOW") opAmberCount++;
            else if (dto.OperationalHealth == "BLOCKED") opBlockedCount++;
            else if (dto.OperationalHealth == "SUBSTANTIAL") opSubstantialCount++;
            else opGreenCount++;

            // 停滯阻礙細分類統計
            if (dto.StallReason == "wait_cust_system") stallWaitSystemCount++;
            else if (dto.StallReason == "commercial_dispute") stallDisputeCount++;
            else if (dto.StallReason == "cust_hold") stallHoldCount++;
            else if (dto.StallReason == "cust_scope_change") stallScopeCount++;
            else if (dto.StallReason == "wait_data_completed") stallWaitDataCompletedCount++;
            else if (dto.StallReason == "pending_follow_up") stallPendingFollowUpCount++;
            else if (dto.StallReason == "pending_cancel") stallPendingCancelCount++;
            else if (dto.StallReason == "internal_bottleneck") stallInternalCount++;

            if (dto.IsSubstantiallyCompleted) substantialTotalCount++;

            // 暫停-待追蹤 / 暫停-待取消 配合專案狀態，不計入總逾期任務延遲統計
            if (dto.StallReason != "pending_follow_up" && dto.StallReason != "pending_cancel")
            {
                totalOverdueTasks += dto.OverdueTasks;
            }
            sumProgress += dto.ActualProgress;
            sumSpi += dto.Spi;
            sumCpi += dto.Cpi;
            sumPv += dto.PlannedValue;
            sumEv += dto.EarnedValue;
            sumAc += dto.ActualCost;
            sumSv += dto.ScheduleVariance;
            sumCv += dto.CostVariance;
        }

        int totalProj = summaries.Count;
        double avgProgress = totalProj > 0 ? System.Math.Round(sumProgress / totalProj, 1) : 0.0;
        double avgSpi = totalProj > 0 ? System.Math.Round(sumSpi / totalProj, 2) : 0.0;
        double avgCpi = totalProj > 0 ? System.Math.Round(sumCpi / totalProj, 2) : 0.0;
        double greenPct = totalProj > 0 ? System.Math.Round((double)greenCount / totalProj * 100.0, 1) : 0.0;
        double yellowPct = totalProj > 0 ? System.Math.Round((double)yellowCount / totalProj * 100.0, 1) : 0.0;
        double redPct = totalProj > 0 ? System.Math.Round((double)redCount / totalProj * 100.0, 1) : 0.0;

        double opGreenPct = totalProj > 0 ? System.Math.Round((double)opGreenCount / totalProj * 100.0, 1) : 0.0;
        double opAmberPct = totalProj > 0 ? System.Math.Round((double)opAmberCount / totalProj * 100.0, 1) : 0.0;
        double opRedPct = totalProj > 0 ? System.Math.Round((double)opRedCount / totalProj * 100.0, 1) : 0.0;
        double opBlockedPct = totalProj > 0 ? System.Math.Round((double)opBlockedCount / totalProj * 100.0, 1) : 0.0;
        double opSubstantialPct = totalProj > 0 ? System.Math.Round((double)opSubstantialCount / totalProj * 100.0, 1) : 0.0;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"status\":\"success\",");
        sb.Append("\"user_context\":").Append(SerializeUserContext(userCtx)).Append(",");
        sb.Append("\"effective_team_filter\":\"").Append(EscapeJson(query.TeamId ?? "ALL")).Append("\",");
        sb.Append("\"summary\":{");
        sb.Append("\"total_projects\":").Append(totalProj).Append(",");
        sb.Append("\"active_projects\":").Append(activeCount).Append(",");
        sb.Append("\"closed_projects\":").Append(closedCount).Append(",");
        sb.Append("\"pending_projects\":").Append(pendingCount).Append(",");
        sb.Append("\"avg_progress\":").Append(FormatNum(avgProgress)).Append(",");
        sb.Append("\"total_overdue_tasks\":").Append(totalOverdueTasks).Append(",");
        sb.Append("\"total_pm_count\":").Append(pmSet.Count).Append(",");
        sb.Append("\"total_team_count\":").Append(teamSet.Count);
        sb.Append("},");

        sb.Append("\"rag_status\":{");
        sb.Append("\"green_count\":").Append(greenCount).Append(",");
        sb.Append("\"amber_count\":").Append(yellowCount).Append(",");
        sb.Append("\"red_count\":").Append(redCount).Append(",");
        sb.Append("\"green_percent\":").Append(FormatNum(greenPct)).Append(",");
        sb.Append("\"amber_percent\":").Append(FormatNum(yellowPct)).Append(",");
        sb.Append("\"red_percent\":").Append(FormatNum(redPct));
        sb.Append("},");

        sb.Append("\"operational_rag\":{");
        sb.Append("\"green_count\":").Append(opGreenCount).Append(",");
        sb.Append("\"amber_count\":").Append(opAmberCount).Append(",");
        sb.Append("\"red_count\":").Append(opRedCount).Append(",");
        sb.Append("\"blocked_count\":").Append(opBlockedCount).Append(",");
        sb.Append("\"substantial_count\":").Append(opSubstantialCount).Append(",");
        sb.Append("\"green_percent\":").Append(FormatNum(opGreenPct)).Append(",");
        sb.Append("\"amber_percent\":").Append(FormatNum(opAmberPct)).Append(",");
        sb.Append("\"red_percent\":").Append(FormatNum(opRedPct)).Append(",");
        sb.Append("\"blocked_percent\":").Append(FormatNum(opBlockedPct)).Append(",");
        sb.Append("\"substantial_percent\":").Append(FormatNum(opSubstantialPct));
        sb.Append("},");

        sb.Append("\"stall_summary\":{");
        sb.Append("\"total_blocked\":").Append(opBlockedCount).Append(",");
        sb.Append("\"wait_cust_system_count\":").Append(stallWaitSystemCount).Append(",");
        sb.Append("\"commercial_dispute_count\":").Append(stallDisputeCount).Append(",");
        sb.Append("\"cust_hold_count\":").Append(stallHoldCount).Append(",");
        sb.Append("\"cust_scope_change_count\":").Append(stallScopeCount).Append(",");
        sb.Append("\"wait_data_completed_count\":").Append(stallWaitDataCompletedCount).Append(",");
        sb.Append("\"pending_follow_up_count\":").Append(stallPendingFollowUpCount).Append(",");
        sb.Append("\"pending_cancel_count\":").Append(stallPendingCancelCount).Append(",");
        sb.Append("\"internal_bottleneck_count\":").Append(stallInternalCount);
        sb.Append("},");

        sb.Append("\"substantially_completed_count\":").Append(substantialTotalCount).Append(",");

        sb.Append("\"evm_summary\":{");
        sb.Append("\"avg_spi\":").Append(FormatNum(avgSpi)).Append(",");
        sb.Append("\"avg_cpi\":").Append(FormatNum(avgCpi)).Append(",");
        sb.Append("\"total_planned_value\":").Append(FormatNum(System.Math.Round(sumPv, 2))).Append(",");
        sb.Append("\"total_earned_value\":").Append(FormatNum(System.Math.Round(sumEv, 2))).Append(",");
        sb.Append("\"total_actual_cost\":").Append(FormatNum(System.Math.Round(sumAc, 2))).Append(",");
        sb.Append("\"total_cn_sv\":").Append(FormatNum(System.Math.Round(sumSv, 2))).Append(",");
        sb.Append("\"total_cn_cv\":").Append(FormatNum(System.Math.Round(sumCv, 2)));
        sb.Append("},");

        sb.Append("\"team_performance\":").Append(BuildGroupPerformanceJson(summaries, true)).Append(",");
        sb.Append("\"pm_performance\":").Append(BuildGroupPerformanceJson(summaries, false)).Append(",");

        sb.Append("\"projects\":[");
        for (int i = 0; i < summaries.Count; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(SerializeProjectSummary(summaries[i]));
        }
        sb.Append("]");
        sb.Append("}");
        return sb.ToString();
    }

    /// <summary>
    /// 路由 2：GET /api/v1/dashboard/project/{proj_num} — 單一專案深度進度分析 (含 Ph1~12、WBS階段偏差、成員負荷)
    /// </summary>
    public string GetProjectDetailJson(int projNum, System.DateTime asOfDate)
    {
        ProjectRecord proj = this._repo.GetProjectByNumber(projNum);
        if (proj == null)
        {
            return "{\"status\":\"error\",\"message\":\"找不到專案編號 " + projNum.ToString() + "\"}";
        }

        System.Collections.Generic.List<int> nums = new System.Collections.Generic.List<int> { proj.ProjNum };
        System.Collections.Generic.List<string> wbsIds = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrEmpty(proj.WbsId)) wbsIds.Add(proj.WbsId);

        System.Collections.Generic.List<WbsRecord> allWbs = this._repo.GetWbsHierarchy(nums, wbsIds);
        System.Collections.Generic.List<ActivityRecord> acts = this._repo.GetActivitiesWithAssignments(nums);
        System.Collections.Generic.List<ProjectRecord> singleProjList = new System.Collections.Generic.List<ProjectRecord> { proj };
        System.Collections.Generic.List<WorkTimeRecordEntry> wtRecords = this._repo.GetWorkTimeRecords(singleProjList);

        WbsRecord rootWbs = null;
        for (int i = 0; i < allWbs.Count; i++)
        {
            if (allWbs[i].IsTop || allWbs[i].Id == proj.WbsId)
            {
                rootWbs = allWbs[i];
                break;
            }
        }

        ProjectSummaryDto projSummary = this._healthCalc.ComputeProjectSummary(proj, rootWbs, acts, asOfDate);
        System.Collections.Generic.List<WbsStageAnalyticsDto> mainStages =
            this._stageAnalyzer.AnalyzeMainStages(proj.WbsId, allWbs, acts, asOfDate);
        System.Collections.Generic.List<AssigneeWorkloadDto> assignees =
            this._workloadAggregator.AggregateByAssigneeWithWorkTime(singleProjList, acts, wtRecords, asOfDate);

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"status\":\"success\",");
        sb.Append("\"project\":").Append(SerializeProjectSummary(projSummary)).Append(",");
        sb.Append("\"wbs_items\":[");
        for (int i = 0; i < mainStages.Count; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(SerializeWbsStageNode(mainStages[i], false));
        }
        sb.Append("],");
        sb.Append("\"assignees\":[");
        for (int i = 0; i < assignees.Count; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(SerializeAssignee(assignees[i]));
        }
        sb.Append("]");
        sb.Append("}");
        return sb.ToString();
    }

    /// <summary>
    /// 路由 3：GET /api/v1/dashboard/wbs/{proj_num} — 單一專案完整 WBS 樹狀結構與各階段時程偏差分析
    /// </summary>
    public string GetWbsAnalysisJson(int projNum, System.DateTime asOfDate)
    {
        ProjectRecord proj = this._repo.GetProjectByNumber(projNum);
        if (proj == null)
        {
            return "{\"status\":\"error\",\"message\":\"找不到專案編號 " + projNum.ToString() + "\"}";
        }

        System.Collections.Generic.List<int> nums = new System.Collections.Generic.List<int> { proj.ProjNum };
        System.Collections.Generic.List<string> wbsIds = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrEmpty(proj.WbsId)) wbsIds.Add(proj.WbsId);

        System.Collections.Generic.List<WbsRecord> allWbs = this._repo.GetWbsHierarchy(nums, wbsIds);
        System.Collections.Generic.List<ActivityRecord> acts = this._repo.GetActivitiesWithAssignments(nums);

        System.Collections.Generic.List<WbsStageAnalyticsDto> tree =
            this._stageAnalyzer.BuildWbsTree(proj.WbsId, allWbs, acts, asOfDate);

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"status\":\"success\",");
        sb.Append("\"proj_num\":").Append(proj.ProjNum).Append(",");
        sb.Append("\"project_name\":\"").Append(EscapeJson(proj.Name)).Append("\",");
        sb.Append("\"wbs_tree\":[");
        for (int i = 0; i < tree.Count; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(SerializeWbsStageNode(tree[i], true));
        }
        sb.Append("]");
        sb.Append("}");
        return sb.ToString();
    }

    /// <summary>
    /// 路由 4：GET /api/v1/dashboard/assignees — 跨專案或單一專案成員任務負荷與工時回報統計
    /// </summary>
    public string GetAssigneeWorkloadJson(AnalyticsQueryDto query, System.DateTime asOfDate)
    {
        if (query == null) query = new AnalyticsQueryDto();
        UserContextDto userCtx = ApplyUserTeamAccessPolicy(query);

        System.Collections.Generic.List<ProjectRecord> projs = new System.Collections.Generic.List<ProjectRecord>();
        System.Collections.Generic.List<int> projNums = new System.Collections.Generic.List<int>();

        if (query.ProjNum > 0)
        {
            ProjectRecord singleProj = this._repo.GetProjectByNumber(query.ProjNum);
            if (singleProj != null)
            {
                projs.Add(singleProj);
                projNums.Add(singleProj.ProjNum);
            }
            else
            {
                projNums.Add(query.ProjNum);
            }
        }
        else
        {
            System.Collections.Generic.List<ProjectRecord> rawProjs = this._repo.GetProjects(query);
            // 若有設定健康度燈號篩選，先計算專案健康度並過濾出符合條件的專案
            if (!string.IsNullOrEmpty(query.HealthFilter) &&
                !string.Equals(query.HealthFilter, "ALL", System.StringComparison.OrdinalIgnoreCase) &&
                rawProjs.Count > 0)
            {
                System.Collections.Generic.List<int> tempNums = new System.Collections.Generic.List<int>();
                System.Collections.Generic.List<string> tempWbsIds = new System.Collections.Generic.List<string>();
                for (int i = 0; i < rawProjs.Count; i++)
                {
                    if (rawProjs[i].ProjNum > 0) tempNums.Add(rawProjs[i].ProjNum);
                    if (!string.IsNullOrEmpty(rawProjs[i].WbsId)) tempWbsIds.Add(rawProjs[i].WbsId);
                }
                System.Collections.Generic.List<WbsRecord> allWbs = this._repo.GetWbsHierarchy(tempNums, tempWbsIds);
                System.Collections.Generic.List<ActivityRecord> allActs = this._repo.GetActivitiesWithAssignments(tempNums);
                System.Collections.Generic.Dictionary<int, WbsRecord> rootWbsByProj = new System.Collections.Generic.Dictionary<int, WbsRecord>();
                for (int i = 0; i < allWbs.Count; i++)
                {
                    if (allWbs[i].IsTop && !rootWbsByProj.ContainsKey(allWbs[i].ProjNum))
                    {
                        rootWbsByProj[allWbs[i].ProjNum] = allWbs[i];
                    }
                }
                System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ActivityRecord>> actsByProj =
                    new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ActivityRecord>>();
                for (int i = 0; i < allActs.Count; i++)
                {
                    int pn = allActs[i].ProjNum;
                    if (!actsByProj.ContainsKey(pn)) actsByProj[pn] = new System.Collections.Generic.List<ActivityRecord>();
                    actsByProj[pn].Add(allActs[i]);
                }
                for (int i = 0; i < rawProjs.Count; i++)
                {
                    ProjectRecord rp = rawProjs[i];
                    WbsRecord rw = rootWbsByProj.ContainsKey(rp.ProjNum) ? rootWbsByProj[rp.ProjNum] : null;
                    System.Collections.Generic.List<ActivityRecord> pa = actsByProj.ContainsKey(rp.ProjNum)
                        ? actsByProj[rp.ProjNum]
                        : new System.Collections.Generic.List<ActivityRecord>();
                    ProjectSummaryDto sDto = this._healthCalc.ComputeProjectSummary(rp, rw, pa, asOfDate);
                    if (string.Equals(sDto.HealthStatus, query.HealthFilter, System.StringComparison.OrdinalIgnoreCase))
                    {
                        projs.Add(rp);
                        if (rp.ProjNum > 0) projNums.Add(rp.ProjNum);
                    }
                }
            }
            else
            {
                projs = rawProjs;
                for (int i = 0; i < projs.Count; i++)
                {
                    if (projs[i].ProjNum > 0) projNums.Add(projs[i].ProjNum);
                }
            }
        }

        System.Collections.Generic.List<ActivityRecord> acts = this._repo.GetActivitiesWithAssignments(projNums);
        System.Collections.Generic.List<WorkTimeRecordEntry> wtRecords = this._repo.GetWorkTimeRecords(projs);
        System.Collections.Generic.List<AssigneeWorkloadDto> assignees =
            this._workloadAggregator.AggregateByAssigneeWithWorkTime(projs, acts, wtRecords, asOfDate);

        double totalReportedHours = 0.0;
        for (int i = 0; i < assignees.Count; i++)
        {
            totalReportedHours += assignees[i].ReportedWorkHours;
        }
        double totalReportedDays = System.Math.Round(totalReportedHours / 8.0, 2, System.MidpointRounding.AwayFromZero);
        totalReportedHours = System.Math.Round(totalReportedHours, 1);

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"status\":\"success\",");
        sb.Append("\"user_context\":").Append(SerializeUserContext(userCtx)).Append(",");
        sb.Append("\"effective_team_filter\":\"").Append(EscapeJson(query.TeamId ?? "ALL")).Append("\",");
        sb.Append("\"total_reported_hours\":").Append(FormatNum(totalReportedHours)).Append(",");
        sb.Append("\"total_reported_days\":").Append(FormatNum(totalReportedDays)).Append(",");
        sb.Append("\"assignees\":[");
        for (int i = 0; i < assignees.Count; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(SerializeAssignee(assignees[i]));
        }
        sb.Append("]}");
        return sb.ToString();
    }

    private static string BuildGroupPerformanceJson(
        System.Collections.Generic.List<ProjectSummaryDto> projects,
        bool groupByTeam
    )
    {
        System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<ProjectSummaryDto>> groups =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<ProjectSummaryDto>>();

        for (int i = 0; i < projects.Count; i++)
        {
            ProjectSummaryDto p = projects[i];
            string key = groupByTeam
                ? (string.IsNullOrEmpty(p.TeamId) ? "UNSPECIFIED" : p.TeamId)
                : (string.IsNullOrEmpty(p.PmId) ? "UNSPECIFIED" : p.PmId);

            if (!groups.ContainsKey(key))
            {
                groups[key] = new System.Collections.Generic.List<ProjectSummaryDto>();
            }
            groups[key].Add(p);
        }

        System.Collections.Generic.List<string> sortedKeys =
            new System.Collections.Generic.List<string>(groups.Keys);
        sortedKeys.Sort(delegate(string a, string b)
        {
            int cCmp = groups[b].Count.CompareTo(groups[a].Count);
            if (cCmp != 0) return cCmp;
            return string.Compare(a, b, System.StringComparison.Ordinal);
        });

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("[");
        bool first = true;
        for (int kIdx = 0; kIdx < sortedKeys.Count; kIdx++)
        {
            string groupKey = sortedKeys[kIdx];
            System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.List<ProjectSummaryDto>> kv =
                new System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.List<ProjectSummaryDto>>(groupKey, groups[groupKey]);
            if (!first) sb.Append(",");
            first = false;

            System.Collections.Generic.List<ProjectSummaryDto> list = kv.Value;
            string name = groupByTeam ? list[0].TeamName : list[0].PmName;
            double spiSum = 0.0;
            double cpiSum = 0.0;
            double progSum = 0.0;
            int g = 0, y = 0, r = 0;

            for (int i = 0; i < list.Count; i++)
            {
                spiSum += list[i].Spi;
                cpiSum += list[i].Cpi;
                progSum += list[i].ActualProgress;
                if (list[i].HealthStatus == "RED") r++;
                else if (list[i].HealthStatus == "YELLOW") y++;
                else g++;
            }

            int cnt = list.Count;
            sb.Append("{");
            if (groupByTeam)
            {
                sb.Append("\"team_id\":\"").Append(EscapeJson(kv.Key)).Append("\",");
                sb.Append("\"team_name\":\"").Append(EscapeJson(name)).Append("\",");
            }
            else
            {
                sb.Append("\"pm_id\":\"").Append(EscapeJson(kv.Key)).Append("\",");
                sb.Append("\"pm_name\":\"").Append(EscapeJson(name)).Append("\",");
            }
            sb.Append("\"project_count\":").Append(cnt).Append(",");
            sb.Append("\"avg_progress\":").Append(FormatNum(System.Math.Round(progSum / cnt, 1))).Append(",");
            sb.Append("\"avg_spi\":").Append(FormatNum(System.Math.Round(spiSum / cnt, 2))).Append(",");
            sb.Append("\"avg_cpi\":").Append(FormatNum(System.Math.Round(cpiSum / cnt, 2))).Append(",");
            sb.Append("\"green_count\":").Append(g).Append(",");
            sb.Append("\"amber_count\":").Append(y).Append(",");
            sb.Append("\"red_count\":").Append(r);
            sb.Append("}");
        }
        sb.Append("]");
        return sb.ToString();
    }

    private static string SerializeProjectSummary(ProjectSummaryDto p)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"id\":\"").Append(EscapeJson(p.Id)).Append("\",");
        sb.Append("\"proj_num\":").Append(p.ProjNum).Append(",");
        sb.Append("\"project_name\":\"").Append(EscapeJson(p.ProjectName)).Append("\",");
        sb.Append("\"project_type\":\"").Append(EscapeJson(p.ProjectType)).Append("\",");
        sb.Append("\"classification\":\"").Append(EscapeJson(p.Classification)).Append("\",");
        sb.Append("\"territory\":\"").Append(EscapeJson(p.Territory)).Append("\",");
        sb.Append("\"project_mode\":\"").Append(EscapeJson(p.ProjectMode)).Append("\",");
        sb.Append("\"customer_name\":\"").Append(EscapeJson(p.CustomerName)).Append("\",");
        sb.Append("\"po_number\":\"").Append(EscapeJson(p.PoNumber)).Append("\",");
        sb.Append("\"state\":\"").Append(EscapeJson(p.State)).Append("\",");
        sb.Append("\"pm_id\":\"").Append(EscapeJson(p.PmId)).Append("\",");
        sb.Append("\"pm_name\":\"").Append(EscapeJson(p.PmName)).Append("\",");
        sb.Append("\"manager_name\":\"").Append(EscapeJson(p.ManagerName)).Append("\",");
        sb.Append("\"team_id\":\"").Append(EscapeJson(p.TeamId)).Append("\",");
        sb.Append("\"team_name\":\"").Append(EscapeJson(p.TeamName)).Append("\",");
        sb.Append("\"wbs_id\":\"").Append(EscapeJson(p.WbsId)).Append("\",");
        sb.Append("\"percent_complete\":").Append(FormatNum(p.ActualProgress)).Append(",");
        sb.Append("\"actual_progress\":").Append(FormatNum(p.ActualProgress)).Append(",");
        sb.Append("\"expected_progress\":").Append(FormatNum(p.ExpectedProgress)).Append(",");
        sb.Append("\"progress_gap\":").Append(FormatNum(p.ProgressGap)).Append(",");
        sb.Append("\"health_status\":\"").Append(EscapeJson(p.HealthStatus)).Append("\",");
        sb.Append("\"rag_status\":\"").Append(EscapeJson(p.RagStatus)).Append("\",");
        sb.Append("\"bcs_status_label\":\"").Append(EscapeJson(p.BcsStatusLabel)).Append("\",");
        sb.Append("\"bcs_status_color\":\"").Append(EscapeJson(p.BcsStatusColor)).Append("\",");
        sb.Append("\"compl_category\":\"").Append(EscapeJson(p.ComplCategory)).Append("\",");
        sb.Append("\"delay_days\":").Append(p.DelayDays).Append(",");
        sb.Append("\"pending_days\":").Append(p.PendingDays).Append(",");
        sb.Append("\"stall_reason\":\"").Append(EscapeJson(p.StallReason)).Append("\",");
        sb.Append("\"stall_type\":\"").Append(EscapeJson(p.StallType)).Append("\",");
        sb.Append("\"stall_reason_label\":\"").Append(EscapeJson(p.StallReasonLabel)).Append("\",");
        sb.Append("\"is_substantially_completed\":").Append(p.IsSubstantiallyCompleted ? "true" : "false").Append(",");
        sb.Append("\"operational_health\":\"").Append(EscapeJson(p.OperationalHealth)).Append("\",");
        sb.Append("\"operational_rag\":\"").Append(EscapeJson(p.OperationalRag)).Append("\",");
        sb.Append("\"adjusted_delay_days\":").Append(p.AdjustedDelayDays).Append(",");
        sb.Append("\"spi\":").Append(FormatNum(p.Spi)).Append(",");
        sb.Append("\"cpi\":").Append(FormatNum(p.Cpi)).Append(",");
        sb.Append("\"planned_value\":").Append(FormatNum(p.PlannedValue)).Append(",");
        sb.Append("\"earned_value\":").Append(FormatNum(p.EarnedValue)).Append(",");
        sb.Append("\"actual_cost\":").Append(FormatNum(p.ActualCost)).Append(",");
        sb.Append("\"cn_sv\":").Append(FormatNum(p.ScheduleVariance)).Append(",");
        sb.Append("\"cn_cv\":").Append(FormatNum(p.CostVariance)).Append(",");
        sb.Append("\"exp_mandays\":").Append(FormatNum(p.ExpMandays)).Append(",");
        sb.Append("\"rollup_work_est\":").Append(FormatNum(p.RollupWorkEst)).Append(",");
        sb.Append("\"remainder_hours\":").Append(FormatNum(p.RemainderHours)).Append(",");
        sb.Append("\"budget_exec_rate\":").Append(FormatNum(p.BudgetExecRate)).Append(",");
        sb.Append("\"total_tasks\":").Append(p.TotalTasks).Append(",");
        sb.Append("\"completed_tasks\":").Append(p.CompletedTasks).Append(",");
        sb.Append("\"in_progress_tasks\":").Append(p.InProgressTasks).Append(",");
        sb.Append("\"not_started_tasks\":").Append(p.NotStartedTasks).Append(",");
        sb.Append("\"overdue_tasks\":").Append(p.OverdueTasks).Append(",");
        sb.Append("\"critical_task_count\":").Append(p.CriticalTaskCount).Append(",");
        sb.Append("\"critical_overdue_count\":").Append(p.CriticalOverdueCount).Append(",");
        sb.Append("\"milestone_count\":").Append(p.MilestoneCount).Append(",");
        sb.Append("\"milestone_completed_count\":").Append(p.MilestoneCompletedCount).Append(",");
        sb.Append("\"sched_start\":\"").Append(EscapeJson(p.SchedStart)).Append("\",");
        sb.Append("\"sched_due\":\"").Append(EscapeJson(p.SchedDue)).Append("\",");
        sb.Append("\"init_plan_start\":\"").Append(EscapeJson(p.InitPlanStart)).Append("\",");
        sb.Append("\"init_plan_finish\":\"").Append(EscapeJson(p.InitPlanFinish)).Append("\",");
        sb.Append("\"act_start\":\"").Append(EscapeJson(p.ActStart)).Append("\",");
        sb.Append("\"act_finish\":\"").Append(EscapeJson(p.ActFinish)).Append("\",");
        sb.Append("\"phases\":[");
        for (int i = 0; i < p.Phases.Count; i++)
        {
            if (i > 0) sb.Append(",");
            PhaseIndicatorDto ph = p.Phases[i];
            sb.Append("{");
            sb.Append("\"phase_no\":").Append(ph.PhaseNumber).Append(",");
            sb.Append("\"label\":\"").Append(EscapeJson(ph.PhaseLabel)).Append("\",");
            sb.Append("\"percent_compl\":").Append(ph.PercentCompl).Append(",");
            sb.Append("\"raw_color\":\"").Append(EscapeJson(ph.RawStatusColor)).Append("\",");
            sb.Append("\"light\":\"").Append(EscapeJson(ph.NormalizedLight)).Append("\",");
            sb.Append("\"hex_color\":\"").Append(EscapeJson(ph.DisplayHexColor)).Append("\"");
            sb.Append("}");
        }
        sb.Append("]");
        sb.Append("}");
        return sb.ToString();
    }

    private static string SerializeWbsStageNode(WbsStageAnalyticsDto w, bool includeChildren)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"wbs_id\":\"").Append(EscapeJson(w.WbsId)).Append("\",");
        sb.Append("\"parent_wbs_id\":\"").Append(EscapeJson(w.ParentWbsId)).Append("\",");
        sb.Append("\"wbs_code\":\"").Append(EscapeJson(w.WbsCode)).Append("\",");
        sb.Append("\"wbs_name\":\"").Append(EscapeJson(w.StageName)).Append("\",");
        sb.Append("\"classification\":\"").Append(EscapeJson(w.Classification)).Append("\",");
        sb.Append("\"level\":").Append(w.Level).Append(",");
        sb.Append("\"completion\":").Append(FormatNum(w.ActualCompletion)).Append(",");
        sb.Append("\"expected_completion\":").Append(FormatNum(w.ExpectedCompletion)).Append(",");
        sb.Append("\"completion_variance\":").Append(FormatNum(w.CompletionVariance)).Append(",");
        sb.Append("\"schedule_variance_days\":").Append(w.ScheduleVarianceDays).Append(",");
        sb.Append("\"sched_start\":\"").Append(EscapeJson(w.SchedStart)).Append("\",");
        sb.Append("\"sched_due\":\"").Append(EscapeJson(w.SchedDue)).Append("\",");
        sb.Append("\"act_start\":\"").Append(EscapeJson(w.ActStart)).Append("\",");
        sb.Append("\"ev\":").Append(FormatNum(w.Ev)).Append(",");
        sb.Append("\"pv\":").Append(FormatNum(w.Pv)).Append(",");
        sb.Append("\"ac\":").Append(FormatNum(w.Ac)).Append(",");
        sb.Append("\"spi\":").Append(FormatNum(w.Spi)).Append(",");
        sb.Append("\"cpi\":").Append(FormatNum(w.Cpi)).Append(",");
        sb.Append("\"sv\":").Append(FormatNum(w.Sv)).Append(",");
        sb.Append("\"cv\":").Append(FormatNum(w.Cv)).Append(",");
        sb.Append("\"rollup_status\":\"").Append(EscapeJson(w.RollupStatus)).Append("\",");
        sb.Append("\"rag_status\":\"").Append(EscapeJson(w.RagStatus)).Append("\",");
        sb.Append("\"health_light\":\"").Append(EscapeJson(w.HealthLight)).Append("\",");
        sb.Append("\"total_tasks\":").Append(w.TotalTasks).Append(",");
        sb.Append("\"completed_tasks\":").Append(w.CompletedTasks).Append(",");
        sb.Append("\"in_progress_tasks\":").Append(w.InProgressTasks).Append(",");
        sb.Append("\"not_started_tasks\":").Append(w.NotStartedTasks).Append(",");
        sb.Append("\"overdue_tasks\":").Append(w.OverdueTasks);

        if (includeChildren)
        {
            sb.Append(",\"children\":[");
            for (int i = 0; i < w.Children.Count; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append(SerializeWbsStageNode(w.Children[i], true));
            }
            sb.Append("]");
        }
        sb.Append("}");
        return sb.ToString();
    }

    private static string SerializeUserContext(UserContextDto u)
    {
        if (u == null) u = new UserContextDto();
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"user_id\":\"").Append(EscapeJson(u.UserId)).Append("\",");
        sb.Append("\"login_name\":\"").Append(EscapeJson(u.LoginName)).Append("\",");
        sb.Append("\"user_name\":\"").Append(EscapeJson(u.UserName)).Append("\",");
        sb.Append("\"team_id\":\"").Append(EscapeJson(u.TeamId)).Append("\",");
        sb.Append("\"raw_team_keyed_name\":\"").Append(EscapeJson(u.RawTeamKeyedName)).Append("\",");
        sb.Append("\"team_code\":\"").Append(EscapeJson(u.TeamCode)).Append("\",");
        sb.Append("\"value_score\":\"").Append(EscapeJson(u.ValueScore)).Append("\",");
        sb.Append("\"is_managed_exec_team\":").Append(u.IsManagedExecTeam ? "true" : "false").Append(",");
        sb.Append("\"is_high_privilege_score\":").Append(u.IsHighPrivilegeScore ? "true" : "false").Append(",");
        sb.Append("\"is_team_restricted\":").Append(u.IsTeamRestricted ? "true" : "false").Append(",");
        sb.Append("\"default_team_filter\":\"").Append(EscapeJson(u.DefaultTeamFilter)).Append("\"");
        sb.Append("}");
        return sb.ToString();
    }

    private static string SerializeAssignee(AssigneeWorkloadDto a)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"assignee_id\":\"").Append(EscapeJson(a.AssigneeId)).Append("\",");
        sb.Append("\"assignee_name\":\"").Append(EscapeJson(a.AssigneeName)).Append("\",");
        sb.Append("\"total_tasks\":").Append(a.TotalTasks).Append(",");
        sb.Append("\"completed_tasks\":").Append(a.CompletedTasks).Append(",");
        sb.Append("\"in_progress_tasks\":").Append(a.InProgressTasks).Append(",");
        sb.Append("\"not_started_tasks\":").Append(a.NotStartedTasks).Append(",");
        sb.Append("\"overdue_tasks\":").Append(a.OverdueTasks).Append(",");
        sb.Append("\"critical_tasks\":").Append(a.CriticalTasks).Append(",");
        sb.Append("\"completion_rate\":").Append(FormatNum(a.CompletionRate)).Append(",");
        sb.Append("\"overdue_rate\":").Append(FormatNum(a.OverdueRate)).Append(",");
        sb.Append("\"total_est_hours\":").Append(FormatNum(a.TotalEstHours)).Append(",");
        sb.Append("\"total_actual_hours\":").Append(FormatNum(a.TotalActualHours)).Append(",");
        sb.Append("\"remaining_est_hours\":").Append(FormatNum(a.RemainingEstHours)).Append(",");
        sb.Append("\"reported_work_hours\":").Append(FormatNum(a.ReportedWorkHours)).Append(",");
        sb.Append("\"reported_work_days\":").Append(FormatNum(a.ReportedWorkDays)).Append(",");
        sb.Append("\"load_level\":\"").Append(EscapeJson(a.LoadLevel)).Append("\",");
        sb.Append("\"project_count\":").Append(a.ProjectCount).Append(",");
        sb.Append("\"project_worktime_breakdowns\":[");
        if (a.ProjectWorkTimeBreakdowns != null)
        {
            for (int i = 0; i < a.ProjectWorkTimeBreakdowns.Count; i++)
            {
                if (i > 0) sb.Append(",");
                ProjectWorkTimeBreakdownDto b = a.ProjectWorkTimeBreakdowns[i];
                sb.Append("{");
                sb.Append("\"project_id\":\"").Append(EscapeJson(b.ProjectId)).Append("\",");
                sb.Append("\"proj_num\":").Append(b.ProjNum).Append(",");
                sb.Append("\"project_name\":\"").Append(EscapeJson(b.ProjectName)).Append("\",");
                sb.Append("\"reported_hours\":").Append(FormatNum(b.ReportedHours)).Append(",");
                sb.Append("\"reported_days\":").Append(FormatNum(b.ReportedDays)).Append(",");
                sb.Append("\"record_count\":").Append(b.RecordCount);
                sb.Append("}");
            }
        }
        sb.Append("]");
        sb.Append("}");
        return sb.ToString();
    }

    private static string EscapeJson(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
    }

    private static string FormatNum(double val)
    {
        if (double.IsNaN(val) || double.IsInfinity(val)) return "0";
        return val.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}

// 重新開啟類別與函式供 Aras Method Wrapper 結尾之雙大括號 "} }" 閉合
public class MethodFooterPlaceholder
{
    public void NoOp()
    {

    }
}

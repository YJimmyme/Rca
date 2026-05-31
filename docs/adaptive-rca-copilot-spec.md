# Adaptive RCA Copilot — 開發規格書

**版本：** v0.1 (PoC)
**日期：** 2026-05-31
**狀態：** 草稿

---

## 目錄

1. [背景與問題陳述](#1-背景與問題陳述)
2. [系統定位與設計原則](#2-系統定位與設計原則)
3. [整體架構](#3-整體架構)
4. [元件規格](#4-元件規格)
   - 4.1 Hermes Desktop GUI
   - 4.2 Adaptive RCA Copilot
   - 4.3 adaptive_assess Guardrail
   - 4.4 RCA MCP Tools
   - 4.5 資料層
   - 4.6 Hermes Kanban Agent Pool
5. [自適應決策邏輯](#5-自適應決策邏輯)
6. [升級路徑規格](#6-升級路徑規格)
7. [資料模型](#7-資料模型)
8. [Guardrail 規則](#8-guardrail-規則)
9. [介面與整合規格](#9-介面與整合規格)
10. [PoC 範圍與限制](#10-poc-範圍與限制)
11. [後續開發藍圖](#11-後續開發藍圖)

---

## 1. 背景與問題陳述

### 1.1 現場痛點

製造現場發生異常時，工程師面對的不是「找不到原因」，而是「原因太多、無從收斂」的困境：

| 角色 | 常見陳述 |
|------|----------|
| 設備工程師 | 可能是真空不足 |
| 製程工程師 | 可能是保養後狀態不一致 |
| 品保工程師 | 缺陷集中在某幾個批次 |
| 現場工程師 | 資料裡有一堆 baseline、趨勢、歷史案例、SOP 紀錄 |

傳統做法要求工程師自己從分散資料中整理脈絡，再判斷「下一步要查什麼」，耗時且容易遺漏交叉線索。

### 1.2 核心需求

- **不只回答原因**：要協助判斷調查路徑是否已收斂
- **不急著定案**：先整理證據，再決定是否需要升級調查
- **可執行的下一步**：輸出要能直接轉換成調查任務或 workflow

---

## 2. 系統定位與設計原則

### 2.1 定位

Adaptive RCA Copilot **不是**取代工程師，而是讓工程師不必從零開始整理分散資料。

它回答的問題是：

> 現在最可能的方向是什麼？  
> 這個方向的證據夠不夠？  
> 要不要找其他 agent 交叉確認？  
> 需不需要變成一個正式調查 workflow？

### 2.2 設計原則

| 原則 | 說明 |
|------|------|
| **證據優先** | 沒有足夠證據時，不輸出最終答案，改為建議升級路徑 |
| **路徑透明** | 使用者看得到系統選了哪條路，以及為什麼 |
| **人在迴路** | 升級為 workflow 時，需人工核准才能派工 |
| **最小洩漏** | 回覆內容不得含有內部 ID、score、path 等系統資訊 |
| **自適應，不自作主張** | 系統選路徑，但決定最終行動的永遠是工程師 |

---

## 3. 整體架構

```
┌─────────────────────────────────────────────────────────────┐
│                   Hermes Desktop GUI                         │
│            (rca-assistant profile，自然語言輸入)              │
└───────────────────────────┬─────────────────────────────────┘
                            │ 使用者異常描述
                            ▼
┌─────────────────────────────────────────────────────────────┐
│               Adaptive RCA Copilot                           │
│                                                              │
│  1. 呼叫 RCA MCP tools 做快速取證                             │
│     (baseline / causal graph / knowledge retrieval)          │
│                                                              │
│  2. 載入 adaptive-rca-copilot skill                          │
│                                                              │
│  3. LLM 判斷升級路徑：                                        │
│     ├─ Path A：快速候選根因                                    │
│     ├─ Path B：多代理交叉驗證                                  │
│     └─ Path C：Agentic Workflow 草案                          │
└───────────────┬──────────────────────────┬──────────────────┘
                │                          │
                ▼ 輸出送審                  ▼ 升級派工
┌──────────────────────┐   ┌───────────────────────────────────┐
│  adaptive_assess      │   │     Hermes Kanban Agent Pool       │
│  (Guardrail)          │   │                                   │
│  - 格式驗證            │   │  analytical-tool agent            │
│  - Band/action 合法性  │   │  causal-graph-drafting agent      │
│  - Approval 檢查       │   │  knowledge-retrieval agent        │
│  - Evidence 充分性     │   │  (交叉驗證 / workflow 執行)        │
│  - 洩漏偵測            │   └───────────────────────────────────┘
└──────────────────────┘
                │
                ▼
┌─────────────────────────────────────────────────────────────┐
│                      資料層                                   │
│   SQLite DB │ Knowledge Base │ Causal Graph                  │
│   (baseline、製程履歷、維修紀錄、SOP、歷史案例)                 │
└─────────────────────────────────────────────────────────────┘
```

---

## 4. 元件規格

### 4.1 Hermes Desktop GUI

**職責：** 提供工程師輸入異常描述的入口，以及顯示 Copilot 回覆。

**入口 Profile：** `rca-assistant`

**輸入規格：**

| 欄位 | 類型 | 必填 | 說明 |
|------|------|------|------|
| `anomaly_description` | string | ✓ | 自然語言描述異常現象 |
| `equipment_id` | string | 選填 | 設備編號，有助縮小取證範圍 |
| `line_id` | string | 選填 | 線別 |
| `time_range` | object | 選填 | `{start, end}` ISO 8601 |
| `reporter_role` | enum | 選填 | `equipment / process / qa / engineer` |

**輸出顯示規格：**

- 顯示 Copilot 回覆（候選根因 / 升級建議 / workflow 草案）
- 顯示系統選擇的升級路徑（Path A / B / C）及理由
- 若為 Path C，顯示「待核准」狀態與核准按鈕
- **不得顯示**：內部 ID、score、graph path、raw SQL 結果

---

### 4.2 Adaptive RCA Copilot

**職責：** 系統智慧核心，負責取證→判斷→輸出。

#### 4.2.1 執行流程

```
Step 1  接收使用者輸入
Step 2  呼叫 RCA MCP tools 執行快速取證
          - get_baseline_stats(equipment_id, time_range)
          - query_causal_graph(anomaly_keywords)
          - retrieve_knowledge(description)
Step 3  彙整取證結果，計算 evidence_score
Step 4  載入 adaptive-rca-copilot skill
Step 5  LLM 依 evidence_score 與 complexity_signal 判斷升級路徑
Step 6  生成結構化輸出 (AssessmentPayload)
Step 7  送交 adaptive_assess 驗證
Step 8  通過驗證後回傳使用者
```

#### 4.2.2 skill 規格：`adaptive-rca-copilot`

```yaml
name: adaptive-rca-copilot
description: >
  Given forensic evidence, determine the appropriate RCA path
  and produce a structured assessment payload.
inputs:
  - anomaly_description: string
  - forensic_summary: ForensicSummary
  - context: RcaContext
outputs:
  - AssessmentPayload
decision_rules:
  - evidence_score >= 0.7 AND complexity_signal == LOW   → path_a
  - evidence_score < 0.7 OR complexity_signal == MEDIUM  → path_b
  - complexity_signal == HIGH OR cross_line == true       → path_c
```

#### 4.2.3 ForensicSummary 結構

```typescript
interface ForensicSummary {
  baseline_delta: number | null;       // 與 baseline 的偏差量
  causal_candidates: CausalNode[];     // 因果圖命中節點
  knowledge_hits: KnowledgeHit[];      // 知識庫命中條目
  evidence_score: number;              // 0.0–1.0，取證充分度
  complexity_signal: "LOW" | "MEDIUM" | "HIGH";
  cross_line: boolean;                 // 是否跨線別
  has_maintenance_record: boolean;     // 是否有近期維修紀錄
}
```

---

### 4.3 adaptive_assess Guardrail

**職責：** 輸出前的最後防線，不決定答案，只驗證格式與合規性。

**觸發時機：** Copilot 生成 AssessmentPayload 後，回傳使用者前強制執行。

#### 4.3.1 驗證項目

| 檢查項目 | 規則 | 失敗處理 |
|----------|------|----------|
| **格式驗證** | AssessmentPayload 符合 JSON Schema | 拒絕輸出，回傳格式錯誤 |
| **Band 合法性** | `band` 值在允許範圍內（A/B/C/UNKNOWN） | 拒絕輸出 |
| **Action 合法性** | `action` 值在允許清單內 | 拒絕輸出 |
| **Approval 需求** | Path C 必須帶 `requires_approval: true` | 強制補上 flag |
| **Evidence 充分性** | Path A 的 `evidence_score` 不得 < 0.5 | 降級為 Path B |
| **洩漏偵測** | `final_answer` 不得含內部 ID、score、path 字串 | 遮蔽或拒絕 |

#### 4.3.2 洩漏偵測規則

禁止出現在 `final_answer` 欄位的模式：

```
/node_id:\s*[A-Z0-9_]+/i
/score:\s*[\d.]+/i
/evidence_score/i
/causal_path/i
/\bpath_[abc]\b/i
/sqlite:\/\//i
/knowledge_id:\s*/i
```

---

### 4.4 RCA MCP Tools

**職責：** 快速取證工具組，由 Copilot 呼叫。

#### Tool 清單

| Tool 名稱 | 輸入 | 輸出 | 說明 |
|-----------|------|------|------|
| `get_baseline_stats` | `equipment_id`, `time_range` | `BaselineResult` | 讀取設備基準線統計 |
| `query_causal_graph` | `keywords[]` | `CausalNode[]` | 查詢因果關係圖 |
| `retrieve_knowledge` | `description` | `KnowledgeHit[]` | 知識庫語意檢索 |
| `fetch_maintenance_log` | `equipment_id`, `days` | `MaintenanceLog[]` | 讀取維修紀錄 |
| `get_process_history` | `lot_ids[]` | `ProcessRecord[]` | 批次製程履歷 |

#### get_baseline_stats 規格

```typescript
function get_baseline_stats(
  equipment_id: string,
  time_range: { start: string; end: string }
): BaselineResult {
  // Returns statistical summary vs. historical baseline
}

interface BaselineResult {
  mean: number;
  stddev: number;
  baseline_mean: number;
  baseline_stddev: number;
  delta_sigma: number;       // 偏差量（標準差倍數）
  sample_count: number;
}
```

#### query_causal_graph 規格

```typescript
function query_causal_graph(
  keywords: string[]
): CausalNode[] {
  // Traverses causal graph from symptom nodes
}

interface CausalNode {
  id: string;              // 內部用，不得洩漏至使用者回覆
  label: string;           // 顯示用標籤（中/英文）
  confidence: number;      // 0.0–1.0
  depth: number;           // 因果鏈深度
  evidence_type: "statistical" | "historical" | "sop";
}
```

---

### 4.5 資料層

**技術選型：** SQLite（PoC 階段）

#### 資料表規劃

```sql
-- 設備基準線
CREATE TABLE equipment_baseline (
  equipment_id TEXT,
  parameter_name TEXT,
  mean REAL,
  stddev REAL,
  measured_at TEXT,
  PRIMARY KEY (equipment_id, parameter_name, measured_at)
);

-- 因果關係圖（Adjacency List）
CREATE TABLE causal_edges (
  cause_id TEXT,
  effect_id TEXT,
  weight REAL,
  source TEXT,       -- 'sop' | 'historical' | 'expert'
  PRIMARY KEY (cause_id, effect_id)
);

CREATE TABLE causal_nodes (
  id TEXT PRIMARY KEY,
  label TEXT,
  category TEXT,     -- 'equipment' | 'process' | 'material' | 'environment'
  keywords TEXT      -- JSON array，供語意匹配
);

-- 知識庫
CREATE TABLE knowledge_items (
  id TEXT PRIMARY KEY,
  title TEXT,
  content TEXT,
  tags TEXT,         -- JSON array
  source TEXT,
  created_at TEXT
);

-- RCA 歷史案例
CREATE TABLE rca_cases (
  case_id TEXT PRIMARY KEY,
  anomaly_description TEXT,
  root_cause TEXT,
  resolution TEXT,
  path_taken TEXT,   -- 'A' | 'B' | 'C'
  equipment_id TEXT,
  created_at TEXT
);

-- Workflow 草案
CREATE TABLE workflow_drafts (
  draft_id TEXT PRIMARY KEY,
  case_id TEXT,
  status TEXT,       -- 'pending_approval' | 'approved' | 'rejected' | 'executing'
  tasks TEXT,        -- JSON array of WorkflowTask
  created_by TEXT,
  approved_by TEXT,
  created_at TEXT
);
```

---

### 4.6 Hermes Kanban Agent Pool

**職責：** 執行升級後的交叉驗證或 workflow 任務。

#### Agent 清單

| Agent 名稱 | 觸發時機 | 職責 |
|------------|----------|------|
| `analytical-tool` | Path B | 統計分析、趨勢比對、批次分析 |
| `causal-graph-drafting` | Path B / C | 延伸因果圖、補充因果節點 |
| `knowledge-retrieval` | Path B | 深度知識庫檢索、SOP 比對 |
| `workflow-executor` | Path C（核准後） | 依 workflow 草案派工執行 |

#### Kanban Task 格式

```typescript
interface KanbanTask {
  task_id: string;
  agent: string;
  case_id: string;
  input: Record<string, unknown>;
  priority: "high" | "normal" | "low";
  status: "queued" | "running" | "done" | "failed";
  result?: Record<string, unknown>;
  created_at: string;
}
```

---

## 5. 自適應決策邏輯

### 5.1 判斷矩陣

```
evidence_score ≥ 0.7
        ├─ complexity_signal == LOW     → Path A（快速候選根因）
        └─ complexity_signal ≥ MEDIUM  → Path B（多代理交叉驗證）

evidence_score < 0.7
        └─ 任何 complexity_signal      → Path B（多代理交叉驗證）

cross_line == true
        └─ 強制 Path C（workflow 草案）

complexity_signal == HIGH
        └─ 強制 Path C（workflow 草案）
```

### 5.2 complexity_signal 計算規則

| 條件 | 加權 |
|------|------|
| 有近期維修紀錄（7 天內） | +1 |
| 跨線別異常 | +2 |
| 因果鏈深度 > 3 | +1 |
| 批次數量 > 5 | +1 |
| 知識庫命中 < 2 筆 | +1 |

**對應：**
- 總分 0–1 → LOW
- 總分 2–3 → MEDIUM
- 總分 4+ → HIGH

---

## 6. 升級路徑規格

### Path A：快速候選根因

**觸發條件：** `evidence_score ≥ 0.7` AND `complexity_signal == LOW`

**輸出格式：**

```typescript
interface PathAOutput {
  path: "A";
  candidates: RootCauseCandidate[];   // 最多 3 個
  confidence_level: "high" | "medium";
  next_action: "verify_on_site" | "monitor";
}

interface RootCauseCandidate {
  description: string;        // 對工程師的描述（不含內部 ID）
  evidence_basis: string[];   // 支撐證據清單
  suggested_check: string;    // 建議的現場確認動作
}
```

**使用者呈現範例：**

> 依目前取證結果，最可能的根因方向為：
> 1. 吸嘴真空不足（佐證：最近 3 天真空值偏離 baseline 1.8σ）
> 2. 吸嘴劣化（佐證：知識庫案例 #14 有相似現象）
> 3. 保養後復歸不一致（佐證：7 天前有保養紀錄）
>
> 建議現場確認吸嘴真空值並比對保養前後數據。

---

### Path B：多代理交叉驗證

**觸發條件：** `evidence_score < 0.7` OR `complexity_signal == MEDIUM`

**執行流程：**

```
1. 派送 KanbanTask 給以下 agents（並行）：
   - analytical-tool：統計分析
   - causal-graph-drafting：延伸因果圖
   - knowledge-retrieval：深度知識檢索

2. 等待所有 agents 完成（timeout: 120s）

3. 匯整結果，重新計算 evidence_score

4. 若 evidence_score ≥ 0.7 → 降回 Path A 輸出
   否則 → 輸出「交叉驗證結果」並建議 Path C
```

**使用者呈現範例：**

> 初步取證的證據尚不充分，已啟動多代理交叉驗證。  
> 各 agent 完成後將整合結果。  
> （預計等待時間：2 分鐘）

---

### Path C：Agentic Workflow 草案

**觸發條件：** `cross_line == true` OR `complexity_signal == HIGH`

**草案格式：**

```typescript
interface WorkflowDraft {
  draft_id: string;
  title: string;
  description: string;
  tasks: WorkflowTask[];
  requires_approval: true;       // 強制為 true
  status: "pending_approval";
}

interface WorkflowTask {
  step: number;
  agent: string;
  description: string;
  inputs: Record<string, string>;
  depends_on: number[];           // 前置步驟編號
  estimated_duration: string;
}
```

**草案範例：**

```json
{
  "title": "跨線別吸嘴異常 RCA 調查",
  "tasks": [
    { "step": 1, "agent": "analytical-tool",
      "description": "比對 A/B 線別近 14 天 baseline 差異" },
    { "step": 2, "agent": "knowledge-retrieval",
      "description": "查詢歷史類似跨線別異常案例",
      "depends_on": [] },
    { "step": 3, "agent": "causal-graph-drafting",
      "description": "依 step 1/2 結果更新因果圖",
      "depends_on": [1, 2] }
  ],
  "requires_approval": true,
  "status": "pending_approval"
}
```

**使用者呈現：**
- 顯示 workflow 草案摘要
- 提供「核准」與「拒絕」按鈕
- 核准後才能派工給 agent pool

---

## 7. 資料模型

### AssessmentPayload（核心輸出格式）

```typescript
interface AssessmentPayload {
  assessment_id: string;           // UUID，不得洩漏至 final_answer
  case_id: string;
  path: "A" | "B" | "C";
  band: "A" | "B" | "C" | "UNKNOWN";
  action: AssessmentAction;
  evidence_score: number;          // 內部用，不得洩漏至 final_answer
  requires_approval: boolean;
  final_answer: string;            // 對工程師的最終回覆，Guardrail 嚴格驗證
  forensic_summary: ForensicSummary;
  path_a_output?: PathAOutput;
  workflow_draft?: WorkflowDraft;
  created_at: string;
}

type AssessmentAction =
  | "provide_candidates"
  | "escalate_multiagent"
  | "create_workflow_draft"
  | "request_more_info";
```

---

## 8. Guardrail 規則

### 8.1 完整驗證流程

```
AssessmentPayload
      │
      ▼
[1] JSON Schema 驗證
      │ 失敗 → 回傳 400 格式錯誤
      ▼
[2] Band / Action 合法性驗證
      │ 失敗 → 回傳 422 非法值
      ▼
[3] Approval flag 補全
      │ Path C 且 requires_approval != true → 強制設為 true
      ▼
[4] Evidence 充分性檢查
      │ Path A 且 evidence_score < 0.5 → 自動降級為 Path B
      ▼
[5] final_answer 洩漏偵測
      │ 命中禁止 pattern → 遮蔽後繼續，或拒絕輸出
      ▼
      輸出通過
```

### 8.2 Action 合法清單

```
provide_candidates        僅 Path A
escalate_multiagent       僅 Path B
create_workflow_draft     僅 Path C
request_more_info         任何 Path（取證不足時）
```

### 8.3 Band 說明

| Band | 意義 |
|------|------|
| A | 單一明確根因，證據充分 |
| B | 多個候選，需交叉確認 |
| C | 複雜問題，需完整調查流程 |
| UNKNOWN | 無法判斷（資料不足） |

---

## 9. 介面與整合規格

### 9.1 Copilot ↔ assess 介面

```
POST /assess
Content-Type: application/json

Body: AssessmentPayload

Response 200: { status: "passed", payload: AssessmentPayload }
Response 400: { status: "format_error", details: string[] }
Response 422: { status: "validation_error", details: string[] }
Response 200: { status: "downgraded", original_path: "A", new_path: "B" }
```

### 9.2 Copilot ↔ MCP Tools 介面

MCP Tools 透過標準 MCP protocol 呼叫，每個 tool 有明確的 input/output schema（見 §4.4）。

### 9.3 Copilot ↔ Kanban Agent Pool 介面

```typescript
// 派發任務
function dispatch_task(task: KanbanTask): Promise<{ task_id: string }>

// 查詢任務狀態
function get_task_status(task_id: string): Promise<KanbanTask>

// 等待所有任務完成（with timeout）
function wait_all(task_ids: string[], timeout_ms: number): Promise<KanbanTask[]>
```

---

## 10. PoC 範圍與限制

### 10.1 PoC 已包含

- [x] 自然語言輸入解析
- [x] RCA MCP tools 快速取證（get_baseline_stats、query_causal_graph、retrieve_knowledge）
- [x] adaptive-rca-copilot skill（三路徑判斷）
- [x] adaptive_assess guardrail（格式、合法性、洩漏偵測）
- [x] Path A 快速候選根因輸出
- [x] Path B 多代理任務派送（結構已定義）
- [x] Path C workflow 草案生成（待核准機制）
- [x] SQLite 資料層（基準線、因果圖、知識庫）

### 10.2 PoC 尚未包含

- [ ] 真實產線系統資料接入
- [ ] 工程師確認動作的自動回寫（知識庫更新）
- [ ] workflow 核准後的自動派工執行
- [ ] 多使用者 / 多線別並行 RCA 管理
- [ ] 完整的身份驗證與權限管控
- [ ] 稽核日誌（Audit Log）

### 10.3 已知限制

1. `evidence_score` 計算目前為啟發式規則，尚未以真實案例校準
2. 因果圖資料為人工建立，非從歷史資料自動萃取
3. Path B 多代理交叉驗證的 timeout 設定（120s）需依實際 agent 效能調整
4. 洩漏偵測使用正規表示式，複雜的語意洩漏（如間接描述內部路徑）可能漏判

---

## 11. 後續開發藍圖

### Phase 1：PoC 完整化（當前）

- 建立 SQLite schema 與測試資料
- 實作所有 RCA MCP tools
- 實作 adaptive_assess guardrail
- 端到端測試三條升級路徑

### Phase 2：Agent Pool 接通

- 實作 analytical-tool agent
- 實作 causal-graph-drafting agent
- 實作 knowledge-retrieval agent
- Path B 完整交叉驗證流程測試

### Phase 3：Workflow 執行

- 實作 workflow-executor agent
- Path C 核准→派工→回報流程
- Kanban 看板 UI 整合

### Phase 4：產線資料接入

- 對接真實設備資料 API
- 因果圖從歷史案例自動萃取
- 工程師確認後的知識回寫機制
- Audit log 完整實作

### Phase 5：強化 Guardrail

- 語意型洩漏偵測（取代純正規表示式）
- evidence_score 以真實案例校準
- 多使用者權限管控

---

## 附錄

### A. 術語對照表

| 術語 | 說明 |
|------|------|
| RCA | Root Cause Analysis，根本原因分析 |
| Copilot | 協助工程師判斷調查路徑的 AI 系統 |
| Guardrail | 輸出前的驗證機制，確保格式與合規性 |
| Band | 問題複雜度等級（A/B/C） |
| evidence_score | 取證充分度，0.0–1.0 |
| complexity_signal | 問題複雜度訊號（LOW/MEDIUM/HIGH） |
| MCP | Model Context Protocol |
| Kanban | 任務派工看板系統 |
| Agentic Workflow | 由 AI 代理執行的結構化調查流程 |

### B. 相關檔案結構（建議）

```
Rca/
├── docs/
│   └── adaptive-rca-copilot-spec.md   ← 本文件
├── skills/
│   └── adaptive-rca-copilot.md        ← Copilot skill 定義
├── mcp_tools/
│   ├── baseline.py
│   ├── causal_graph.py
│   └── knowledge_retrieval.py
├── assess/
│   └── adaptive_assess.py             ← Guardrail 實作
├── agents/
│   ├── analytical_tool.py
│   ├── causal_graph_drafting.py
│   └── knowledge_retrieval_agent.py
├── data/
│   ├── schema.sql
│   └── seed_data/
└── tests/
    ├── test_path_a.py
    ├── test_path_b.py
    ├── test_path_c.py
    └── test_guardrail.py
```

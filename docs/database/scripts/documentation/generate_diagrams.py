"""
Mermaid Diagram Generator & Crisp Vector-to-PNG Renderer for ERP ELITE.
Generates:
  1) All Mermaid (.mmd) files in docs/database/diagrams/
  2) Publication-grade SVG + High-DPI PNG images in scratch/diagrams_png/ (via headless Chrome/Edge)
     for direct embedding into DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx.
Zero external network/CDN calls — 100% deterministic offline rendering.
"""
import html
import json
import os
import re
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
DOCS_DB = ROOT / "docs/database"
DIAGRAMS_DIR = DOCS_DB / "diagrams"
SCRATCH = Path(os.environ.get("ERP_DOCS_SCRATCH_DIR", str(ROOT / ".tmp" / "docs-scratch")))
PNG_DIR = SCRATCH / "diagrams_png"
SVG_DIR = SCRATCH / "diagrams_svg"

CHROME_CANDIDATES = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
]


def find_browser() -> str | None:
    for p in CHROME_CANDIDATES:
        if os.path.exists(p):
            return p
    return None


def safe_mermaid_id(name: str) -> str:
    return re.sub(r"[^A-Za-z0-9_]", "_", name)


def safe_mermaid_type(t: str) -> str:
    return re.sub(r"[^A-Za-z0-9_]", "_", t.split("(")[0].strip().lower())


def write_architecture_mmds(canonical: dict):
    DIAGRAMS_DIR.mkdir(parents=True, exist_ok=True)

    # 1. system-database.mmd
    (DIAGRAMS_DIR / "system-database.mmd").write_text("""flowchart TB
    WEB["WEB Frontend SPA (React 19 / Vite 8 :5173, 16 Multi-Store Ports)"]
    GW["ApiGateway (:5100) — Reverse Proxy, Rate Limit, OWASP Headers, Blocks /events"]
    WEB --> GW

    subgraph ERP_SERVICES["ERP ELITE Core Microservices (.NET 8 + Dapper + 100% Stored Procedures)"]
        ID["IdentityService (:5101)<br/>+ IdentityOutboxWorker"]
        SET["SettingsService (:5106)"]
        CAT["ProductService (:5102)<br/>+ MeilisearchSyncService"]
        INV["InventoryService (:5165)"]
        ORD["OrderService (:5103)<br/>+ OrderExpirationWorker<br/>+ OutboxRelayWorker"]
        PUR["PurchaseService (:5104)"]
        CRM["CrmService (:5105)"]
        PLT["PlatformService (:5107)"]
        ACC["AccountingService (:5108)"]
    end

    GW --> ID & SET & CAT & INV & ORD & PUR & CRM & PLT & ACC

    subgraph SQL_INSTANCE["Microsoft SQL Server 2019 Express (ADMIN) — Database-per-Service"]
        DB_ID[("Shop_IdentityDb<br/>31 tables | iam, msg")]
        DB_SET[("Shop_SettingsDb<br/>10 tables | cfg")]
        DB_CAT[("Shop_CatalogDb<br/>17 tables | cat, sec RLS")]
        DB_INV[("Shop_InventoryDb<br/>25 tables | inv, msg")]
        DB_ORD[("Shop_OrderDb<br/>14 tables | ord, msg")]
        DB_PUR[("Shop_PurchaseDb<br/>6 tables | pur")]
        DB_CRM[("Shop_CrmDb<br/>8 tables | crm, msg")]
        DB_PLT[("Shop_PlatformDb<br/>8 tables | fil, ntf, sub, wf, msg")]
        DB_ACC[("Shop_AccountingDb<br/>4 tables | acc, msg")]
    end

    ID --> DB_ID
    SET --> DB_SET
    CAT --> DB_CAT
    INV --> DB_INV
    ORD --> DB_ORD
    PUR --> DB_PUR
    CRM --> DB_CRM
    PLT --> DB_PLT
    ACC --> DB_ACC

    subgraph NON_REL["Auxiliary & Non-Relational Infrastructure"]
        REDIS["Redis 7 (:6379)<br/>Configured in Docker ONLY<br/>NOT wired in C# DI"]
        RMQ["RabbitMQ 3 (:5672/:15672)<br/>Optional HTTP Mgmt Publish<br/>Default Enabled=false"]
        MEILI["Meilisearch v1.11 (:7700)<br/>Optional Dry-Run Default"]
        FS["Local File Storage<br/>PlatformService/Storage/Uploads"]
    end

    ID -. "Optional HTTP Publish" .-> RMQ
    ORD -. "Optional HTTP Publish" .-> RMQ
    CAT -. "Optional Dry-Run Sync" .-> MEILI
    PLT --> FS

    subgraph QA_STACK["Isolated Enterprise QA Platform (Zero Production Coupling)"]
        QA_API["ERP.QA.Api (:5200) & ERP.QA.Worker"]
        QA_JSON["JsonFileQaRepository (Local Default)<br/>+ LocalEvidenceStore (SHA-256)"]
        DB_QA[("Shop_QaDb (DDL Migration 01+02)<br/>15 tables | Docker SQL 2022 :1434")]
        QA_API --> QA_JSON
        QA_API -. "SqlServer Provider" .-> DB_QA
    end
""", encoding="utf-8")

    # 2. service-to-database.mmd
    (DIAGRAMS_DIR / "service-to-database.mmd").write_text("""flowchart LR
    GW["ApiGateway (:5100)"] -. "Stateless (No DB)" .-> NODB["No Database"]
    ID["IdentityService (:5101)"] --> DB_ID[("Shop_IdentityDb (31T / 301C)")]
    SET["SettingsService (:5106)"] --> DB_SET[("Shop_SettingsDb (10T / 69C)")]
    CAT["ProductService (:5102)"] --> DB_CAT[("Shop_CatalogDb (17T / 171C)")]
    INV["InventoryService (:5165)"] --> DB_INV[("Shop_InventoryDb (25T / 427C)")]
    ORD["OrderService (:5103)"] --> DB_ORD[("Shop_OrderDb (14T / 182C)")]
    PUR["PurchaseService (:5104)"] --> DB_PUR[("Shop_PurchaseDb (6T / 71C)")]
    CRM["CrmService (:5105)"] --> DB_CRM[("Shop_CrmDb (8T / 70C)")]
    PLT["PlatformService (:5107)"] --> DB_PLT[("Shop_PlatformDb (8T / 88C)")]
    ACC["AccountingService (:5108)"] --> DB_ACC[("Shop_AccountingDb (4T / 28C)")]
    QA["ERP.QA Api+Worker (:5200)"] --> DB_QA[("Shop_QaDb (15T / 160C) / JsonFile")]
""", encoding="utf-8")

    # 3. data-ownership.mmd
    (DIAGRAMS_DIR / "data-ownership.mmd").write_text("""flowchart TB
    subgraph SOT["Source of Truth (Write Owners)"]
        O_IAM["IdentityService<br/>Users, Organizations, Ecosystems, Roles, Permissions, Sessions, SecurityAudit"]
        O_CFG["SettingsService<br/>SettingDefinitions, 5-Level Settings, FeatureFlags"]
        O_CAT["ProductService<br/>Products, Variants, Categories, Brands, Units, PricingFormulas"]
        O_INV["InventoryService<br/>Warehouses, InventoryBalances, Ledger Txns, Serials, Lots"]
        O_ORD["OrderService<br/>SalesOrders, Payments, Refunds, Shipments, Returns, Invoices"]
        O_PUR["PurchaseService<br/>Suppliers, PurchaseOrders, SupplierDebts (AP)"]
        O_CRM["CrmService<br/>Customers, LoyaltyWallets, EcosystemWallets, CustomerDebts (AR)"]
        O_PLT["PlatformService<br/>Notifications, StoredFiles, Plans, Subscriptions, Approvals"]
        O_ACC["AccountingService<br/>ChartOfAccounts (TT200), JournalEntries, JournalLines (GL)"]
        O_QA["ERP.QA<br/>TestCases, Suites, Runs, Jobs, Results, Defects, QualityGates"]
    end

    subgraph REP["Local Replicas / Snapshots (Read Consumers)"]
        R_ORG["Shop_InventoryDb.inv.Organizations<br/>(Static Seed Replica — No Live Sync)"]
        R_CAT["Shop_InventoryDb.inv.CatalogVariantSnapshots<br/>(74,294 rows — Manual/API Upsert)"]
        R_COGS["Shop_OrderDb.ord.SalesOrderLines.UnitCostSnapshot<br/>(Best-Effort HTTP AvgCost Snapshot)"]
        R_MEILI["Meilisearch products Index<br/>(Optional Dry-Run Read Index)"]
    end

    O_IAM -. "Seed / Logical OrgId" .-> R_ORG
    O_CAT -. "Seed / API Snapshot Sync" .-> R_CAT
    O_CAT -. "Optional Dry-Run Push" .-> R_MEILI
    O_INV -. "GET /avg-cost (Best-Effort)" .-> R_COGS
""", encoding="utf-8")

    # 4. cross-service-data-flow.mmd
    (DIAGRAMS_DIR / "cross-service-data-flow.mmd").write_text("""flowchart LR
    ORD["OrderService (:5103)"]
    INV["InventoryService (:5165)"]
    PUR["PurchaseService (:5104)"]
    CRM["CrmService (:5105)"]
    ACC["AccountingService (:5108)"]
    PLT["PlatformService (:5107)"]
    CAT["ProductService (:5102)"]
    IAM["IdentityService (:5101)"]
    RMQ["RabbitMQ (Optional HTTP)"]
    MEILI["Meilisearch (Optional)"]

    ORD -- "Sync HTTP Saga: /reserve, /release, /issue, /restock, /avg-cost" --> INV
    INV -- "Sync HTTP: POST /api/purchaseorders/record-receipt" --> PUR
    ORD -- "OutboxRelay HTTP Bridge: OrderPaid / OrderReturned" --> CRM
    ORD -- "OutboxRelay HTTP Bridge: OrderPaid / OrderReturned" --> ACC
    ORD -- "OutboxRelay HTTP Bridge: /api/notifications/events" --> PLT
    ORD -. "Optional Publish" .-> RMQ
    IAM -. "IdentityOutboxWorker: UserSessionRevoked / RolePermissionsChanged" .-> RMQ
    CAT -. "API Snapshot Sync: /catalog-snapshot" .-> INV
    CAT -. "Optional Batch Sync" .-> MEILI
    IAM -. "JWT Claims (org_id, perm, wh_scope, sid)" .-> ORD & INV & PUR & CRM & ACC & PLT & CAT
""", encoding="utf-8")

    # 5. bounded-context-map.mmd
    (DIAGRAMS_DIR / "bounded-context-map.mmd").write_text("""flowchart TB
    subgraph CORE["Core Commercial Contexts"]
        BC_CAT["Catalog & Pricing Context<br/>(ProductService / Shop_CatalogDb)"]
        BC_INV["Warehouse & Inventory Context<br/>(InventoryService / Shop_InventoryDb)"]
        BC_ORD["Order-to-Cash Context<br/>(OrderService / Shop_OrderDb)"]
        BC_PUR["Procure-to-Pay Context<br/>(PurchaseService / Shop_PurchaseDb)"]
        BC_CRM["Customer & Loyalty Context<br/>(CrmService / Shop_CrmDb)"]
        BC_ACC["General Ledger TT200 Context<br/>(AccountingService / Shop_AccountingDb)"]
    end
    subgraph SUPPORT["Supporting & Platform Contexts"]
        BC_IAM["Identity & Tenant Governance Context<br/>(IdentityService / Shop_IdentityDb)"]
        BC_CFG["Configuration & Feature Flag Context<br/>(SettingsService / Shop_SettingsDb)"]
        BC_PLT["SaaS Platform & Workflow Context<br/>(PlatformService / Shop_PlatformDb)"]
        BC_QA["Enterprise QA Governance Context<br/>(ERP.QA / Shop_QaDb)"]
    end

    BC_IAM -->|"Upstream Auth/Tenant (OHS/JWT)"| CORE
    BC_IAM -->|"Upstream Auth/Tenant"| BC_CFG & BC_PLT
    BC_CAT -->|"Conformist / Snapshot Replica"| BC_INV
    BC_ORD -->|"Sync Saga Orchestration"| BC_INV
    BC_INV -->|"Sync PO Receipt Sync"| BC_PUR
    BC_ORD -->|"Event Bridge (OrderPaid/Returned)"| BC_CRM & BC_ACC & BC_PLT
    BC_QA -. "Read-Only Audit & Probes" .-> CORE & BC_IAM
""", encoding="utf-8")

    # 6. storage-topology.mmd
    (DIAGRAMS_DIR / "storage-topology.mmd").write_text("""flowchart TB
    subgraph LOCAL["Local Runtime Environment (ADMIN — VERIFIED_RUNTIME)"]
        SQL19["SQL Server 2019 Express (15.0.2000.5)<br/>Recovery: SIMPLE | Collation: SQL_Latin1_General_CP1_CI_AS<br/>9 Online DBs | Total Data: ~592 MB | Total Log: ~1,096 MB"]
        LOCAL_FS["Local Disk Storage<br/>PlatformService/Storage/Uploads<br/>QA/artifacts/evidence & qa-state.json"]
        MEM["In-Process IMemoryCache<br/>(Identity, Product, Settings, Platform, Accounting)"]
    end

    subgraph DOCKER["Docker Compose Topology (docker-compose.yml & docker-compose.qa.yml)"]
        SQL22["erp-sqlserver: SQL Server 2022 (:1433)<br/>Volume: erp_sql_data"]
        QA_SQL22["erp-qa-sqlserver: SQL Server 2022 (:1434)<br/>Shop_QaDb | Volume: erp_qa_sql_data"]
        D_REDIS["erp-redis: Redis 7 (:6379) — UNWIRED in C#"]
        D_RMQ["erp-rabbitmq: RabbitMQ 3 (:5672/:15672) — Optional HTTP"]
        D_MEILI["erp-meilisearch: Meilisearch v1.11 (:7700) — Dry-Run"]
    end
""", encoding="utf-8")

    # 7. sequence-o2c-saga.mmd
    (DIAGRAMS_DIR / "sequence-o2c-saga.mmd").write_text("""sequenceDiagram
    autonumber
    actor Client as Storefront / POS Client
    participant GW as ApiGateway (:5100)
    participant ORD as OrderService (:5103)
    participant ODB as Shop_OrderDb
    participant INV as InventoryService (:5165)
    participant IDB as Shop_InventoryDb
    participant WKR as OutboxRelayWorker (15s)
    participant CRM as CrmService (:5105)
    participant ACC as AccountingService (:5108)
    participant PLT as PlatformService (:5107)

    Client->>GW: POST /api/orders (IdempotencyKey)
    GW->>ORD: Forward + X-Correlation-Id
    ORD->>ODB: Check IdempotencyKey
    loop Sorted by (WarehouseRef, VariantRef) ASC (Anti-Deadlock)
        ORD->>INV: POST /api/InventoryBalance/reserve (MessageId)
        INV->>IDB: SP Reserve (UPDLOCK, HOLDLOCK + Inbox Check)
        IDB-->>INV: Reserved OK
        INV-->>ORD: 200 OK
    end
    ORD->>ODB: SP ord.usp_Order_Create (TVP Lines, Status=RESERVED)
    alt SQL Failure after Reserve
        ORD->>INV: Best-Effort Compensate POST /release
    end
    ORD-->>Client: 200 Created (OrderNo, ExpiresAtUtc)

    Client->>GW: POST /api/payments (IdempotencyKey)
    GW->>ORD: RecordPaymentAsync
    ORD->>ODB: SP ord.usp_Payment_Record (COMMIT Transaction 1)
    Note over ORD,ODB: RISK-TXN-001: Enqueue OrderPaid runs in SEPARATE SQL call!
    ORD->>ODB: SP ord.usp_Outbox_EnqueueEvent (OrderPaid)

    WKR->>ODB: Poll msg.OutboxMessages (Status=Pending)
    WKR->>CRM: POST /api/events/order-paid (Inbox Idempotent -> Loyalty + AR)
    WKR->>ACC: POST /api/accounting/events/order-paid (Inbox -> TT200 GL)
    WKR->>PLT: POST /api/notifications/events (Inbox -> Notification)
    WKR->>ODB: MarkOutboxProcessed (Status=Processed)
""", encoding="utf-8")

    # 8. sequence-p2p-receipt.mmd
    (DIAGRAMS_DIR / "sequence-p2p-receipt.mmd").write_text("""sequenceDiagram
    autonumber
    actor Staff as Warehouse Staff
    participant INV as InventoryService (:5165)
    participant PUR as PurchaseService (:5104)
    participant PDB as Shop_PurchaseDb
    participant IDB as Shop_InventoryDb

    Staff->>INV: POST /api/InventoryBalance/receipt-po (BusinessDocNo=PO-...)
    INV->>PUR: POST /api/purchaseorders/record-receipt (Lines)
    PUR->>PDB: SP pur.usp_PurchaseOrder_RecordReceipt (UPDLOCK, HOLDLOCK)
    Note over PUR,PDB: Blocks Over-Receiving (THROW 50002) & Auto-Creates pur.SupplierDebts (AP)
    PDB-->>PUR: PO Updated (PARTIALLY_RECEIVED / RECEIVED) + AP Recorded
    PUR-->>INV: 200 OK
    INV->>IDB: SP inv.usp_ReceiptPo_Create (TVP inv.tt_ReceiptLine -> MWAC AvgCost + Ledger)
    Note over INV,IDB: RISK-TXN-003: If InventoryDb fails here, PurchaseDb is NOT compensated!
    IDB-->>INV: Receipt Document Created
    INV-->>Staff: 200 OK (PurchaseOrderStatus=SYNCED)
""", encoding="utf-8")


def write_service_erds(canonical: dict):
    schemas_dir = DOCS_DB / "schemas"
    for svc in canonical["services"]:
        if not svc["databaseName"]:
            continue
        slug = svc["slug"]
        sch_data = json.load(open(schemas_dir / f"{slug}.schema.json", encoding="utf-8"))
        tables = [t for t in sch_data["tables"] if t["tableName"] != "sysdiagrams"]
        rels = sch_data["relationships"]

        lines = ["erDiagram"]
        # Add entities (compact key columns for clean Mermaid rendering)
        for t in tables:
            tid = safe_mermaid_id(f"{t['schemaName']}_{t['tableName']}")
            lines.append(f"    {tid} {{")
            shown = 0
            for c in t["columns"]:
                is_key = c["isPk"] or c["fkTarget"] != "-" or c["columnName"] in ("OrganizationId", "RowVersion", "RowVer", "Status", "OrderStatus", "PoStatus", "IsActive", "IsDeleted")
                if is_key or shown < 5:
                    dt = safe_mermaid_type(c["baseType"])
                    cn = safe_mermaid_id(c["columnName"])
                    tags = []
                    if c["isPk"]:
                        tags.append("PK")
                    if c["fkTarget"] != "-":
                        tags.append("FK")
                    tag_str = f" {','.join(tags)}" if tags else ""
                    lines.append(f"        {dt} {cn}{tag_str}")
                    shown += 1
                    if shown >= 10:
                        break
            lines.append("    }")

        # Add ONLY Physical Foreign Keys (never fake logical references as physical FKs!)
        seen_edges = set()
        for r in rels:
            src_id = safe_mermaid_id(r["sourceTable"].replace(".", "_"))
            tgt_id = safe_mermaid_id(r["targetTable"].replace(".", "_"))
            lbl = safe_mermaid_id(r["sourceColumns"])
            edge_key = (tgt_id, src_id, lbl)
            if edge_key in seen_edges:
                continue
            seen_edges.add(edge_key)
            rel_sym = "||--o{" if r["optional"] else "||--}|"
            lines.append(f"    {tgt_id} {rel_sym} {src_id} : \"{r['sourceColumns']}\"")

        (DIAGRAMS_DIR / f"{slug}-erd.mmd").write_text("\n".join(lines) + "\n", encoding="utf-8")


# ---------------------------------------------------------------------------
# Crisp Offline Vector SVG Generators -> Headless Chrome PNG Rasterizer
# ---------------------------------------------------------------------------
SVG_HEADER = """<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">
<defs>
  <style>
    text {{ font-family: 'Segoe UI', Arial, sans-serif; }}
    .title {{ font-size: 20px; font-weight: 700; fill: #0F2744; }}
    .subtitle {{ font-size: 12px; fill: #4A5568; }}
    .box-title {{ font-size: 13px; font-weight: 700; fill: #FFFFFF; }}
    .box-dark {{ font-size: 12px; font-weight: 700; fill: #0F2744; }}
    .box-sub {{ font-size: 10.5px; fill: #2D3748; }}
    .box-sub-w {{ font-size: 10.5px; fill: #E2E8F0; }}
    .badge {{ font-size: 9.5px; font-weight: 700; }}
    .edge-lbl {{ font-size: 10px; font-weight: 600; fill: #1A365D; }}
    .sec-hdr {{ font-size: 13px; font-weight: 700; fill: #1B365D; }}
  </style>
  <marker id="arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse">
    <path d="M 0 1 L 10 5 L 0 9 z" fill="#1B365D" />
  </marker>
  <marker id="arrow-red" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse">
    <path d="M 0 1 L 10 5 L 0 9 z" fill="#C53030" />
  </marker>
  <marker id="arrow-gray" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse">
    <path d="M 0 1 L 10 5 L 0 9 z" fill="#718096" />
  </marker>
  <filter id="shadow" x="-3%" y="-3%" width="106%" height="106%">
    <feDropShadow dx="0" dy="2" stdDeviation="2.5" flood-color="#0F2744" flood-opacity="0.10"/>
  </filter>
</defs>
<rect width="100%" height="100%" fill="#FFFFFF"/>
"""


def build_system_arch_svg(canonical: dict) -> str:
    w, h = 1360, 820
    out = [SVG_HEADER.format(w=w, h=h)]
    out.append('<text x="30" y="38" class="title">ERP ELITE — Kiến trúc Cơ sở Dữ liệu Tổng thể (AS-IS Verified Runtime &amp; Source)</text>')
    out.append('<text x="30" y="58" class="subtitle">Database-per-Service trên SQL Server 2019 Express (ADMIN) | 9 ERP DBs Online + 1 Isolated QA DB | Dapper + 100% Stored Procedures</text>')

    # Edge layer
    out.append('<rect x="30" y="78" width="1300" height="62" rx="8" fill="#EDF2F7" stroke="#CBD5E0" stroke-width="1.5"/>')
    out.append('<rect x="55" y="90" width="380" height="38" rx="6" fill="#2B6CB0" filter="url(#shadow)"/>')
    out.append('<text x="245" y="114" text-anchor="middle" class="box-title">WEB SPA (React 19 / Vite 8 — 16 Storefront &amp; Admin Ports)</text>')
    out.append('<line x1="435" y1="109" x2="500" y2="109" stroke="#1B365D" stroke-width="2" marker-end="url(#arrow)"/>')
    out.append('<rect x="505" y="90" width="470" height="38" rx="6" fill="#0F2744" filter="url(#shadow)"/>')
    out.append('<text x="740" y="114" text-anchor="middle" class="box-title">ApiGateway (:5100) — Reverse Proxy, Rate Limit, Blocks /events (403)</text>')
    out.append('<rect x="1005" y="90" width="305" height="38" rx="6" fill="#4A5568" filter="url(#shadow)"/>')
    out.append('<text x="1157" y="114" text-anchor="middle" class="box-title">ERP.BuildingBlocks (Shared Kernel)</text>')

    # 9 Core Services + 9 DBs in a clean 9-column grid!
    core = [s for s in canonical["services"] if s["databaseName"] and s["databaseName"] != "Shop_QaDb"]
    db_map = {d["databaseName"]: d for d in canonical["databases"]}
    col_w = 138
    gap = 7
    start_x = 30
    out.append('<rect x="20" y="158" width="1320" height="340" rx="10" fill="#F7FAFC" stroke="#CBD5E0" stroke-width="1.5"/>')
    out.append('<text x="35" y="180" class="sec-hdr">9 Core Microservices (.NET 8 + Dapper) &amp; 9 Dedicated SQL Server Databases (VERIFIED_RUNTIME on ADMIN)</text>')

    for idx, s in enumerate(core):
        x = start_x + idx * (col_w + gap)
        d = db_map[s["databaseName"]]
        # Service box
        out.append(f'<rect x="{x}" y="198" width="{col_w}" height="96" rx="6" fill="#1B365D" filter="url(#shadow)"/>')
        short_name = s["name"].replace("Service", "")
        out.append(f'<text x="{x+col_w/2}" y="220" text-anchor="middle" class="box-title">{html.escape(short_name)}</text>')
        out.append(f'<text x="{x+col_w/2}" y="237" text-anchor="middle" class="box-sub-w">:{s["port"]} | SPs: {s["spCalledCount"]}</text>')
        w_txt = "Workers: " + str(len(s["workers"])) if s["workers"] else "No Worker"
        out.append(f'<text x="{x+col_w/2}" y="255" text-anchor="middle" class="box-sub-w">{w_txt}</text>')
        ep_txt = f"APIs: {s['endpointCount']}"
        out.append(f'<text x="{x+col_w/2}" y="273" text-anchor="middle" class="box-sub-w">{ep_txt}</text>')
        # Arrow down
        out.append(f'<line x1="{x+col_w/2}" y1="294" x2="{x+col_w/2}" y2="334" stroke="#1B365D" stroke-width="2" marker-end="url(#arrow)"/>')
        # DB box
        rls_badge = " | RLS*" if d["rlsPolicyCount"] > 0 else ""
        fill_db = "#EBF8FF" if d["rlsPolicyCount"] == 0 else "#FFF5F5"
        stroke_db = "#2B6CB0" if d["rlsPolicyCount"] == 0 else "#C53030"
        out.append(f'<rect x="{x}" y="338" width="{col_w}" height="142" rx="8" fill="{fill_db}" stroke="{stroke_db}" stroke-width="1.8" filter="url(#shadow)"/>')
        out.append(f'<rect x="{x}" y="338" width="{col_w}" height="24" rx="6" fill="{stroke_db}"/>')
        out.append(f'<text x="{x+col_w/2}" y="354" text-anchor="middle" class="box-title" style="font-size:10.5px">{html.escape(d["databaseName"].replace("Shop_",""))}</text>')
        out.append(f'<text x="{x+col_w/2}" y="382" text-anchor="middle" class="box-dark">{d["tableCount"]} Bảng | {d["columnCount"]} Cột</text>')
        out.append(f'<text x="{x+col_w/2}" y="400" text-anchor="middle" class="box-sub">FK: {d["fkCount"]} | Idx: {d["indexCount"]}</text>')
        out.append(f'<text x="{x+col_w/2}" y="418" text-anchor="middle" class="box-sub">SP: {d["procedureCount"]} | TVP: {d["tvpCount"]}</text>')
        out.append(f'<text x="{x+col_w/2}" y="436" text-anchor="middle" class="box-sub">Data: {d["dataSizeMb"]:.0f} MB</text>')
        sch_s = ",".join(d["schemas"][:3])
        out.append(f'<text x="{x+col_w/2}" y="454" text-anchor="middle" class="box-sub" style="font-size:9.5px">[{html.escape(sch_s)}]{rls_badge}</text>')
        out.append(f'<text x="{x+col_w/2}" y="471" text-anchor="middle" class="badge" fill="#2F855A">VERIFIED_RUNTIME</text>')

    # Bottom Row: Auxiliary Stores & Isolated QA Stack
    out.append('<rect x="20" y="518" width="840" height="272" rx="10" fill="#FFFBEB" stroke="#D69E2E" stroke-width="1.5"/>')
    out.append('<text x="38" y="544" class="sec-hdr" fill="#744210">Hạ tầng Lưu trữ Phi Quan hệ &amp; Tích hợp (Auxiliary / Non-Relational Stores)</text>')
    aux = [
        ("Redis 7 (:6379)", "Docker Compose ONLY", "CHƯA NỐI DI (IMemoryCache only!)", "#C53030", "#FFF5F5"),
        ("RabbitMQ 3 (:5672/:15672)", "HTTP Mgmt Publish", "Default Enabled=false | 0 AMQP Consumer", "#B7791F", "#FEFCBF"),
        ("Meilisearch v1.11 (:7700)", "Product Search Index", "Default DRY_RUN | Manual Sync", "#B7791F", "#FEFCBF"),
        ("Local File Storage", "PlatformService/Uploads", "Max 10MB, SHA-256, Soft Delete", "#2B6CB0", "#EBF8FF"),
    ]
    for i, (t1, t2, t3, sc, bg) in enumerate(aux):
        ax = 38 + (i % 2) * 408
        ay = 562 + (i // 2) * 105
        out.append(f'<rect x="{ax}" y="{ay}" width="390" height="88" rx="7" fill="{bg}" stroke="{sc}" stroke-width="1.5"/>')
        out.append(f'<text x="{ax+14}" y="{ay+26}" class="box-dark" fill="{sc}">{html.escape(t1)}</text>')
        out.append(f'<text x="{ax+14}" y="{ay+48}" class="box-sub">{html.escape(t2)}</text>')
        out.append(f'<text x="{ax+14}" y="{ay+70}" class="box-sub" style="font-weight:600">{html.escape(t3)}</text>')

    # QA Stack Box
    qa_d = db_map["Shop_QaDb"]
    out.append('<rect x="880" y="518" width="460" height="272" rx="10" fill="#F0FFF4" stroke="#2F855A" stroke-width="1.5"/>')
    out.append('<text x="898" y="544" class="sec-hdr" fill="#22543D">Isolated Enterprise QA Platform (Zero Prod Coupling)</text>')
    out.append('<rect x="900" y="562" width="420" height="72" rx="6" fill="#22543D"/>')
    out.append('<text x="1110" y="588" text-anchor="middle" class="box-title">ERP.QA.Api (:5200) + ERP.QA.Worker</text>')
    out.append('<text x="1110" y="610" text-anchor="middle" class="box-sub-w">Autonomous Orchestrator | Read-Only Audit Probes | Quality Gates</text>')
    out.append('<rect x="900" y="652" width="202" height="118" rx="6" fill="#FFFFFF" stroke="#2F855A" stroke-width="1.5"/>')
    out.append('<text x="1001" y="676" text-anchor="middle" class="box-dark">Shop_QaDb (DDL 01+02)</text>')
    out.append(f'<text x="1001" y="698" text-anchor="middle" class="box-sub">{qa_d["tableCount"]} Bảng | {qa_d["columnCount"]} Cột</text>')
    out.append(f'<text x="1001" y="718" text-anchor="middle" class="box-sub">8 Schemas | {qa_d["procedureCount"]} SPs | 1 Trigger</text>')
    out.append('<text x="1001" y="738" text-anchor="middle" class="box-sub">Docker SQL 2022 (:1434)</text>')
    out.append('<text x="1001" y="758" text-anchor="middle" class="badge" fill="#B7791F">VERIFIED_MIGRATION</text>')
    out.append('<rect x="1118" y="652" width="202" height="118" rx="6" fill="#FFFFFF" stroke="#2F855A" stroke-width="1.5"/>')
    out.append('<text x="1219" y="676" text-anchor="middle" class="box-dark">JsonFile &amp; Evidence Store</text>')
    out.append('<text x="1219" y="698" text-anchor="middle" class="box-sub">Local Default Provider</text>')
    out.append('<text x="1219" y="718" text-anchor="middle" class="box-sub">Atomic Write + SemaphoreSlim</text>')
    out.append('<text x="1219" y="738" text-anchor="middle" class="box-sub">SHA-256 Tamper Check</text>')
    out.append('<text x="1219" y="758" text-anchor="middle" class="badge" fill="#2F855A">VERIFIED_SOURCE</text>')

    out.append("</svg>")
    return "\n".join(out)


def build_cross_service_flow_svg() -> str:
    w, h = 1280, 680
    out = [SVG_HEADER.format(w=w, h=h)]
    out.append('<text x="30" y="38" class="title">ERP ELITE — Luồng Tích hợp Dữ liệu Xuyên Microservices &amp; Giao dịch Phân tán (AS-IS)</text>')
    out.append('<text x="30" y="58" class="subtitle">Phân biệt rõ Đồng bộ HTTP Saga (nét liền xanh), HTTP Event Bridge Outbox/Inbox (nét đứt xanh) và Rủi ro/Đứt gãy nhất quán (màu đỏ)</text>')

    nodes = {
        "IAM": (60, 110, 210, 82, "#0F2744", "IdentityService (:5101)", "Shop_IdentityDb | Outbox"),
        "CAT": (60, 260, 210, 82, "#1B365D", "ProductService (:5102)", "Shop_CatalogDb | 43k Prod"),
        "SET": (60, 410, 210, 82, "#2C5282", "SettingsService (:5106)", "Shop_SettingsDb | 5-Level"),
        "ORD": (420, 175, 250, 96, "#1A365D", "OrderService (:5103)", "Shop_OrderDb | OutboxRelay (15s)"),
        "INV": (420, 380, 250, 96, "#2B6CB0", "InventoryService (:5165)", "Shop_InventoryDb | 19 Pending Outbox!"),
        "PUR": (420, 545, 250, 82, "#2C5282", "PurchaseService (:5104)", "Shop_PurchaseDb | PO & AP"),
        "CRM": (870, 100, 290, 82, "#22543D", "CrmService (:5105)", "Shop_CrmDb | Inbox -> Loyalty & AR"),
        "ACC": (870, 235, 290, 82, "#22543D", "AccountingService (:5108)", "Shop_AccountingDb | Inbox -> TT200 GL"),
        "PLT": (870, 370, 290, 82, "#22543D", "PlatformService (:5107)", "Shop_PlatformDb | Inbox -> Notifications"),
        "INF": (870, 515, 290, 112, "#742A2A", "Redis / RabbitMQ / Meilisearch", "Redis UNWIRED | RMQ Disabled | Meili DryRun"),
    }
    for k, (x, y, bw, bh, fill, t1, t2) in nodes.items():
        out.append(f'<rect x="{x}" y="{y}" width="{bw}" height="{bh}" rx="8" fill="{fill}" filter="url(#shadow)"/>')
        out.append(f'<text x="{x+bw/2}" y="{y+34}" text-anchor="middle" class="box-title">{html.escape(t1)}</text>')
        out.append(f'<text x="{x+bw/2}" y="{y+58}" text-anchor="middle" class="box-sub-w">{html.escape(t2)}</text>')

    def arrow(x1, y1, x2, y2, label, color="#1B365D", dash=False, mx=None, my=None):
        st = f'stroke="{color}" stroke-width="2.2"'
        if dash:
            st += ' stroke-dasharray="7,4"'
        mk = "arrow-red" if color == "#C53030" else "arrow"
        out.append(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" {st} marker-end="url(#{mk})"/>')
        lx = mx if mx is not None else (x1 + x2) / 2
        ly = my if my is not None else (y1 + y2) / 2 - 6
        out.append(f'<rect x="{lx-95}" y="{ly-12}" width="190" height="17" rx="3" fill="#FFFFFF" fill-opacity="0.92"/>')
        out.append(f'<text x="{lx}" y="{ly}" text-anchor="middle" class="edge-lbl" fill="{color}">{html.escape(label)}</text>')

    # Sync Sagas
    arrow(545, 271, 545, 378, "HTTP Saga: /reserve /issue /release /avg-cost", "#1B365D", False, 545, 330)
    arrow(545, 476, 545, 543, "HTTP Sync: /record-receipt (No Compensate!)", "#C53030", False, 545, 514)
    # Outbox Event Bridge
    arrow(670, 200, 868, 141, "Outbox HTTP: OrderPaid/Returned", "#22543D", True, 768, 155)
    arrow(670, 223, 868, 276, "Outbox HTTP: GL Auto-Post (Swallow Err!)", "#C53030", True, 768, 250)
    arrow(670, 245, 868, 405, "Outbox HTTP: /notifications/events", "#2B6CB0", True, 768, 335)
    # Snapshot & Auth
    arrow(270, 305, 418, 415, "Manual/Seed CatalogVariantSnapshots", "#4A5568", True, 340, 378)
    arrow(270, 150, 418, 205, "JWT Claims (org_id, perm, wh_scope)", "#1B365D", True, 344, 165)
    arrow(165, 192, 165, 258, "OrgId Ref", "#4A5568", True, 165, 228)
    arrow(670, 435, 868, 565, "19 Pending Outbox — NO WORKER!", "#C53030", True, 768, 512)

    out.append("</svg>")
    return "\n".join(out)


def build_data_ownership_svg(canonical: dict) -> str:
    w, h = 1280, 620
    out = [SVG_HEADER.format(w=w, h=h)]
    out.append('<text x="30" y="38" class="title">ERP ELITE — Bản đồ Quyền Sở hữu Dữ liệu (Data Ownership &amp; Source of Truth Matrix)</text>')
    out.append('<text x="30" y="58" class="subtitle">Phân tách rõ Write Owner (Source of Truth), Replica Consumer và Ranh giới Bounded Context cho 10 Database</text>')

    rows = [
        ("IdentityService", "Shop_IdentityDb", "Master/Security/Audit", "Users, Organizations, Ecosystems, Roles, Permissions, Sessions, MFA, AuthAuditLogs", "inv.Organizations (Seed Replica)"),
        ("SettingsService", "Shop_SettingsDb", "Configuration", "SettingDefinitions, System/Tenant/Branch/UserSettings, FeatureFlags, TenantFeatures", "Local IMemoryCache (3m-15m)"),
        ("ProductService", "Shop_CatalogDb", "Master/Reference", "Products, ProductVariants, Categories, Brands, Units, PriceSchedules, PricingFormulas", "CatalogVariantSnapshots, Meilisearch"),
        ("InventoryService", "Shop_InventoryDb", "Transaction/Master", "Warehouses, InventoryBalances (MWAC), Documents, Txns, Reservations, Serials, Lots", "OrderLines.UnitCostSnapshot (HTTP)"),
        ("OrderService", "Shop_OrderDb", "Transaction/Financial", "SalesOrders, SalesOrderLines, Payments, Refunds, Shipments, Returns, SalesInvoices", "CRM/GL/Platform via OrderPaid/Returned"),
        ("PurchaseService", "Shop_PurchaseDb", "Master/Transaction", "Suppliers, SupplierCategories, PurchaseOrders, PO Lines, SupplierDebts (AP)", "InventoryService PO Receipt Sync"),
        ("CrmService", "Shop_CrmDb", "Master/Financial", "Customers, CustomerGroups, LoyaltyWallets, EcosystemWallets/Ledger, CustomerDebts (AR)", "None (Event Consumer)"),
        ("PlatformService", "Shop_PlatformDb", "Platform/SaaS", "Notifications, StoredFiles (+Local Disk), Plans, TenantSubscriptions, Approvals", "None (Event Consumer)"),
        ("AccountingService", "Shop_AccountingDb", "Financial/Regulatory", "ChartOfAccounts (TT200), JournalEntries, JournalLines (GL Double-Entry)", "None (Event Consumer)"),
        ("ERP.QA Platform", "Shop_QaDb / JsonFile", "QA Governance", "ServiceCatalog, TestCases, Suites, Runs, ExecutionJobs, Results, Defects, QualityGates", "LocalEvidenceStore (SHA-256)"),
    ]
    # Table header
    y0 = 84
    cols = [(30, 155, "Owner Service"), (185, 165, "Database (SoT)"), (350, 165, "Phân loại Dữ liệu"), (515, 475, "Nhóm Thực thể Sở hữu (CRUD Source of Truth)"), (990, 260, "Replica / Read Consumers")]
    for cx, cw, ch in cols:
        out.append(f'<rect x="{cx}" y="{y0}" width="{cw}" height="34" fill="#0F2744" stroke="#FFFFFF" stroke-width="1"/>')
        out.append(f'<text x="{cx+8}" y="{y0+21}" class="box-title" style="font-size:11.5px">{html.escape(ch)}</text>')

    for idx, r in enumerate(rows):
        ry = y0 + 34 + idx * 48
        bg = "#F7FAFC" if idx % 2 == 0 else "#FFFFFF"
        vals = [r[0], r[1], r[2], r[3], r[4]]
        for (cx, cw, _), val in zip(cols, vals):
            out.append(f'<rect x="{cx}" y="{ry}" width="{cw}" height="48" fill="{bg}" stroke="#CBD5E0" stroke-width="1"/>')
            # Wrap long text into 2 lines cleanly
            if len(val) > 58 and cw >= 400:
                mid = val.rfind(", ", 0, 62)
                if mid > 0:
                    l1, l2 = val[:mid + 1], val[mid + 2:]
                    out.append(f'<text x="{cx+8}" y="{ry+20}" class="box-sub">{html.escape(l1)}</text>')
                    out.append(f'<text x="{cx+8}" y="{ry+38}" class="box-sub">{html.escape(l2)}</text>')
                    continue
            if len(val) > 32 and cw < 300:
                mid = val.rfind(" ", 0, 32)
                if mid > 0:
                    l1, l2 = val[:mid], val[mid + 1:]
                    out.append(f'<text x="{cx+8}" y="{ry+20}" class="box-sub">{html.escape(l1)}</text>')
                    out.append(f'<text x="{cx+8}" y="{ry+38}" class="box-sub">{html.escape(l2)}</text>')
                    continue
            fw = "font-weight:700; fill:#0F2744;" if cx == 30 else ""
            out.append(f'<text x="{cx+8}" y="{ry+28}" class="box-sub" style="{fw}">{html.escape(val)}</text>')

    out.append("</svg>")
    return "\n".join(out)


def build_o2c_sequence_svg() -> str:
    w, h = 1280, 700
    out = [SVG_HEADER.format(w=w, h=h)]
    out.append('<text x="30" y="38" class="title">Sequence Diagram — Nghiệp vụ Order-to-Cash (Saga Giữ kho, Thanh toán &amp; Event Bridge)</text>')
    out.append('<text x="30" y="58" class="subtitle">Thể hiện ranh giới giao dịch cục bộ (Local TX), HTTP Saga, Outbox Relay (15s) và các điểm rủi ro nhất quán (RISK-TXN-001)</text>')

    actors = [
        ("Client / POS", 85), ("ApiGateway", 230), ("OrderService", 390), ("Shop_OrderDb", 550),
        ("InventorySvc", 710), ("OutboxWorker", 870), ("CrmService", 1020), ("Accounting/Plt", 1180)
    ]
    for name, cx in actors:
        out.append(f'<rect x="{cx-62}" y="82" width="124" height="36" rx="6" fill="#0F2744"/>')
        out.append(f'<text x="{cx}" y="105" text-anchor="middle" class="box-title" style="font-size:11px">{html.escape(name)}</text>')
        out.append(f'<line x1="{cx}" y1="118" x2="{cx}" y2="665" stroke="#A0AEC0" stroke-width="1.5" stroke-dasharray="5,4"/>')

    steps = [
        (85, 230, "1. POST /api/orders (IdempotencyKey)", "#1B365D", False),
        (230, 390, "2. Forward + X-Correlation-Id", "#1B365D", False),
        (390, 550, "3. Check IdempotencyKey", "#2B6CB0", False),
        (390, 710, "4. Loop sorted (Wh,Var): POST /reserve", "#1B365D", False),
        (710, 390, "5. 200 OK (UPDLOCK + Inbox Checked)", "#2F855A", True),
        (390, 550, "6. SP ord.usp_Order_Create (RESERVED)", "#2B6CB0", False),
        (390, 85, "7. 200 Created (OrderNo, ExpiresAtUtc)", "#2F855A", True),
        (85, 390, "8. POST /api/payments (IdempotencyKey)", "#1B365D", False),
        (390, 550, "9. SP ord.usp_Payment_Record (COMMIT TX1)", "#2B6CB0", False),
        (390, 550, "10. SP ord.usp_Outbox_EnqueueEvent (TX2 - RISK!)", "#C53030", False),
        (870, 550, "11. Poll msg.OutboxMessages (15s batch 50)", "#4A5568", True),
        (870, 1020, "12. POST /api/events/order-paid (Inbox -> Loyalty/AR)", "#22543D", False),
        (870, 1180, "13. POST /accounting & /notifications (Err Swallowed!)", "#C53030", False),
        (870, 550, "14. MarkOutboxProcessed (Status=Processed)", "#C53030", False),
    ]
    for i, (x1, x2, lbl, col, dash) in enumerate(steps):
        y = 148 + i * 37
        st = f'stroke="{col}" stroke-width="2"'
        if dash:
            st += ' stroke-dasharray="6,3"'
        mk = "arrow-red" if col == "#C53030" else "arrow"
        out.append(f'<line x1="{x1}" y1="{y}" x2="{x2}" y2="{y}" {st} marker-end="url(#{mk})"/>')
        mx = (x1 + x2) / 2
        out.append(f'<rect x="{mx-140}" y="{y-17}" width="280" height="15" rx="2" fill="#FFFFFF" fill-opacity="0.92"/>')
        out.append(f'<text x="{mx}" y="{y-6}" text-anchor="middle" class="edge-lbl" fill="{col}">{html.escape(lbl)}</text>')

    out.append("</svg>")
    return "\n".join(out)


def build_service_erd_svg(slug: str, svc_schema: dict) -> str:
    db = svc_schema["database"]
    tables = [t for t in svc_schema["tables"] if t["tableName"] != "sysdiagrams"]
    rels = svc_schema["relationships"]

    # Grid layout: up to 4 columns per row for clean readability
    n = len(tables)
    ncols = 4 if n >= 8 else (3 if n >= 4 else max(1, n))
    nrows = (n + ncols - 1) // ncols
    card_w = 290
    card_h = 152
    gap_x = 34
    gap_y = 34
    w = max(920, 40 + ncols * (card_w + gap_x))
    h = 110 + nrows * (card_h + gap_y) + 60

    out = [SVG_HEADER.format(w=w, h=h)]
    out.append(f'<text x="28" y="36" class="title">ERD — {html.escape(db["databaseName"])} ({html.escape(svc_schema["service"]["name"])})</text>')
    out.append(f'<text x="28" y="56" class="subtitle">{len(tables)} Bảng nghiệp vụ | {db["fkCount"]} Khóa ngoại vật lý (FK) | {db["indexCount"]} Indexes | {db["procedureCount"]} Stored Procedures | Trạng thái: {db["verificationStatus"]}</text>')

    pos = {}
    for idx, t in enumerate(tables):
        r, c = idx // ncols, idx % ncols
        x = 28 + c * (card_w + gap_x)
        y = 80 + r * (card_h + gap_y)
        pos[t["fullName"]] = (x, y)

    # Draw subtle FK connector lines underneath cards
    for rel in rels:
        if rel["sourceTable"] in pos and rel["targetTable"] in pos:
            sx, sy = pos[rel["sourceTable"]]
            tx, ty = pos[rel["targetTable"]]
            x1, y1 = sx + card_w / 2, sy + card_h / 2
            x2, y2 = tx + card_w / 2, ty + card_h / 2
            out.append(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="#90CDF4" stroke-width="1.8" stroke-dasharray="4,2"/>')

    # Draw table cards
    for t in tables:
        x, y = pos[t["fullName"]]
        hdr_color = "#0F2744" if t["isAggregateRoot"] else ("#2F855A" if t["schemaName"] == "msg" else "#2B6CB0")
        out.append(f'<rect x="{x}" y="{y}" width="{card_w}" height="{card_h}" rx="6" fill="#FFFFFF" stroke="{hdr_color}" stroke-width="1.6" filter="url(#shadow)"/>')
        out.append(f'<rect x="{x}" y="{y}" width="{card_w}" height="26" rx="5" fill="{hdr_color}"/>')
        title_txt = t["fullName"] + (" [AR]" if t["isAggregateRoot"] else "")
        out.append(f'<text x="{x+10}" y="{y+17}" class="box-title" style="font-size:11px">{html.escape(title_txt[:36])}</text>')

        # Show up to 6 key/important columns
        key_cols = [c for c in t["columns"] if c["isPk"] or c["fkTarget"] != "-" or c["columnName"] in ("OrganizationId", "RowVersion", "RowVer")]
        other_cols = [c for c in t["columns"] if c not in key_cols]
        display_cols = (key_cols + other_cols)[:6]
        for ci, col in enumerate(display_cols):
            cy = y + 44 + ci * 16.5
            badge = "PK" if col["isPk"] else ("FK" if col["fkTarget"] != "-" else "  ")
            bcol = "#C53030" if badge == "PK" else ("#2B6CB0" if badge == "FK" else "#718096")
            out.append(f'<text x="{x+10}" y="{cy}" class="badge" fill="{bcol}">{badge}</text>')
            cname = col["columnName"][:22]
            ctype = col["databaseType"].replace("UNIQUEIDENTIFIER", "GUID").replace("DATETIME2(0)", "DT2").replace("ROWVERSION (BINARY(8))", "ROWVER")[:15]
            out.append(f'<text x="{x+34}" y="{cy}" class="box-sub" style="font-size:10px">{html.escape(cname)}</text>')
            out.append(f'<text x="{x+card_w-8}" y="{cy}" text-anchor="end" class="box-sub" style="font-size:9.5px; fill:#718096">{html.escape(ctype)}</text>')

        if len(t["columns"]) > 6:
            out.append(f'<text x="{x+10}" y="{y+card_h-7}" class="box-sub" style="font-size:9.5px; fill:#718096">+{len(t["columns"])-6} cột khác (Tổng: {len(t["columns"])} cột | FK: {t["foreignKeyCount"]})</text>')
        else:
            out.append(f'<text x="{x+10}" y="{y+card_h-7}" class="box-sub" style="font-size:9.5px; fill:#718096">Tổng: {len(t["columns"])} cột | FK: {t["foreignKeyCount"]} | Idx: {t["indexCount"]}</text>')

    # Legend at bottom
    ly = h - 30
    out.append(f'<rect x="28" y="{ly-12}" width="14" height="14" rx="2" fill="#0F2744"/><text x="48" y="{ly}" class="box-sub">Aggregate Root [AR]</text>')
    out.append(f'<rect x="190" y="{ly-12}" width="14" height="14" rx="2" fill="#2B6CB0"/><text x="210" y="{ly}" class="box-sub">Entity / Lookup Table</text>')
    out.append(f'<rect x="370" y="{ly-12}" width="14" height="14" rx="2" fill="#2F855A"/><text x="390" y="{ly}" class="box-sub">Messaging (Outbox/Inbox)</text>')
    out.append(f'<line x1="565" y1="{ly-5}" x2="605" y2="{ly-5}" stroke="#90CDF4" stroke-width="2" stroke-dasharray="4,2"/><text x="615" y="{ly}" class="box-sub">Physical Foreign Key Relation</text>')
    out.append("</svg>")
    return "\n".join(out)


def render_svgs_to_png(svg_files: list[tuple[Path, Path, int, int]]):
    browser = find_browser()
    if not browser:
        print("WARNING: No Chrome/Edge found for SVG->PNG rasterization!")
        return
    PNG_DIR.mkdir(parents=True, exist_ok=True)
    for svg_path, png_path, w, h in svg_files:
        html_path = svg_path.with_suffix(".html")
        svg_uri = svg_path.resolve().as_uri()
        html_path.write_text(
            f'<!DOCTYPE html><html><head><meta charset="utf-8"><style>html,body{{margin:0;padding:0;background:#fff;overflow:hidden;}}</style></head>'
            f'<body><img src="{svg_uri}" width="{w}" height="{h}" style="display:block;"/></body></html>',
            encoding="utf-8",
        )
        cmd = [
            browser,
            "--headless=new",
            "--disable-gpu",
            "--hide-scrollbars",
            "--force-device-scale-factor=2",
            f"--window-size={w},{h}",
            f"--screenshot={str(png_path)}",
            html_path.resolve().as_uri(),
        ]
        subprocess.run(cmd, capture_output=True, timeout=30)
        ok = png_path.exists() and png_path.stat().st_size > 1000
        print(f"  PNG {'OK' if ok else 'FAIL'}: {png_path.name} ({png_path.stat().st_size if png_path.exists() else 0} bytes)")


def main():
    canonical = json.load(open(SCRATCH / "canonical_metadata.json", encoding="utf-8"))
    write_architecture_mmds(canonical)
    write_service_erds(canonical)

    SVG_DIR.mkdir(parents=True, exist_ok=True)
    PNG_DIR.mkdir(parents=True, exist_ok=True)
    jobs = []

    arch_svgs = [
        ("system-database", build_system_arch_svg(canonical), 1360, 820),
        ("cross-service-data-flow", build_cross_service_flow_svg(), 1280, 680),
        ("data-ownership", build_data_ownership_svg(canonical), 1280, 620),
        ("sequence-o2c-saga", build_o2c_sequence_svg(), 1280, 700),
    ]
    for name, content, w, h in arch_svgs:
        sp = SVG_DIR / f"{name}.svg"
        sp.write_text(content, encoding="utf-8")
        jobs.append((sp, PNG_DIR / f"{name}.png", w, h))

    # Per-service ERD SVGs
    schemas_dir = DOCS_DB / "schemas"
    for svc in canonical["services"]:
        if not svc["databaseName"]:
            continue
        slug = svc["slug"]
        sch = json.load(open(schemas_dir / f"{slug}.schema.json", encoding="utf-8"))
        svg_str = build_service_erd_svg(slug, sch)
        wm = re.search(r'width="(\d+)" height="(\d+)"', svg_str)
        w, h = (int(wm.group(1)), int(wm.group(2))) if wm else (1200, 800)
        sp = SVG_DIR / f"{slug}-erd.svg"
        sp.write_text(svg_str, encoding="utf-8")
        jobs.append((sp, PNG_DIR / f"{slug}-erd.png", w, h))

    print(f"Generated {len(list(DIAGRAMS_DIR.glob('*.mmd')))} Mermaid files and {len(jobs)} vector SVGs. Rasterizing to high-DPI PNG...")
    render_svgs_to_png(jobs)


if __name__ == "__main__":
    main()

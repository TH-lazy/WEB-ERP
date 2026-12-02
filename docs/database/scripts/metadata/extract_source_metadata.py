"""
Static Source & SQL Migration Analyzer for ERP ELITE.
Scans all C# services (API/, QA/src/) and SQL scripts (SQL/, QA/sql/) to extract:
- Stored procedures called by each Repository (file, line, method, SP name, TVP name)
- Models / Entities (file, line, class, properties & CLR types)
- Controllers / API routes & [Authorize(Policy=...)] permissions
- Cross-service HTTP / Event / Cache / Search dependencies
- SQL DDL/Migration inventory (tables, columns, altered columns, indexes, SPs, views, functions, triggers, RLS, THROW codes)
"""
import json
import os
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]

SERVICE_DIRS = {
    "IdentityService": ROOT / "API/IDENTITY_SERVICE/IdentityService/IdentityService",
    "SettingsService": ROOT / "API/SETTINGS_SERVICE/SettingsService",
    "ProductService": ROOT / "API/PRODUCT_SERVICE/ProductService",
    "InventoryService": ROOT / "API/INVENTORY_SERVICE/InventoryService",
    "OrderService": ROOT / "API/ORDER_SERVICE/OrderService",
    "PurchaseService": ROOT / "API/PURCHASE_SERVICE/PurchaseService",
    "CrmService": ROOT / "API/CRM_SERVICE/CrmService",
    "PlatformService": ROOT / "API/PLATFORM_SERVICE/PlatformService",
    "AccountingService": ROOT / "API/ACCOUNTING_SERVICE/AccountingService",
    "ApiGateway": ROOT / "API/API_GATEWAY/ApiGateway",
    "ERP.BuildingBlocks": ROOT / "API/INFRASTRUCTURE/ERP.BuildingBlocks",
    "ERP.QA": ROOT / "QA/src",
}

SP_PATTERN = re.compile(r'"([a-zA-Z_][a-zA-Z0-9_]*\.usp_[a-zA-Z0-9_]+)"')
TVP_PATTERN = re.compile(r'"([a-zA-Z_][a-zA-Z0-9_]*\.tt_[a-zA-Z0-9_]+)"')
SESSION_CTX_PATTERN = re.compile(r'sp_set_session_context', re.IGNORECASE)
HTTP_CLIENT_PATTERN = re.compile(r'CreateClient\("([^"]+)"\)|AddHttpClient\("([^"]+)"')
CACHE_KEY_PATTERN = re.compile(r'\$(?:"([^"]*(?::[^"]*)+)"|"([^"]*)")')
AUTH_POLICY_PATTERN = re.compile(r'\[Authorize(?:\((?:Policy\s*=\s*)?"([^"]+)"\))?\]')
ROUTE_ATTR_PATTERN = re.compile(r'\[(Route|HttpGet|HttpPost|HttpPut|HttpPatch|HttpDelete)(?:\("([^"]*)"\))?\]')
CLASS_PATTERN = re.compile(r'^\s*public\s+(?:sealed\s+|abstract\s+|partial\s+|static\s+)?(?:class|record)\s+([A-Za-z0-9_]+)')
PROP_PATTERN = re.compile(r'^\s*public\s+([A-Za-z0-9_<>\?,\s\[\]]+?)\s+([A-Za-z0-9_]+)\s*\{\s*get;')


def relpath(p: Path) -> str:
    return str(p.relative_to(ROOT)).replace("\\", "/")


def analyze_service_cs(svc_name: str, svc_dir: Path) -> dict:
    info = {
        "service": svc_name,
        "rootPath": relpath(svc_dir),
        "csFiles": [],
        "models": [],
        "storedProcedureCalls": [],
        "tvpUsages": [],
        "sessionContextCalls": [],
        "httpClients": [],
        "endpoints": [],
        "cacheUsages": [],
        "eventReferences": [],
    }
    if not svc_dir.exists():
        return info

    for cs in sorted(svc_dir.rglob("*.cs")):
        if any(part in ("bin", "obj") for part in cs.parts):
            continue
        rp = relpath(cs)
        info["csFiles"].append(rp)
        lines = cs.read_text(encoding="utf-8", errors="replace").splitlines()
        cur_class = None
        cur_model = None
        ctrl_route = ""
        pending_auth = []
        for idx, line in enumerate(lines, 1):
            cm = CLASS_PATTERN.match(line)
            if cm:
                cur_class = cm.group(1)
                if "/Models/" in rp or "/Entities/" in rp:
                    cur_model = {"className": cur_class, "file": rp, "line": idx, "properties": []}
                    info["models"].append(cur_model)
                else:
                    cur_model = None

            if cur_model is not None:
                pm = PROP_PATTERN.match(line)
                if pm:
                    cur_model["properties"].append({
                        "clrType": pm.group(1).strip(),
                        "propertyName": pm.group(2).strip(),
                        "line": idx,
                    })

            for m in SP_PATTERN.finditer(line):
                info["storedProcedureCalls"].append({
                    "spName": m.group(1),
                    "file": rp,
                    "line": idx,
                    "className": cur_class,
                })
            for m in TVP_PATTERN.finditer(line):
                info["tvpUsages"].append({
                    "tvpName": m.group(1),
                    "file": rp,
                    "line": idx,
                    "className": cur_class,
                })
            if SESSION_CTX_PATTERN.search(line):
                info["sessionContextCalls"].append({"file": rp, "line": idx, "snippet": line.strip()[:140]})
            for m in HTTP_CLIENT_PATTERN.finditer(line):
                cname = m.group(1) or m.group(2)
                info["httpClients"].append({"clientName": cname, "file": rp, "line": idx, "className": cur_class})

            if "IAppCacheService" in line or "_cache." in line:
                info["cacheUsages"].append({"file": rp, "line": idx, "snippet": line.strip()[:140]})

            if any(k in line for k in ("OutboxMessage", "InboxMessage", "PublishAsync", "OrderPaid", "OrderReturned", "UserSessionRevoked", "RolePermissionsChanged", "Inventory", "api/events")):
                if any(k in line for k in ("Outbox", "Inbox", "PublishAsync", "OrderPaid", "OrderReturned", "UserSessionRevoked", "RolePermissionsChanged", "/events")):
                    info["eventReferences"].append({"file": rp, "line": idx, "snippet": line.strip()[:160]})

            # Endpoints
            if "/Controllers/" in rp or rp.endswith("Program.cs"):
                am = AUTH_POLICY_PATTERN.search(line)
                if am:
                    pending_auth.append(am.group(1) or "Authenticated")
                rm = ROUTE_ATTR_PATTERN.search(line)
                if rm:
                    attr, tmpl = rm.group(1), rm.group(2) or ""
                    if attr == "Route":
                        ctrl_route = tmpl
                    else:
                        info["endpoints"].append({
                            "httpMethod": attr.replace("Http", "").upper(),
                            "controllerRoute": ctrl_route,
                            "actionRoute": tmpl,
                            "policies": list(pending_auth),
                            "file": rp,
                            "line": idx,
                            "className": cur_class,
                        })
                        pending_auth = []
                elif "[AllowAnonymous]" in line:
                    pending_auth.append("AllowAnonymous")

    return info


def analyze_sql_files() -> dict:
    sql_roots = [ROOT / "SQL", ROOT / "QA/sql", ROOT / "QA/automation/sql"]
    files_data = []
    manifest = json.loads((ROOT / "deploy.manifest.json").read_text(encoding="utf-8"))
    deploy_state = json.loads((ROOT / ".deploy-state.json").read_text(encoding="utf-8"))
    manifest_scripts = [b["script"].replace("\\", "/") for b in manifest.get("sqlBootstrap", [])] + [
        s.replace("\\", "/") for s in manifest.get("sqlScripts", [])
    ]
    deployed_hashes = deploy_state.get("sqlHashes", {})

    re_use = re.compile(r'^\s*USE\s+\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_tbl = re.compile(r'CREATE\s+TABLE\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_alter_tbl = re.compile(r'ALTER\s+TABLE\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_sp = re.compile(r'CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_view = re.compile(r'CREATE\s+(?:OR\s+ALTER\s+)?VIEW\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_fn = re.compile(r'CREATE\s+(?:OR\s+ALTER\s+)?FUNCTION\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_tr = re.compile(r'CREATE\s+(?:OR\s+ALTER\s+)?TRIGGER\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_idx = re.compile(r'CREATE\s+(?:UNIQUE\s+)?(?:CLUSTERED\s+|NONCLUSTERED\s+)?INDEX\s+\[?([A-Za-z0-9_]+)\]?\s+ON\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_create_type = re.compile(r'CREATE\s+TYPE\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?\s+AS\s+TABLE', re.IGNORECASE)
    re_rls = re.compile(r'CREATE\s+SECURITY\s+POLICY\s+(?:\[?([A-Za-z0-9_]+)\]?\.)?\[?([A-Za-z0-9_]+)\]?', re.IGNORECASE)
    re_throw = re.compile(r'THROW\s+(\d+)\s*,\s*N?\'([^\']+)\'', re.IGNORECASE)

    for sr in sql_roots:
        if not sr.exists():
            continue
        for f in sorted(sr.rglob("*.sql")):
            rp = relpath(f)
            text = f.read_text(encoding="utf-8", errors="replace")
            lines = text.splitlines()
            cur_db = "UNKNOWN"
            if "IdentityDb" in rp or "02_Auth" in rp or "02_Iam" in rp:
                cur_db = "Shop_IdentityDb"
            elif "CatalogDb" in rp or "03_Master" in rp:
                cur_db = "Shop_CatalogDb"
            elif "InventoryDb" in rp or "05_Inventory" in rp or "06_InventoryReceipt" in rp:
                cur_db = "Shop_InventoryDb"
            elif "OrderDb" in rp or "07_Sales" in rp:
                cur_db = "Shop_OrderDb"
            elif "06_Purchase" in rp:
                cur_db = "Shop_PurchaseDb"
            elif "04_CRM" in rp:
                cur_db = "Shop_CrmDb"
            elif "SettingsDb" in rp or "08_Settings" in rp or "01_Settings" in rp:
                cur_db = "Shop_SettingsDb"
            elif "PlatformDb" in rp:
                cur_db = "Shop_PlatformDb"
            elif "AccountingDb" in rp:
                cur_db = "Shop_AccountingDb"
            elif "Shop_QaDb" in rp:
                cur_db = "Shop_QaDb"

            entry = {
                "file": rp,
                "lineCount": len(lines),
                "inDeployManifest": rp in manifest_scripts,
                "inDeployState": rp in deployed_hashes,
                "databasesTouched": [],
                "tablesCreated": [],
                "tablesAltered": [],
                "procedures": [],
                "views": [],
                "functions": [],
                "triggers": [],
                "indexes": [],
                "tableTypes": [],
                "securityPolicies": [],
                "throwRules": [],
            }
            dbs_seen = set()
            for idx, line in enumerate(lines, 1):
                stripped = line.strip()
                if stripped.startswith("--"):
                    continue
                um = re_use.match(line)
                if um:
                    cur_db = um.group(1)
                    dbs_seen.add(cur_db)
                for m in re_create_tbl.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["tablesCreated"].append({"db": cur_db, "schema": m.group(1) or "dbo", "table": m.group(2), "line": idx})
                for m in re_alter_tbl.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["tablesAltered"].append({"db": cur_db, "schema": m.group(1) or "dbo", "table": m.group(2), "line": idx, "snippet": stripped[:140]})
                for m in re_create_sp.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["procedures"].append({"db": cur_db, "schema": m.group(1) or "dbo", "name": m.group(2), "line": idx})
                for m in re_create_view.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["views"].append({"db": cur_db, "schema": m.group(1) or "dbo", "name": m.group(2), "line": idx})
                for m in re_create_fn.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["functions"].append({"db": cur_db, "schema": m.group(1) or "dbo", "name": m.group(2), "line": idx})
                for m in re_create_tr.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["triggers"].append({"db": cur_db, "schema": m.group(1) or "dbo", "name": m.group(2), "line": idx})
                for m in re_create_idx.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["indexes"].append({"db": cur_db, "name": m.group(1), "schema": m.group(2) or "dbo", "table": m.group(3), "line": idx})
                for m in re_create_type.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["tableTypes"].append({"db": cur_db, "schema": m.group(1) or "dbo", "name": m.group(2), "line": idx})
                for m in re_rls.finditer(line):
                    dbs_seen.add(cur_db)
                    entry["securityPolicies"].append({"db": cur_db, "schema": m.group(1) or "dbo", "name": m.group(2), "line": idx})
                for m in re_throw.finditer(line):
                    entry["throwRules"].append({"db": cur_db, "code": int(m.group(1)), "message": m.group(2), "line": idx})

            entry["databasesTouched"] = sorted(dbs_seen)
            files_data.append(entry)

    return {
        "manifestOrder": manifest_scripts,
        "deployStateCount": len(deployed_hashes),
        "lastSqlDeployUtc": deploy_state.get("lastSqlDeployUtc"),
        "sqlFiles": files_data,
    }


def main():
    out_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "source_metadata.json")
    services = {}
    for svc, sdir in SERVICE_DIRS.items():
        services[svc] = analyze_service_cs(svc, sdir)
        s = services[svc]
        print(f"{svc:20s} | cs={len(s['csFiles']):2d} models={len(s['models']):2d} spCalls={len(s['storedProcedureCalls']):2d} tvps={len(s['tvpUsages']):2d} eps={len(s['endpoints']):2d} httpClients={len(s['httpClients']):2d} sessCtx={len(s['sessionContextCalls']):2d}")

    sql_data = analyze_sql_files()
    print(f"SQL files analyzed: {len(sql_data['sqlFiles'])} (manifest={len(sql_data['manifestOrder'])}, deployState={sql_data['deployStateCount']})")

    payload = {"services": services, "sql": sql_data}
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(payload, f, indent=2, ensure_ascii=False)
    print(f"Saved source metadata to: {out_path}")


if __name__ == "__main__":
    main()

"""
Read-only SQL Server Metadata Extractor for ERP ELITE.
Queries ONLY sys.* catalog metadata views via sqlcmd (Integrated Security / read-only).
NEVER modifies data or schema; NEVER reads business/PII table rows.
"""
import json
import os
import subprocess
import sys
from datetime import datetime, timezone

SERVER = os.environ.get("ERP_SQL_SERVER", "localhost")
DATABASES = [
    "Shop_IdentityDb",
    "Shop_SettingsDb",
    "Shop_CatalogDb",
    "Shop_InventoryDb",
    "Shop_OrderDb",
    "Shop_PurchaseDb",
    "Shop_CrmDb",
    "Shop_PlatformDb",
    "Shop_AccountingDb",
]

METADATA_QUERY = r"""
SET NOCOUNT ON;
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

DECLARE @dbName SYSNAME = DB_NAME();

DECLARE @result NVARCHAR(MAX) = (
    SELECT
        @dbName AS databaseName,
        CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(128)) AS serverProductVersion,
        CAST(SERVERPROPERTY('Edition') AS NVARCHAR(128)) AS serverEdition,
        (SELECT compatibility_level FROM sys.databases WHERE name = @dbName) AS compatibilityLevel,
        (SELECT collation_name FROM sys.databases WHERE name = @dbName) AS collationName,
        (SELECT recovery_model_desc FROM sys.databases WHERE name = @dbName) AS recoveryModel,
        (SELECT state_desc FROM sys.databases WHERE name = @dbName) AS stateDesc,
        (SELECT CONVERT(VARCHAR(30), create_date, 126) FROM sys.databases WHERE name = @dbName) AS createDate,
        (
            SELECT
                f.name AS fileName,
                f.type_desc AS fileType,
                CAST(f.size * 8.0 / 1024.0 AS DECIMAL(18,2)) AS sizeMb,
                f.growth,
                f.is_percent_growth AS isPercentGrowth
            FROM sys.database_files f
            FOR JSON PATH
        ) AS files,
        (
            SELECT s.name AS schemaName, USER_NAME(s.principal_id) AS ownerName
            FROM sys.schemas s
            WHERE s.schema_id < 16384 AND s.name NOT IN ('guest','INFORMATION_SCHEMA','sys')
            ORDER BY s.name
            FOR JSON PATH
        ) AS schemas,
        (
            SELECT
                s.name AS schemaName,
                t.name AS tableName,
                t.object_id AS objectId,
                t.temporal_type_desc AS temporalType,
                ISNULL((
                    SELECT SUM(p.row_count)
                    FROM sys.dm_db_partition_stats p
                    WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)
                ), 0) AS approxRowCount,
                (
                    SELECT
                        c.column_id AS ordinal,
                        c.name AS columnName,
                        ty.name AS baseType,
                        CASE
                            WHEN ty.name IN ('nvarchar','nchar') THEN CASE WHEN c.max_length = -1 THEN 'MAX' ELSE CAST(c.max_length / 2 AS VARCHAR(10)) END
                            WHEN ty.name IN ('varchar','char','varbinary','binary') THEN CASE WHEN c.max_length = -1 THEN 'MAX' ELSE CAST(c.max_length AS VARCHAR(10)) END
                            ELSE NULL
                        END AS lengthSpec,
                        c.max_length AS maxLengthBytes,
                        c.precision AS [precision],
                        c.scale AS [scale],
                        c.is_nullable AS isNullable,
                        c.is_identity AS isIdentity,
                        c.is_computed AS isComputed,
                        cc.definition AS computedDefinition,
                        dc.name AS defaultConstraintName,
                        dc.definition AS defaultDefinition,
                        c.is_rowguidcol AS isRowGuidCol
                    FROM sys.columns c
                    JOIN sys.types ty ON c.user_type_id = ty.user_type_id
                    LEFT JOIN sys.default_constraints dc ON c.default_object_id = dc.object_id
                    LEFT JOIN sys.computed_columns cc ON c.object_id = cc.object_id AND c.column_id = cc.column_id
                    WHERE c.object_id = t.object_id
                    ORDER BY c.column_id
                    FOR JSON PATH
                ) AS columns
            FROM sys.tables t
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name
            FOR JSON PATH
        ) AS tables,
        (
            SELECT
                kc.name AS constraintName,
                kc.type_desc AS constraintType,
                s.name AS schemaName,
                t.name AS tableName,
                i.type_desc AS indexType,
                (
                    SELECT c.name AS columnName, ic.key_ordinal AS keyOrdinal, ic.is_descending_key AS isDescending
                    FROM sys.index_columns ic
                    JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                    WHERE ic.object_id = kc.parent_object_id AND ic.index_id = kc.unique_index_id
                    ORDER BY ic.key_ordinal
                    FOR JSON PATH
                ) AS columns
            FROM sys.key_constraints kc
            JOIN sys.tables t ON kc.parent_object_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            JOIN sys.indexes i ON kc.parent_object_id = i.object_id AND kc.unique_index_id = i.index_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name, kc.name
            FOR JSON PATH
        ) AS keyConstraints,
        (
            SELECT
                fk.name AS constraintName,
                ss.name AS sourceSchema,
                st.name AS sourceTable,
                ts.name AS targetSchema,
                tt.name AS targetTable,
                fk.delete_referential_action_desc AS deleteAction,
                fk.update_referential_action_desc AS updateAction,
                fk.is_disabled AS isDisabled,
                fk.is_not_trusted AS isNotTrusted,
                (
                    SELECT
                        sc.name AS sourceColumn,
                        tc.name AS targetColumn,
                        fkc.constraint_column_id AS ordinal
                    FROM sys.foreign_key_columns fkc
                    JOIN sys.columns sc ON fkc.parent_object_id = sc.object_id AND fkc.parent_column_id = sc.column_id
                    JOIN sys.columns tc ON fkc.referenced_object_id = tc.object_id AND fkc.referenced_column_id = tc.column_id
                    WHERE fkc.constraint_object_id = fk.object_id
                    ORDER BY fkc.constraint_column_id
                    FOR JSON PATH
                ) AS columns
            FROM sys.foreign_keys fk
            JOIN sys.tables st ON fk.parent_object_id = st.object_id
            JOIN sys.schemas ss ON st.schema_id = ss.schema_id
            JOIN sys.tables tt ON fk.referenced_object_id = tt.object_id
            JOIN sys.schemas ts ON tt.schema_id = ts.schema_id
            ORDER BY ss.name, st.name, fk.name
            FOR JSON PATH
        ) AS foreignKeys,
        (
            SELECT
                ck.name AS constraintName,
                s.name AS schemaName,
                t.name AS tableName,
                col.name AS columnName,
                ck.definition AS [definition],
                ck.is_disabled AS isDisabled,
                ck.is_not_trusted AS isNotTrusted
            FROM sys.check_constraints ck
            JOIN sys.tables t ON ck.parent_object_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            LEFT JOIN sys.columns col ON ck.parent_object_id = col.object_id AND ck.parent_column_id = col.column_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name, ck.name
            FOR JSON PATH
        ) AS checkConstraints,
        (
            SELECT
                dc.name AS constraintName,
                s.name AS schemaName,
                t.name AS tableName,
                col.name AS columnName,
                dc.definition AS [definition]
            FROM sys.default_constraints dc
            JOIN sys.tables t ON dc.parent_object_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            JOIN sys.columns col ON dc.parent_object_id = col.object_id AND dc.parent_column_id = col.column_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name, col.column_id
            FOR JSON PATH
        ) AS defaultConstraints,
        (
            SELECT
                i.name AS indexName,
                s.name AS schemaName,
                t.name AS tableName,
                i.type_desc AS indexType,
                i.is_unique AS isUnique,
                i.is_primary_key AS isPrimaryKey,
                i.is_unique_constraint AS isUniqueConstraint,
                i.has_filter AS hasFilter,
                i.filter_definition AS filterDefinition,
                (
                    SELECT
                        c.name AS columnName,
                        ic.key_ordinal AS keyOrdinal,
                        ic.is_descending_key AS isDescending,
                        ic.is_included_column AS isIncluded
                    FROM sys.index_columns ic
                    JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                    WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    ORDER BY ic.is_included_column, ic.key_ordinal, ic.index_column_id
                    FOR JSON PATH
                ) AS columns
            FROM sys.indexes i
            JOIN sys.tables t ON i.object_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.is_ms_shipped = 0 AND i.name IS NOT NULL
            ORDER BY s.name, t.name, i.index_id
            FOR JSON PATH
        ) AS indexes,
        (
            SELECT
                s.name AS schemaName,
                p.name AS procedureName,
                CONVERT(VARCHAR(30), p.create_date, 126) AS createDate,
                CONVERT(VARCHAR(30), p.modify_date, 126) AS modifyDate,
                (
                    SELECT
                        pr.parameter_id AS ordinal,
                        pr.name AS paramName,
                        ty.name AS typeName,
                        pr.max_length AS maxLength,
                        pr.precision AS [precision],
                        pr.scale AS [scale],
                        pr.is_output AS isOutput,
                        pr.is_readonly AS isReadOnly
                    FROM sys.parameters pr
                    JOIN sys.types ty ON pr.user_type_id = ty.user_type_id
                    WHERE pr.object_id = p.object_id
                    ORDER BY pr.parameter_id
                    FOR JSON PATH
                ) AS parameters
            FROM sys.procedures p
            JOIN sys.schemas s ON p.schema_id = s.schema_id
            WHERE p.is_ms_shipped = 0
            ORDER BY s.name, p.name
            FOR JSON PATH
        ) AS procedures,
        (
            SELECT
                s.name AS schemaName,
                v.name AS viewName,
                CONVERT(VARCHAR(30), v.modify_date, 126) AS modifyDate
            FROM sys.views v
            JOIN sys.schemas s ON v.schema_id = s.schema_id
            WHERE v.is_ms_shipped = 0
            ORDER BY s.name, v.name
            FOR JSON PATH
        ) AS views,
        (
            SELECT
                s.name AS schemaName,
                o.name AS functionName,
                o.type_desc AS functionType
            FROM sys.objects o
            JOIN sys.schemas s ON o.schema_id = s.schema_id
            WHERE o.type IN ('FN','IF','TF','FS','FT') AND o.is_ms_shipped = 0
            ORDER BY s.name, o.name
            FOR JSON PATH
        ) AS functions,
        (
            SELECT
                s.name AS schemaName,
                t.name AS tableName,
                tr.name AS triggerName,
                tr.is_disabled AS isDisabled,
                tr.is_instead_of_trigger AS isInsteadOf
            FROM sys.triggers tr
            JOIN sys.tables t ON tr.parent_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE tr.is_ms_shipped = 0
            ORDER BY s.name, t.name, tr.name
            FOR JSON PATH
        ) AS triggers,
        (
            SELECT
                s.name AS schemaName,
                tt.name AS typeName,
                (
                    SELECT c.column_id AS ordinal, c.name AS columnName, ty.name AS baseType, c.max_length AS maxLength, c.precision AS [precision], c.scale AS [scale], c.is_nullable AS isNullable
                    FROM sys.columns c
                    JOIN sys.types ty ON c.user_type_id = ty.user_type_id
                    WHERE c.object_id = tt.type_table_object_id
                    ORDER BY c.column_id
                    FOR JSON PATH
                ) AS columns
            FROM sys.table_types tt
            JOIN sys.schemas s ON tt.schema_id = s.schema_id
            ORDER BY s.name, tt.name
            FOR JSON PATH
        ) AS tableTypes,
        (
            SELECT s.name AS schemaName, sq.name AS sequenceName, CAST(sq.start_value AS NVARCHAR(50)) AS startValue, CAST(sq.increment AS NVARCHAR(50)) AS increment
            FROM sys.sequences sq
            JOIN sys.schemas s ON sq.schema_id = s.schema_id
            FOR JSON PATH
        ) AS sequences,
        (
            SELECT
                sp.name AS policyName,
                s.name AS schemaName,
                sp.is_enabled AS isEnabled,
                sp.is_schema_bound AS isSchemaBound,
                (
                    SELECT
                        pr.predicate_type_desc AS predicateType,
                        pr.operation_desc AS operationDesc,
                        OBJECT_SCHEMA_NAME(pr.target_object_id) AS targetSchema,
                        OBJECT_NAME(pr.target_object_id) AS targetTable,
                        pr.predicate_definition AS predicateDefinition
                    FROM sys.security_predicates pr
                    WHERE pr.object_id = sp.object_id
                    FOR JSON PATH
                ) AS predicates
            FROM sys.security_policies sp
            JOIN sys.schemas s ON sp.schema_id = s.schema_id
            FOR JSON PATH
        ) AS securityPolicies,
        (
            SELECT dp.name AS principalName, dp.type_desc AS principalType, dp.default_schema_name AS defaultSchema
            FROM sys.database_principals dp
            WHERE dp.principal_id > 4 AND dp.name NOT LIKE '##%' AND dp.type IN ('S','U','G','R','E','X')
            ORDER BY dp.type_desc, dp.name
            FOR JSON PATH
        ) AS principals,
        (
            SELECT
                OBJECT_SCHEMA_NAME(ps.object_id) AS schemaName,
                OBJECT_NAME(ps.object_id) AS tableName,
                COUNT(DISTINCT ps.partition_number) AS partitionCount
            FROM sys.dm_db_partition_stats ps
            JOIN sys.tables t ON ps.object_id = t.object_id
            WHERE ps.index_id IN (0, 1) AND t.is_ms_shipped = 0
            GROUP BY ps.object_id
            HAVING COUNT(DISTINCT ps.partition_number) > 1
            FOR JSON PATH
        ) AS partitionedTables
    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
);
SELECT @result;
"""


def query_db(db_name: str) -> dict:
    cmd = [
        "sqlcmd",
        "-S", SERVER,
        "-d", db_name,
        "-E",
        "-C",
        "-y", "0",
        "-Q", METADATA_QUERY,
    ]
    proc = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=30)
    if proc.returncode != 0:
        return {"databaseName": db_name, "error": (proc.stderr or proc.stdout).strip(), "verificationStatus": "UNKNOWN"}
    joined = "".join(line.strip() for line in proc.stdout.splitlines() if line.strip())
    start = joined.find("{")
    end = joined.rfind("}")
    raw = joined[start:end + 1] if start >= 0 and end > start else ""
    if not raw:
        return {"databaseName": db_name, "error": "Empty output", "verificationStatus": "UNKNOWN"}
    data = json.loads(raw)
    data["verificationStatus"] = "VERIFIED_RUNTIME"
    return data


def main():
    out_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "runtime_metadata.json")
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    result = {
        "extractedAtUtc": datetime.now(timezone.utc).isoformat(),
        "server": SERVER,
        "extractionMode": "READ_ONLY_CATALOG_METADATA",
        "databases": {},
    }
    for db in DATABASES:
        info = query_db(db)
        result["databases"][db] = info
        t_cnt = len(info.get("tables") or [])
        c_cnt = sum(len(t.get("columns") or []) for t in (info.get("tables") or []))
        sp_cnt = len(info.get("procedures") or [])
        fk_cnt = len(info.get("foreignKeys") or [])
        idx_cnt = len(info.get("indexes") or [])
        rls_cnt = len(info.get("securityPolicies") or [])
        err = info.get("error", "")
        print(f"{db:20s} | status={info.get('verificationStatus'):16s} | tables={t_cnt:2d} cols={c_cnt:3d} fks={fk_cnt:2d} idx={idx_cnt:3d} sps={sp_cnt:3d} rls={rls_cnt} {err}")

    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(result, f, indent=2, ensure_ascii=False)
    print(f"Saved runtime metadata to: {out_path}")


if __name__ == "__main__":
    main()

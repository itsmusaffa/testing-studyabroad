#!/usr/bin/env python3
"""Inspect a specifically authorized SQLite backup/restore copy, never migrate it.

The optional restore destination must be a new file. This utility never opens its
source read-write and emits no table rows, column values, credentials or paths.
SQLite may need WAL/SHM coordination files near a read-only source. Use a protected
local backup, with writers stopped; do not point the application at the source.
"""
from __future__ import annotations

import argparse
from contextlib import closing
import json
import os
from pathlib import Path
import sqlite3
import sys

# Selected compatibility indicators only, not a complete EF schema, migration
# specification, count of all legacy data, or proof of semantic compatibility.
CURRENT_INDICATORS = {
    "AspNetUsers": ("Id", "VerificationLastSentUnix", "VerificationVersion", "VerificationAttempts",
                    "ResetLastSentUnix", "ResetVersion", "ResetAttempts"),
    "StudentProfiles": ("UserId", "DisplayName", "SubjectInterest", "StudyLevel", "PreferredCountryId", "ProfileKey", "Revision"),
    "UniversityShortlistEntries": ("Id", "UserId", "UniversityId", "CreatedAtUtc"),
    "ApplicationRecords": ("Id", "UserId", "UniversityId", "ProgrammeDescription", "Status", "CreatedAtUtc", "UpdatedAtUtc"),
    "Programmes": ("Id", "Name", "Level", "UniversityId"),
    "Mentors": ("Id", "Name", "Specialty"),
    "SandboxPaymentIntents": ("Id", "BookingRequestId", "SandboxPriceSnapshotId", "TransactionId", "CreatedAtUtc", "DispatchClaimedAtUtc"),
}
LEGACY_MARKERS = ("Applications", "Requirements", "Shortlists", "EmailOtps", "MentorBookings")
# Fixed queries only: outputs are anomaly counts, never row values or identifiers.
# Anomalies are not permission to delete, deduplicate or invent mappings.
REFERENCE_CHECKS = (
    ("profiles_missing_user", {"StudentProfiles": ("UserId",), "AspNetUsers": ("Id",)},
     "SELECT COUNT(*) FROM StudentProfiles p WHERE p.UserId IS NULL OR NOT EXISTS (SELECT 1 FROM AspNetUsers u WHERE u.Id=p.UserId)"),
    ("duplicate_profile_user_groups", {"StudentProfiles": ("UserId",)},
     "SELECT COUNT(*) FROM (SELECT UserId FROM StudentProfiles WHERE UserId IS NOT NULL GROUP BY UserId HAVING COUNT(*) > 1)"),
    ("applications_missing_user", {"Applications": ("UserId",), "AspNetUsers": ("Id",)},
     "SELECT COUNT(*) FROM Applications a WHERE a.UserId IS NULL OR NOT EXISTS (SELECT 1 FROM AspNetUsers u WHERE u.Id=a.UserId)"),
    ("applications_missing_requirement", {"Applications": ("RequirementId",), "Requirements": ("Id",)},
     "SELECT COUNT(*) FROM Applications a WHERE a.RequirementId IS NULL OR NOT EXISTS (SELECT 1 FROM Requirements r WHERE r.Id=a.RequirementId)"),
    ("shortlists_missing_user", {"Shortlists": ("UserId",), "AspNetUsers": ("Id",)},
     "SELECT COUNT(*) FROM Shortlists s WHERE s.UserId IS NULL OR NOT EXISTS (SELECT 1 FROM AspNetUsers u WHERE u.Id=s.UserId)"),
    ("shortlists_missing_requirement", {"Shortlists": ("RequirementId",), "Requirements": ("Id",)},
     "SELECT COUNT(*) FROM Shortlists s WHERE s.RequirementId IS NULL OR NOT EXISTS (SELECT 1 FROM Requirements r WHERE r.Id=s.RequirementId)"),
    ("duplicate_shortlist_pair_groups", {"Shortlists": ("UserId", "RequirementId")},
     "SELECT COUNT(*) FROM (SELECT UserId, RequirementId FROM Shortlists WHERE UserId IS NOT NULL AND RequirementId IS NOT NULL GROUP BY UserId, RequirementId HAVING COUNT(*) > 1)"),
    ("requirements_missing_university", {"Requirements": ("UniversityId",), "Universities": ("Id",)},
     "SELECT COUNT(*) FROM Requirements r WHERE r.UniversityId IS NULL OR NOT EXISTS (SELECT 1 FROM Universities u WHERE u.Id=r.UniversityId)"),
    ("requirements_missing_program", {"Requirements": ("ProgramId",), "Programs": ("Id",)},
     "SELECT COUNT(*) FROM Requirements r WHERE r.ProgramId IS NULL OR NOT EXISTS (SELECT 1 FROM Programs p WHERE p.Id=r.ProgramId)"),
)


def require_e_drive(path: Path) -> None:
    # The owner's Windows storage restriction applies to the resolved paths.
    # SQLite/Windows may still use other system locations; this cannot guarantee otherwise.
    if os.name == "nt" and path.drive.upper() != "E:":
        raise ValueError("The selected path is outside the approved drive.")


def open_readonly(path: Path) -> sqlite3.Connection:
    source = path.resolve(strict=True)
    require_e_drive(source)
    if not source.is_file():
        raise ValueError("A local database file is required.")
    connection = sqlite3.connect(source.as_uri() + "?mode=ro", uri=True, timeout=5.0)
    connection.execute("PRAGMA query_only = ON")
    return connection


def inspect(db: sqlite3.Connection, include_references: bool = False) -> dict:
    tables = {row[0] for row in db.execute("SELECT name FROM sqlite_master WHERE type = 'table'")}
    column_cache: dict[str, set[str]] = {}
    def columns(table: str) -> set[str]:
        if table not in column_cache:
            column_cache[table] = ({row[1] for row in db.execute("SELECT * FROM pragma_table_info(?)", (table,))}
                                   if table in tables else set())
        return column_cache[table]

    missing = {}
    for table, expected in CURRENT_INDICATORS.items():
        absent = [column for column in expected if column not in columns(table)]
        if absent:
            missing[table] = absent
    integrity = db.execute("PRAGMA integrity_check(1)").fetchone()
    # Only a boolean is emitted, never a failing row, its ID, or error details.
    foreign_keys = db.execute("PRAGMA foreign_key_check").fetchone()
    legacy_shape = {"AspNetUsers", "Applications", "Requirements", "Shortlists"} <= tables
    report = {
        "legacy_marker_tables_present": [name for name in LEGACY_MARKERS if name in tables],
        "expected_legacy_shape": legacy_shape,
        "migration_history_table_present": "__EFMigrationsHistory" in tables,
        "selected_current_indicators_missing": missing,
        "integrity_ok": bool(integrity and integrity[0] == "ok"),
        "foreign_key_violations_found": foreign_keys is not None,
        "limitations": "Selected names only; no compatibility, ownership, privacy or migration guarantee.",
    }
    if include_references and legacy_shape and report["integrity_ok"] and not report["foreign_key_violations_found"]:
        # Counts may themselves be sensitive, especially for small datasets. The
        # owner must separately authorize this optional scan and report sharing.
        report["legacy_reference_anomaly_counts"] = {
            name: db.execute(sql).fetchone()[0]
            if all(set(required) <= columns(table) for table, required in requirements.items()) else None
            for name, requirements, sql in REFERENCE_CHECKS
        }
    return report


def restore_new(source: sqlite3.Connection, destination: Path, include_references: bool = False) -> dict:
    # Exclusive creation refuses existing files, including source, symlinks and
    # prior failed outputs. On any subsequent failure, keep the file for review.
    # Use an owner-controlled directory without concurrent untrusted writers.
    require_e_drive(destination.parent.resolve(strict=True))
    with destination.open("xb"):
        pass
    with closing(sqlite3.connect(destination.resolve(strict=True).as_uri() + "?mode=rw", uri=True, timeout=5.0)) as target:
        source.backup(target)
    with closing(open_readonly(destination)) as restored:
        return inspect(restored, include_references)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Read-only schema preflight; optional restore to a new protected file. No migration.")
    parser.add_argument("--backup", required=True, type=Path, help="Owner-authorized local backup copy, not a live database")
    parser.add_argument("--restore-new", type=Path, help="Optional NEW protected local restore file; never overwrites")
    parser.add_argument("--legacy-reference-summary", action="store_true",
                        help="Optional data scan: emit only aggregate reference anomaly counts (may be sensitive)")
    args = parser.parse_args(argv)
    try:
        with closing(open_readonly(args.backup)) as backup:
            backup_report = inspect(backup, args.legacy_reference_summary)
            if not backup_report["integrity_ok"] or backup_report["foreign_key_violations_found"]:
                print(json.dumps({"status": "backup_checks_failed", "backup": backup_report}, indent=2))
                return 2
            if not backup_report["expected_legacy_shape"]:
                print(json.dumps({"status": "unrecognized_backup", "backup": backup_report}, indent=2))
                return 2
            report = {"status": "inspected_not_migrated", "backup": backup_report}
            if args.restore_new is not None:
                report["restore"] = restore_new(backup, args.restore_new, args.legacy_reference_summary)
                if not report["restore"]["integrity_ok"] or report["restore"]["foreign_key_violations_found"]:
                    report["status"] = "restore_checks_failed"
                    print(json.dumps(report, indent=2))
                    return 2
                # Equivalent summaries are not proof that every row matches.
                if report["restore"] != backup_report:
                    report["status"] = "restore_summary_mismatch"
                    print(json.dumps(report, indent=2))
                    return 2
        print(json.dumps(report, indent=2))
        return 0
    except (OSError, sqlite3.Error, ValueError):
        # Do not print exception text: it can contain file paths or database data.
        print("Preflight failed; no migration was attempted. A newly created restore file, if any, was left in place.", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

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


def inspect(db: sqlite3.Connection) -> dict:
    tables = {row[0] for row in db.execute("SELECT name FROM sqlite_master WHERE type = 'table'")}
    missing = {}
    for table, expected in CURRENT_INDICATORS.items():
        if table not in tables:
            missing[table] = list(expected)
            continue
        actual = {row[1] for row in db.execute("SELECT * FROM pragma_table_info(?)", (table,))}
        absent = [column for column in expected if column not in actual]
        if absent:
            missing[table] = absent
    integrity = db.execute("PRAGMA integrity_check(1)").fetchone()
    # Only a boolean is emitted, never a failing row, its ID, or error details.
    foreign_keys = db.execute("PRAGMA foreign_key_check").fetchone()
    return {
        "legacy_marker_tables_present": [name for name in LEGACY_MARKERS if name in tables],
        "expected_legacy_shape": {"AspNetUsers", "Applications", "Requirements", "Shortlists"} <= tables,
        "migration_history_table_present": "__EFMigrationsHistory" in tables,
        "selected_current_indicators_missing": missing,
        "integrity_ok": bool(integrity and integrity[0] == "ok"),
        "foreign_key_violations_found": foreign_keys is not None,
        "limitations": "Selected names only; no compatibility, ownership, privacy or migration guarantee.",
    }


def restore_new(source: sqlite3.Connection, destination: Path) -> dict:
    # Exclusive creation refuses existing files, including source, symlinks and
    # prior failed outputs. On any subsequent failure, keep the file for review.
    # Use an owner-controlled directory without concurrent untrusted writers.
    require_e_drive(destination.parent.resolve(strict=True))
    with destination.open("xb"):
        pass
    with closing(sqlite3.connect(destination.resolve(strict=True).as_uri() + "?mode=rw", uri=True, timeout=5.0)) as target:
        source.backup(target)
    with closing(open_readonly(destination)) as restored:
        return inspect(restored)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Read-only schema preflight; optional restore to a new protected file. No migration.")
    parser.add_argument("--backup", required=True, type=Path, help="Owner-authorized local backup copy, not a live database")
    parser.add_argument("--restore-new", type=Path, help="Optional NEW protected local restore file; never overwrites")
    args = parser.parse_args(argv)
    try:
        with closing(open_readonly(args.backup)) as backup:
            backup_report = inspect(backup)
            if not backup_report["integrity_ok"] or backup_report["foreign_key_violations_found"]:
                print(json.dumps({"status": "backup_checks_failed", "backup": backup_report}, indent=2))
                return 2
            if not backup_report["expected_legacy_shape"]:
                print(json.dumps({"status": "unrecognized_backup", "backup": backup_report}, indent=2))
                return 2
            report = {"status": "inspected_not_migrated", "backup": backup_report}
            if args.restore_new is not None:
                report["restore"] = restore_new(backup, args.restore_new)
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

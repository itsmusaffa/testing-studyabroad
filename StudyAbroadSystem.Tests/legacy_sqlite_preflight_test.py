"""Synthetic-only tests for the local, non-migrating legacy backup preflight."""
import json
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import unittest

TOOL = Path(__file__).resolve().parent.parent / "tools" / "legacy_sqlite_preflight.py"
SECRET = "FICTIONAL-DO-NOT-PRINT"


class LegacyPreflightTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="fictional-legacy-")
        self.root = Path(self.temp.name)
        self.backup = self.root / "fictional-backup.db"
        with sqlite3.connect(self.backup) as db:
            db.executescript("""
                CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, PasswordHash TEXT);
                CREATE TABLE StudentProfiles (Id INTEGER PRIMARY KEY, UserId TEXT REFERENCES AspNetUsers(Id), FullName TEXT);
                CREATE TABLE Applications (Id INTEGER PRIMARY KEY, UserId TEXT REFERENCES AspNetUsers(Id));
                CREATE TABLE Requirements (Id INTEGER PRIMARY KEY);
                CREATE TABLE Shortlists (Id INTEGER PRIMARY KEY);
                CREATE TABLE EmailOtps (Id INTEGER PRIMARY KEY, OtpCode TEXT);
                CREATE TABLE MentorBookings (Id INTEGER PRIMARY KEY);
            """)
            db.execute("INSERT INTO AspNetUsers VALUES (?, ?)", ("fictional-user", SECRET))
            db.execute("INSERT INTO StudentProfiles VALUES (1, ?, ?)", ("fictional-user", SECRET))
            db.execute("INSERT INTO EmailOtps VALUES (1, ?)", (SECRET,))

    def tearDown(self):
        self.temp.cleanup()

    def run_tool(self, backup=None, restore=None, references=False):
        args = [sys.executable, str(TOOL), "--backup", str(backup or self.backup)]
        if restore is not None:
            args += ["--restore-new", str(restore)]
        if references:
            args += ["--legacy-reference-summary"]
        return subprocess.run(args, text=True, capture_output=True, timeout=20)

    def test_metadata_only_read_and_original_unchanged(self):
        before = self.backup.read_bytes()
        result = self.run_tool()
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertNotIn(SECRET, result.stdout + result.stderr)
        self.assertNotIn(str(self.root), result.stdout + result.stderr)
        report = json.loads(result.stdout)
        self.assertEqual(report["status"], "inspected_not_migrated")
        self.assertNotIn("legacy_reference_anomaly_counts", report["backup"])
        self.assertTrue(report["backup"]["integrity_ok"])
        self.assertFalse(report["backup"]["foreign_key_violations_found"])
        self.assertEqual(len(report["backup"]["legacy_marker_tables_present"]), 5)
        self.assertIn("ProfileKey", report["backup"]["selected_current_indicators_missing"]["StudentProfiles"])
        self.assertEqual(self.backup.read_bytes(), before)

    def test_optional_reference_summary_counts_only_with_missing_columns_as_null(self):
        result = self.run_tool(references=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertNotIn(SECRET, result.stdout + result.stderr)
        counts = json.loads(result.stdout)["backup"]["legacy_reference_anomaly_counts"]
        self.assertEqual(counts["profiles_missing_user"], 0)
        self.assertIsNone(counts["applications_missing_requirement"])
        self.assertIsNone(counts["requirements_missing_program"])

    def test_reference_summary_finds_unenforced_synthetic_relationships(self):
        path = self.root / "undeclared-fks.db"
        with sqlite3.connect(path) as db:
            db.executescript("""
                CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY);
                CREATE TABLE StudentProfiles (UserId TEXT);
                CREATE TABLE Applications (UserId TEXT, RequirementId INTEGER);
                CREATE TABLE Requirements (Id INTEGER PRIMARY KEY, UniversityId INTEGER, ProgramId INTEGER);
                CREATE TABLE Shortlists (UserId TEXT, RequirementId INTEGER);
                CREATE TABLE Universities (Id INTEGER PRIMARY KEY);
                CREATE TABLE Programs (Id INTEGER PRIMARY KEY);
                INSERT INTO AspNetUsers VALUES ('fictional-user');
                INSERT INTO StudentProfiles VALUES ('fictional-user'), ('fictional-user');
                INSERT INTO Universities VALUES (1);
                INSERT INTO Programs VALUES (1);
                INSERT INTO Requirements VALUES (1, 1, 1), (2, 999, 999);
                INSERT INTO Applications VALUES ('fictional-user', 1);
                INSERT INTO Shortlists VALUES ('fictional-user', 1), ('fictional-user', 1);
            """)
            db.execute("INSERT INTO StudentProfiles VALUES (?)", (SECRET,))
            db.execute("INSERT INTO Applications VALUES (?, 999)", (SECRET,))
            db.execute("INSERT INTO Shortlists VALUES (?, 999)", (SECRET,))
        restore = self.root / "reference-restore.db"
        result = self.run_tool(backup=path, restore=restore, references=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertNotIn(SECRET, result.stdout + result.stderr)
        report = json.loads(result.stdout)
        self.assertEqual(report["backup"], report["restore"])
        self.assertTrue(all(value == 1 for value in report["backup"]["legacy_reference_anomaly_counts"].values()))

    def test_restore_creates_distinct_copy_without_printing_rows(self):
        before = self.backup.read_bytes()
        restore = self.root / "fictional-restore.db"
        result = self.run_tool(restore=restore)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertNotIn(SECRET, result.stdout + result.stderr)
        report = json.loads(result.stdout)
        self.assertTrue(report["restore"]["integrity_ok"])
        self.assertEqual(report["backup"], report["restore"])
        with sqlite3.connect(restore) as db:
            self.assertEqual(db.execute("SELECT PasswordHash FROM AspNetUsers").fetchone()[0], SECRET)
        self.assertEqual(self.backup.read_bytes(), before)

    def test_synthetic_restore_includes_committed_wal_data(self):
        restore = self.root / "wal-restore.db"
        with sqlite3.connect(self.backup) as writer:
            self.assertEqual(writer.execute("PRAGMA journal_mode=WAL").fetchone()[0].lower(), "wal")
            writer.execute("PRAGMA wal_autocheckpoint=0")
            writer.execute("INSERT INTO EmailOtps VALUES (2, ?)", (SECRET,))
            writer.commit()
            result = self.run_tool(restore=restore)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertNotIn(SECRET, result.stdout + result.stderr)
            with sqlite3.connect(restore) as db:
                self.assertEqual(db.execute("SELECT COUNT(*) FROM EmailOtps").fetchone()[0], 2)

    def test_paths_with_spaces_and_percent_signs(self):
        named = self.root / "fictional 100% backup.db"
        with sqlite3.connect(self.backup) as src, sqlite3.connect(named) as dst:
            src.backup(dst)
        restore = self.root / "fictional 100% restore.db"
        result = self.run_tool(backup=named, restore=restore)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertTrue(json.loads(result.stdout)["restore"]["integrity_ok"])
        self.assertNotIn(str(self.root), result.stdout + result.stderr)

    def test_existing_destination_is_not_overwritten(self):
        target = self.root / "existing.db"
        target.write_bytes(b"fictional sentinel")
        result = self.run_tool(restore=target)
        self.assertEqual(result.returncode, 1)
        self.assertEqual(target.read_bytes(), b"fictional sentinel")
        self.assertNotIn(str(self.root), result.stderr)

    def test_source_cannot_be_restore_destination(self):
        before = self.backup.read_bytes()
        result = self.run_tool(restore=self.backup)
        self.assertEqual(result.returncode, 1)
        self.assertEqual(self.backup.read_bytes(), before)

    def test_foreign_key_violation_blocks_restore_without_disclosure(self):
        with sqlite3.connect(self.backup) as db:
            db.execute("INSERT INTO Applications VALUES (1, ?)", (SECRET,))
        restore = self.root / "must-not-be-created.db"
        result = self.run_tool(restore=restore, references=True)
        self.assertEqual(result.returncode, 2)
        self.assertFalse(restore.exists())
        report = json.loads(result.stdout)
        self.assertTrue(report["backup"]["foreign_key_violations_found"])
        self.assertNotIn("legacy_reference_anomaly_counts", report["backup"])
        self.assertNotIn(SECRET, result.stdout + result.stderr)

    def test_missing_backup_never_created(self):
        missing = self.root / "missing.db"
        result = self.run_tool(backup=missing)
        self.assertEqual(result.returncode, 1)
        self.assertFalse(missing.exists())
        self.assertNotIn(str(self.root), result.stderr)

    def test_unrelated_sqlite_database_is_not_restored(self):
        unrelated = self.root / "unrelated.db"
        with sqlite3.connect(unrelated) as db:
            db.execute("CREATE TABLE private_data (value TEXT)")
            db.execute("INSERT INTO private_data VALUES (?)", (SECRET,))
        restore = self.root / "must-not-be-created.db"
        result = self.run_tool(backup=unrelated, restore=restore)
        self.assertEqual(result.returncode, 2)
        self.assertEqual(json.loads(result.stdout)["status"], "unrecognized_backup")
        self.assertFalse(restore.exists())
        self.assertNotIn(SECRET, result.stdout + result.stderr)

    def test_invalid_database_fails_without_creating_restore(self):
        invalid = self.root / "invalid.db"
        invalid.write_bytes(b"not a sqlite database")
        restore = self.root / "restore.db"
        result = self.run_tool(backup=invalid, restore=restore)
        self.assertEqual(result.returncode, 1)
        self.assertFalse(restore.exists())
        self.assertEqual(invalid.read_bytes(), b"not a sqlite database")


if __name__ == "__main__":
    unittest.main()

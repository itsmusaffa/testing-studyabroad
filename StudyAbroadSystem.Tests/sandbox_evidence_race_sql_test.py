"""Isolated synthetic SQLite evidence INSERT races; no EF, provider or app requests."""
from pathlib import Path
import re
import sqlite3
import tempfile
import threading

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Services/SandboxEvidenceRecorder.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, "evidence SQL not found"
names = {"validationId": "validation", "now": "now", "intent.Id": "intent", "transactionId": "transaction",
         "intent.BookingId": "booking", "intent.SnapshotId": "snapshot", "intent.AmountPaisa": "amount",
         "intent.BookingVersion": "version", "intent.SnapshotKey": "snapshot_key", "intent.StudentUserId": "student",
         "intent.TutorRateDecisionId": "rate_id", "intent.StartUnixSeconds": "start", "intent.DurationMinutes": "duration",
         "intent.HourlyRateBdt": "hourly_rate"}
assert set(re.findall(r"\{([^{}]+)\}", match.group(1))) == set(names)
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + names[m.group(1)], match.group(1))

schema = """
CREATE TABLE SandboxPriceSnapshots (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER NOT NULL, AmountPaisa INTEGER NOT NULL, BookingVersion INTEGER NOT NULL, SnapshotKey TEXT NOT NULL, StudentUserId TEXT NOT NULL, TutorRateDecisionId INTEGER NOT NULL, StartUnixSeconds INTEGER NOT NULL, DurationMinutes INTEGER NOT NULL, HourlyRateBdt INTEGER NOT NULL);
CREATE TABLE SandboxPaymentIntents (Id INTEGER PRIMARY KEY, TransactionId TEXT NOT NULL UNIQUE, BookingRequestId INTEGER NOT NULL, SandboxPriceSnapshotId INTEGER NOT NULL REFERENCES SandboxPriceSnapshots(Id));
CREATE TABLE SandboxValidationEvidence (Id INTEGER PRIMARY KEY, SandboxPaymentIntentId INTEGER NOT NULL UNIQUE REFERENCES SandboxPaymentIntents(Id), ValidationId TEXT NOT NULL UNIQUE, RecordedAtUtc TEXT NOT NULL);
INSERT INTO SandboxPriceSnapshots VALUES (1, 10, 25000, 1, 'key-a', 'student-a', 3, 2000, 30, 500), (2, 20, 25000, 1, 'key-b', 'student-b', 4, 3000, 30, 500);
INSERT INTO SandboxPaymentIntents VALUES (1, 'TXN-A', 10, 1), (2, 'TXN-B', 20, 2);
"""
a = dict(validation="VAL-A", now="synthetic", intent=1, transaction="TXN-A", booking=10, snapshot=1,
         amount=25000, version=1, snapshot_key="key-a", student="student-a", rate_id=3, start=2000, duration=30, hourly_rate=500)
b = dict(validation="VAL-A", now="synthetic", intent=2, transaction="TXN-B", booking=20, snapshot=2,
         amount=25000, version=1, snapshot_key="key-b", student="student-b", rate_id=4, start=3000, duration=30, hourly_rate=500)

with tempfile.TemporaryDirectory(prefix="fictional-evidence-test-") as temporary:
    path = str(Path(temporary) / "synthetic.db")
    for journal in ("DELETE", "WAL"):
        for other, expected in ((a, [0, 1]), ({**a, "validation": "VAL-B"}, [0, 1]),
                                (b, [0, 1]), ({**b, "validation": "VAL-B"}, [1, 1])):
            for _ in range(5):
                with sqlite3.connect(path) as db:
                    db.executescript("DROP TABLE IF EXISTS SandboxValidationEvidence; DROP TABLE IF EXISTS SandboxPaymentIntents; DROP TABLE IF EXISTS SandboxPriceSnapshots;")
                    assert db.execute(f"PRAGMA journal_mode={journal}").fetchone()[0].upper() == journal
                    db.executescript(schema)
                barrier = threading.Barrier(2, timeout=10)
                outcomes, errors = [], []
                def worker(args):
                    try:
                        with sqlite3.connect(path, timeout=10) as db:
                            db.execute("PRAGMA foreign_keys=ON")
                            barrier.wait()
                            outcomes.append(db.execute(sql, args).rowcount)
                    except Exception as error:
                        errors.append(error)
                threads = [threading.Thread(target=worker, args=(args,)) for args in (a, other)]
                for thread in threads: thread.start()
                for thread in threads: thread.join(timeout=15)
                assert not any(thread.is_alive() for thread in threads), "worker timed out"
                assert not errors, errors
                assert sorted(outcomes) == expected, outcomes
                with sqlite3.connect(path) as db:
                    rows = db.execute("SELECT SandboxPaymentIntentId, ValidationId FROM SandboxValidationEvidence").fetchall()
                    possible = {(a["intent"], a["validation"]), (other["intent"], other["validation"])}
                    assert len(rows) == sum(expected) and set(rows) <= possible
print("PASS: synthetic SQLite evidence INSERT races (not EF, HTTP, provider, replay results or durability)")

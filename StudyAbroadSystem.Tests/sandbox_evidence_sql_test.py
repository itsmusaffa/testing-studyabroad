"""Exercise evidence INSERT against synthetic in-memory SQLite; no provider or EF."""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Services/SandboxEvidenceRecorder.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, "evidence SQL not found"
sql = match.group(1)
names = {"validationId": "validation", "now": "now", "intent.Id": "intent", "transactionId": "transaction",
         "intent.BookingId": "booking", "intent.SnapshotId": "snapshot", "intent.AmountPaisa": "amount",
         "intent.BookingVersion": "version", "intent.SnapshotKey": "snapshot_key", "intent.StudentUserId": "student",
         "intent.TutorRateDecisionId": "rate_id", "intent.StartUnixSeconds": "start", "intent.DurationMinutes": "duration",
         "intent.HourlyRateBdt": "hourly_rate"}
assert set(re.findall(r"\{([^{}]+)\}", sql)) == set(names), "unexpected SQL placeholders"
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + names[m.group(1)], sql)
with sqlite3.connect(":memory:") as db:
    db.executescript("""
    PRAGMA foreign_keys=ON;
    CREATE TABLE SandboxPriceSnapshots (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER NOT NULL, AmountPaisa INTEGER NOT NULL, BookingVersion INTEGER NOT NULL, SnapshotKey TEXT NOT NULL, StudentUserId TEXT NOT NULL, TutorRateDecisionId INTEGER NOT NULL, StartUnixSeconds INTEGER NOT NULL, DurationMinutes INTEGER NOT NULL, HourlyRateBdt INTEGER NOT NULL);
    CREATE TABLE SandboxPaymentIntents (Id INTEGER PRIMARY KEY, TransactionId TEXT NOT NULL UNIQUE, BookingRequestId INTEGER NOT NULL, SandboxPriceSnapshotId INTEGER NOT NULL REFERENCES SandboxPriceSnapshots(Id));
    CREATE TABLE SandboxValidationEvidence (Id INTEGER PRIMARY KEY, SandboxPaymentIntentId INTEGER NOT NULL UNIQUE REFERENCES SandboxPaymentIntents(Id), ValidationId TEXT NOT NULL UNIQUE, RecordedAtUtc TEXT NOT NULL);
    INSERT INTO SandboxPriceSnapshots VALUES (1, 10, 25000, 1, 'fictional-key', 'fictional-student', 3, 2000, 30, 500), (2, 20, 25000, 1, 'other-key', 'other-student', 3, 2000, 30, 500);
    INSERT INTO SandboxPaymentIntents VALUES (1, 'FICTIONAL-TXN', 10, 1);
    INSERT INTO SandboxPaymentIntents VALUES (2, 'OTHER-TXN', 20, 2);
    """)
    args = dict(validation="FICTIONAL-VAL", now="fictional timestamp", intent=1, transaction="FICTIONAL-TXN", booking=10,
                snapshot=1, amount=25000, version=1, snapshot_key='fictional-key', student='fictional-student', rate_id=3,
                start=2000, duration=30, hourly_rate=500)
    assert db.execute(sql, {**args, "transaction": "OTHER-TXN"}).rowcount == 0
    changes = [('AmountPaisa', 25100), ('BookingRequestId', 11), ('BookingVersion', 2), ('SnapshotKey', 'changed-key'),
               ('StudentUserId', 'other-student'), ('TutorRateDecisionId', 4), ('StartUnixSeconds', 2001),
               ('DurationMinutes', 31), ('HourlyRateBdt', 501)]
    for column, value in changes:
        db.execute('SAVEPOINT changed_snapshot')
        db.execute(f'UPDATE SandboxPriceSnapshots SET {column}=? WHERE Id=1', (value,))
        assert db.execute(sql, args).rowcount == 0, f'{column} change was not rejected'
        db.execute('ROLLBACK TO changed_snapshot')
        db.execute('RELEASE changed_snapshot')
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, args).rowcount == 0
    assert db.execute(sql, {**args, "validation": "OTHER-VAL"}).rowcount == 0
    assert db.execute(sql, {**args, "intent": 2, "transaction": "OTHER-TXN", "booking": 20, "snapshot": 2, "snapshot_key": "other-key", "student": "other-student"}).rowcount == 0
    assert db.execute("SELECT SandboxPaymentIntentId, ValidationId FROM SandboxValidationEvidence").fetchall() == [(1, "FICTIONAL-VAL")]
print("PASS: synthetic in-memory evidence INSERT SQL (not provider validation or concurrency)")

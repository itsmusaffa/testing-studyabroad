"""Exercise only the evidence INSERT with synthetic in-memory SQLite (no provider)."""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Services/SandboxEvidenceRecorder.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, "evidence SQL not found"
sql = match.group(1)
names = {"validationId": "validation", "now": "now", "intent.Id": "intent", "transactionId": "transaction", "intent.BookingId": "booking", "intent.SnapshotId": "snapshot", "intent.AmountPaisa": "amount", "intent.BookingVersion": "version"}
assert set(re.findall(r"\{([^{}]+)\}", sql)) == set(names), "unexpected SQL placeholders"
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + names[m.group(1)], sql)
with sqlite3.connect(":memory:") as db:
    db.executescript("""
    PRAGMA foreign_keys=ON;
    CREATE TABLE SandboxPriceSnapshots (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER NOT NULL, AmountPaisa INTEGER NOT NULL, BookingVersion INTEGER NOT NULL);
    CREATE TABLE SandboxPaymentIntents (Id INTEGER PRIMARY KEY, TransactionId TEXT NOT NULL UNIQUE, BookingRequestId INTEGER NOT NULL, SandboxPriceSnapshotId INTEGER NOT NULL REFERENCES SandboxPriceSnapshots(Id));
    CREATE TABLE SandboxValidationEvidence (Id INTEGER PRIMARY KEY, SandboxPaymentIntentId INTEGER NOT NULL UNIQUE REFERENCES SandboxPaymentIntents(Id), ValidationId TEXT NOT NULL UNIQUE, RecordedAtUtc TEXT NOT NULL);
    INSERT INTO SandboxPriceSnapshots VALUES (1, 10, 25000, 1), (2, 20, 25000, 1);
    INSERT INTO SandboxPaymentIntents VALUES (1, 'FICTIONAL-TXN', 10, 1);
    INSERT INTO SandboxPaymentIntents VALUES (2, 'OTHER-TXN', 20, 2);
    """)
    args = dict(validation="FICTIONAL-VAL", now="fictional timestamp", intent=1, transaction="FICTIONAL-TXN", booking=10, snapshot=1, amount=25000, version=1)
    assert db.execute(sql, {**args, "transaction": "OTHER-TXN"}).rowcount == 0
    db.execute('UPDATE SandboxPriceSnapshots SET AmountPaisa=25100 WHERE Id=1')
    assert db.execute(sql, args).rowcount == 0
    db.execute('UPDATE SandboxPriceSnapshots SET AmountPaisa=25000, BookingRequestId=11 WHERE Id=1')
    assert db.execute(sql, args).rowcount == 0
    db.execute('UPDATE SandboxPriceSnapshots SET BookingRequestId=10, BookingVersion=2 WHERE Id=1')
    assert db.execute(sql, args).rowcount == 0
    db.execute('UPDATE SandboxPriceSnapshots SET BookingVersion=1 WHERE Id=1')
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, args).rowcount == 0
    assert db.execute(sql, {**args, "validation": "OTHER-VAL"}).rowcount == 0
    assert db.execute(sql, {**args, "intent": 2, "transaction": "OTHER-TXN", "booking": 20, "snapshot": 2}).rowcount == 0
    assert db.execute("SELECT SandboxPaymentIntentId, ValidationId FROM SandboxValidationEvidence").fetchall() == [(1, "FICTIONAL-VAL")]
print("PASS: synthetic in-memory evidence INSERT SQL (not provider validation or concurrency)")

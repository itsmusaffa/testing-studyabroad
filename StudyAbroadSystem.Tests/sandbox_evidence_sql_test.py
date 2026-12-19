"""Exercise only the evidence INSERT with synthetic in-memory SQLite (no provider)."""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Services/SandboxEvidenceRecorder.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, "evidence SQL not found"
sql = match.group(1)
names = {"validationId": "validation", "now": "now", "intent.Id": "intent", "transactionId": "transaction"}
assert set(re.findall(r"\{([^{}]+)\}", sql)) == set(names), "unexpected SQL placeholders"
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + names[m.group(1)], sql)
with sqlite3.connect(":memory:") as db:
    db.executescript("""
    PRAGMA foreign_keys=ON;
    CREATE TABLE SandboxPaymentIntents (Id INTEGER PRIMARY KEY, TransactionId TEXT NOT NULL UNIQUE);
    CREATE TABLE SandboxValidationEvidence (Id INTEGER PRIMARY KEY, SandboxPaymentIntentId INTEGER NOT NULL UNIQUE REFERENCES SandboxPaymentIntents(Id), ValidationId TEXT NOT NULL UNIQUE, RecordedAtUtc TEXT NOT NULL);
    INSERT INTO SandboxPaymentIntents VALUES (1, 'FICTIONAL-TXN');
    INSERT INTO SandboxPaymentIntents VALUES (2, 'OTHER-TXN');
    """)
    args = dict(validation="FICTIONAL-VAL", now="fictional timestamp", intent=1, transaction="FICTIONAL-TXN")
    assert db.execute(sql, {**args, "transaction": "OTHER-TXN"}).rowcount == 0
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, args).rowcount == 0
    assert db.execute(sql, {**args, "validation": "OTHER-VAL"}).rowcount == 0
    assert db.execute(sql, {**args, "intent": 2, "transaction": "OTHER-TXN"}).rowcount == 0
    assert db.execute("SELECT SandboxPaymentIntentId, ValidationId FROM SandboxValidationEvidence").fetchall() == [(1, "FICTIONAL-VAL")]
print("PASS: synthetic in-memory evidence INSERT SQL (not provider validation or concurrency)")

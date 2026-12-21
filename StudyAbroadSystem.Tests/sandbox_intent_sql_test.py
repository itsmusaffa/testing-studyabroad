"""Run the actual intent INSERT against synthetic in-memory SQLite, not EF or a real database."""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Services/SandboxPaymentIntentService.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, "intent SQL not found"
sql = match.group(1)
parameters = {"transactionId": "transaction", "now": "created", "snapshotKey": "snapshot",
              "ownerId": "owner", "(int)BookingStatus.Accepted": "accepted", "nowSeconds": "now",
              "AppRoles.Tutor": "tutor_role", "AppRoles.Student": "student_role"}
assert set(re.findall(r"\{([^{}]+)\}", sql)) == set(parameters), "unexpected SQL placeholders"
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + parameters[m.group(1)], sql)
lookup_match = re.search(r'FromSqlInterpolated\(\$@"(.*?)"\)', source, re.S)
assert lookup_match, "intent lookup SQL not found"
lookup = lookup_match.group(1)
lookup_parameters = {"snapshotKey": "snapshot", "ownerId": "owner", "(int)BookingStatus.Accepted": "accepted",
                     "lookupSeconds": "now", "AppRoles.Tutor": "tutor_role", "AppRoles.Student": "student_role"}
assert set(re.findall(r"\{([^{}]+)\}", lookup)) == set(lookup_parameters), "unexpected lookup placeholders"
lookup = re.sub(r"\{([^{}]+)\}", lambda m: ":" + lookup_parameters[m.group(1)], lookup)

with sqlite3.connect(":memory:") as db:
    db.executescript("""
    CREATE TABLE BookingRequests (Id INTEGER PRIMARY KEY, StudentUserId TEXT, TutorUserId TEXT, Status INTEGER, StartUnixSeconds INTEGER, DurationMinutes INTEGER, ConversationVersion INTEGER);
    CREATE TABLE TutorRateDecisions (Id INTEGER PRIMARY KEY, TutorUserId TEXT, HourlyRateBdt INTEGER);
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT);
    CREATE TABLE AspNetUserRoles (UserId TEXT, RoleId TEXT);
    CREATE TABLE SandboxPriceSnapshots (Id INTEGER PRIMARY KEY, SnapshotKey TEXT UNIQUE, BookingRequestId INTEGER, BookingVersion INTEGER, StudentUserId TEXT, TutorRateDecisionId INTEGER, StartUnixSeconds INTEGER, DurationMinutes INTEGER, HourlyRateBdt INTEGER, AmountPaisa INTEGER);
    CREATE TABLE SandboxPaymentIntents (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER UNIQUE, SandboxPriceSnapshotId INTEGER, TransactionId TEXT UNIQUE, CreatedAtUtc TEXT);
    INSERT INTO AspNetUsers VALUES ('fictional-tutor', 1), ('fictional-student', 1);
    INSERT INTO AspNetRoles VALUES ('fictional-role', 'Tutor'), ('student-role', 'Student');
    INSERT INTO AspNetUserRoles VALUES ('fictional-tutor', 'fictional-role'), ('fictional-student', 'student-role');
    INSERT INTO BookingRequests VALUES (1, 'fictional-student', 'fictional-tutor', 2, 2000, 30, 1);
    INSERT INTO TutorRateDecisions VALUES (1, 'fictional-tutor', 500);
    INSERT INTO SandboxPriceSnapshots VALUES (1, 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa', 1, 1, 'fictional-student', 1, 2000, 30, 500, 25000);
    INSERT INTO SandboxPriceSnapshots VALUES (2, 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb', 1, 1, 'fictional-student', 1, 2000, 30, 500, 25000);
    """)
    args = dict(transaction="fictional-transaction-1", created="fictional timestamp", snapshot="a" * 32,
                owner="fictional-student", accepted=2, now=1000, tutor_role="Tutor", student_role="Student")
    assert db.execute(sql, {**args, "owner": "fictional-other"}).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 0 WHERE Id = 'fictional-student'")
    assert db.execute(sql, args).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Id = 'fictional-student'")
    db.execute("DELETE FROM AspNetUserRoles WHERE UserId = 'fictional-student'")
    assert db.execute(sql, args).rowcount == 0
    db.execute("INSERT INTO AspNetUserRoles VALUES ('fictional-student', 'student-role')")
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, {**args, "transaction": "fictional-transaction-2"}).rowcount == 0
    assert db.execute(sql, {**args, "transaction": "fictional-transaction-3", "snapshot": "b" * 32}).rowcount == 0
    assert db.execute("SELECT BookingRequestId, SandboxPriceSnapshotId, TransactionId FROM SandboxPaymentIntents").fetchall() == [(1, 1, "fictional-transaction-1")]
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 0 WHERE Id = 'fictional-student'")
    assert not db.execute(lookup, args).fetchall()
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Id = 'fictional-student'")
    db.execute("DELETE FROM AspNetUserRoles WHERE UserId = 'fictional-student'")
    assert not db.execute(lookup, args).fetchall()
    db.execute("INSERT INTO AspNetUserRoles VALUES ('fictional-student', 'student-role')")
    assert len(db.execute(lookup, args).fetchall()) == 1
    assert not db.execute(lookup, {**args, "owner": "fictional-other"}).fetchall()
    assert not db.execute(lookup, {**args, "snapshot": "b" * 32}).fetchall()
    db.execute("UPDATE BookingRequests SET Status = 4 WHERE Id = 1")
    assert not db.execute(lookup, args).fetchall()
    db.execute("UPDATE BookingRequests SET Status = 2, DurationMinutes = 31 WHERE Id = 1")
    assert not db.execute(lookup, args).fetchall()
    db.execute("UPDATE BookingRequests SET DurationMinutes = 30 WHERE Id = 1")
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 0 WHERE Id = 'fictional-tutor'")
    assert not db.execute(lookup, args).fetchall()
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Id = 'fictional-tutor'")
    db.execute("DELETE FROM AspNetUserRoles WHERE UserId = 'fictional-tutor'")
    assert not db.execute(lookup, args).fetchall()
    db.execute("INSERT INTO AspNetUserRoles VALUES ('fictional-tutor', 'fictional-role')")
    assert not db.execute(lookup, {**args, "now": 2000}).fetchall()
    assert len(db.execute(lookup, args).fetchall()) == 1
    db.execute("UPDATE BookingRequests SET ConversationVersion=2 WHERE Id=1")
    assert not db.execute(lookup, args).fetchall()
    db.execute("UPDATE BookingRequests SET ConversationVersion=1 WHERE Id=1")
    # An insert for a different booking must also reject an old version before any intent exists.
    db.execute("SAVEPOINT stale_insert")
    db.execute("INSERT INTO BookingRequests VALUES (3, 'fictional-student', 'fictional-tutor', 2, 2000, 30, 2)")
    db.execute("INSERT INTO SandboxPriceSnapshots VALUES (4, ?, 3, 1, 'fictional-student', 1, 2000, 30, 500, 25000)", ("d" * 32,))
    assert db.execute(sql, {**args, "transaction": "fictional-transaction-5", "snapshot": "d" * 32}).rowcount == 0
    db.execute("UPDATE BookingRequests SET ConversationVersion=1 WHERE Id=3")
    assert db.execute(sql, {**args, "transaction": "fictional-transaction-5", "snapshot": "d" * 32}).rowcount == 1
    db.execute("ROLLBACK TO stale_insert")
    db.execute("RELEASE stale_insert")
    db.execute("INSERT INTO BookingRequests VALUES (2, 'fictional-student', 'fictional-tutor', 2, 2000, 30, 1)")
    db.execute("INSERT INTO SandboxPriceSnapshots VALUES (3, ?, 2, 1, 'fictional-student', 1, 2000, 30, 500, 25000)", ("c" * 32,))
    db.execute("INSERT INTO TutorRateDecisions VALUES (2, 'fictional-tutor', NULL)")
    assert not db.execute(lookup, args).fetchall()
    assert db.execute(sql, {**args, "transaction": "fictional-transaction-4", "snapshot": "c" * 32}).rowcount == 0
    assert db.execute("SELECT COUNT(*) FROM SandboxPaymentIntents").fetchone()[0] == 1
print("PASS: synthetic in-memory intent INSERT SQL (not EF, concurrency or payment)")

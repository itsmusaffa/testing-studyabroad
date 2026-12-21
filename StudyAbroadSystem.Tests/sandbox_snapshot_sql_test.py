"""Exercise the snapshot INSERT against disposable in-memory SQLite only.

This reads the SQL from the C# source, not an application database. It is not an EF,
HTTP, concurrency, migration, security or payment integration test.
"""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Services/SandboxPriceSnapshotService.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, "snapshot SQL not found"
sql = match.group(1)
parameters = {
    "key": "key", "now": "created", "bookingId": "booking", "ownerId": "owner",
    "(int)BookingStatus.Accepted": "accepted", "nowSeconds": "now",
    "expectedStartUnixSeconds": "expected_start", "expectedDurationMinutes": "expected_duration",
    "expectedRateDecisionId": "expected_rate", "expectedBookingVersion": "expected_version", "AppRoles.Tutor": "tutor_role", "AppRoles.Student": "student_role",
}
found = re.findall(r"\{([^{}]+)\}", sql)
assert set(found) == set(parameters), "unexpected interpolation placeholders"
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + parameters[m.group(1)], sql)

with sqlite3.connect(":memory:") as db:
    db.executescript("""
    CREATE TABLE BookingRequests (Id INTEGER PRIMARY KEY, StudentUserId TEXT NOT NULL, TutorUserId TEXT NOT NULL, Status INTEGER NOT NULL, StartUnixSeconds INTEGER NOT NULL, DurationMinutes INTEGER NOT NULL, ConversationVersion INTEGER NOT NULL);
    CREATE TABLE TutorRateDecisions (Id INTEGER PRIMARY KEY, TutorUserId TEXT NOT NULL, HourlyRateBdt INTEGER);
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL);
    CREATE TABLE AspNetUserRoles (UserId TEXT NOT NULL, RoleId TEXT NOT NULL);
    CREATE TABLE SandboxPriceSnapshots (Id INTEGER PRIMARY KEY, SnapshotKey TEXT NOT NULL UNIQUE, BookingRequestId INTEGER NOT NULL, BookingVersion INTEGER NOT NULL, StudentUserId TEXT NOT NULL, TutorRateDecisionId INTEGER NOT NULL, StartUnixSeconds INTEGER NOT NULL, DurationMinutes INTEGER NOT NULL, HourlyRateBdt INTEGER NOT NULL, AmountPaisa INTEGER NOT NULL, CreatedAtUtc TEXT NOT NULL);
    INSERT INTO AspNetUsers VALUES ('fictional-tutor', 1), ('fictional-student', 1);
    INSERT INTO AspNetRoles VALUES ('fictional-role', 'Tutor'), ('student-role', 'Student');
    INSERT INTO AspNetUserRoles VALUES ('fictional-tutor', 'fictional-role'), ('fictional-student', 'student-role');
    INSERT INTO BookingRequests VALUES (1, 'fictional-student', 'fictional-tutor', 2, 2000, 30, 1);
    INSERT INTO TutorRateDecisions VALUES (1, 'fictional-tutor', 500);
    """)
    args = dict(key="a" * 32, created="fictional timestamp", booking=1, owner="fictional-student",
                accepted=2, now=1000, expected_start=2000, expected_duration=30, expected_rate=1, expected_version=1, tutor_role="Tutor", student_role="Student")
    assert db.execute(sql, {**args, "owner": "fictional-other"}).rowcount == 0
    assert db.execute(sql, {**args, "expected_duration": 31}).rowcount == 0
    assert db.execute(sql, {**args, "expected_version": 2}).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 0 WHERE Id = 'fictional-student'")
    assert db.execute(sql, args).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Id = 'fictional-student'")
    db.execute("DELETE FROM AspNetUserRoles WHERE UserId = 'fictional-student'")
    assert db.execute(sql, args).rowcount == 0
    db.execute("INSERT INTO AspNetUserRoles VALUES ('fictional-student', 'student-role')")
    assert db.execute(sql, args).rowcount == 1
    snapshot = db.execute("SELECT StudentUserId, TutorRateDecisionId, HourlyRateBdt, AmountPaisa FROM SandboxPriceSnapshots").fetchone()
    assert snapshot == ("fictional-student", 1, 500, 25000)
    db.execute("INSERT INTO TutorRateDecisions VALUES (2, 'fictional-tutor', NULL)")
    assert db.execute(sql, {**args, "key": "b" * 32}).rowcount == 0
    db.execute("INSERT INTO TutorRateDecisions VALUES (3, 'fictional-tutor', 1)")
    assert db.execute(sql, {**args, "key": "c" * 32, "expected_rate": 3}).rowcount == 0
    db.execute("INSERT INTO TutorRateDecisions VALUES (4, 'fictional-tutor', 500)")
    db.execute("UPDATE BookingRequests SET Status = 4 WHERE Id = 1")
    assert db.execute(sql, {**args, "key": "d" * 32, "expected_rate": 4}).rowcount == 0
    assert db.execute("SELECT COUNT(*) FROM SandboxPriceSnapshots").fetchone()[0] == 1
print("PASS: synthetic in-memory snapshot INSERT SQL (not EF or HTTP)")

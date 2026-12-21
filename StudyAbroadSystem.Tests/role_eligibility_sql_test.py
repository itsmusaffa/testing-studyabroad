"""Test extracted request INSERTs on synthetic in-memory SQLite only, not EF or HTTP."""
from pathlib import Path
import re
import sqlite3

root = Path(__file__).resolve().parent.parent

def sql_from(name, mapping):
    source = (root / f"StudyAbroadSystem/Controllers/{name}Controller.cs").read_text(encoding="utf-8")
    table = 'BookingRequests' if name == 'Bookings' else 'ConnectRequests'
    match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(INSERT INTO \[' + table + r'\].*?)"\)', source, re.S)
    assert match, f"{name} request SQL not found"
    sql = match.group(1)
    assert set(re.findall(r"\{([^{}]+)\}", sql)) == set(mapping), "unexpected SQL placeholders"
    return re.sub(r"\{([^{}]+)\}", lambda m: ":" + mapping[m.group(1)], sql)

booking_sql = sql_from("Bookings", {"userId": "student", "start": "start", "input.DurationMinutes": "duration", "(int)BookingStatus.Pending": "pending", "now": "now", "input.TutorUserId": "target", "AppRoles.Tutor": "role", "AppRoles.Student": "student_role"})
alumni_sql = sql_from("Alumni", {"id": "student", "(int)ConnectStatus.Pending": "pending", "now": "now", "alumniUserId": "target", "AppRoles.Alumni": "role"})
with sqlite3.connect(":memory:") as db:
    db.executescript("""
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL);
    CREATE TABLE AspNetUserRoles (UserId TEXT NOT NULL, RoleId TEXT NOT NULL);
    CREATE TABLE TutorProfiles (UserId TEXT PRIMARY KEY, IsDiscoverable INTEGER NOT NULL);
    CREATE TABLE AlumniProfiles (UserId TEXT PRIMARY KEY, IsDiscoverable INTEGER NOT NULL);
    CREATE TABLE BookingRequests (Id INTEGER PRIMARY KEY, StudentUserId TEXT, TutorUserId TEXT, StartUnixSeconds INTEGER, DurationMinutes INTEGER, Status INTEGER, CreatedAtUtc TEXT, UpdatedAtUtc TEXT);
    CREATE TABLE ConnectRequests (Id INTEGER PRIMARY KEY, StudentUserId TEXT, AlumniUserId TEXT, Status INTEGER, CreatedAtUtc TEXT, UpdatedAtUtc TEXT);
    CREATE UNIQUE INDEX active_connection ON ConnectRequests(StudentUserId, AlumniUserId) WHERE Status IN (1,2);
    INSERT INTO AspNetUsers VALUES ('fictional-tutor', 1), ('fictional-alumni', 1), ('fictional-student', 1);
    INSERT INTO AspNetRoles VALUES ('tutor-role', 'Tutor'), ('alumni-role', 'Alumni'), ('student-role', 'Student');
    INSERT INTO TutorProfiles VALUES ('fictional-tutor', 1);
    INSERT INTO AlumniProfiles VALUES ('fictional-alumni', 1);
    """)
    booking = dict(student="fictional-student", start=2000, duration=60, pending=1, now="fictional time", target="fictional-tutor", role="Tutor", student_role="Student")
    alumni = dict(student="fictional-student", pending=1, now="fictional time", target="fictional-alumni", role="Alumni")
    assert db.execute(booking_sql, booking).rowcount == 0
    assert db.execute(alumni_sql, alumni).rowcount == 0
    db.execute("INSERT INTO AspNetUserRoles VALUES ('fictional-tutor','tutor-role'), ('fictional-alumni','alumni-role')")
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 0 WHERE Id = 'fictional-tutor'")
    assert db.execute(booking_sql, booking).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Id = 'fictional-tutor'")
    assert db.execute(booking_sql, booking).rowcount == 0
    db.execute("INSERT INTO AspNetUserRoles VALUES ('fictional-student','student-role')")
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 0 WHERE Id = 'fictional-student'")
    assert db.execute(booking_sql, booking).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Id = 'fictional-student'")
    assert db.execute(booking_sql, booking).rowcount == 1
    db.execute("DELETE FROM AspNetUserRoles WHERE UserId = 'fictional-student'")
    assert db.execute(booking_sql, booking).rowcount == 0
    assert db.execute(alumni_sql, alumni).rowcount == 1
    try:
        db.execute(alumni_sql, alumni)
    except sqlite3.IntegrityError:
        pass
    else:
        raise AssertionError("duplicate connection accepted")
    db.execute("DELETE FROM AspNetUserRoles")
    assert db.execute(booking_sql, booking).rowcount == 0
    assert db.execute(alumni_sql, alumni).rowcount == 0
    assert db.execute("SELECT COUNT(*) FROM BookingRequests").fetchone()[0] == 1
    assert db.execute("SELECT COUNT(*) FROM ConnectRequests").fetchone()[0] == 1
print("PASS: synthetic in-memory booking and alumni eligibility INSERTs (not EF, HTTP or concurrency)")

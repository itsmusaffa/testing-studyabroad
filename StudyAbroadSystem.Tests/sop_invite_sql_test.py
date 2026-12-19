"""Check the actual SOP invitation INSERT on an isolated synthetic in-memory SQLite schema."""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / "StudyAbroadSystem/Controllers/SopReviewsController.cs").read_text(encoding="utf-8")
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)"\)', source, re.S)
assert match, "SOP invitation SQL not found"
sql = match.group(1)
names = {"tutorUserId": "tutor", "(int)SopReviewStatus.Pending": "pending", "now": "now", "draftId": "draft", "userId": "owner", "AppRoles.Tutor": "role"}
assert set(re.findall(r"\{([^{}]+)\}", sql)) == set(names), "unexpected SQL placeholders"
sql = re.sub(r"\{([^{}]+)\}", lambda m: ":" + names[m.group(1)], sql)
with sqlite3.connect(":memory:") as db:
    db.executescript("""
    PRAGMA foreign_keys=ON;
    CREATE TABLE SopDrafts (Id INTEGER PRIMARY KEY, UserId TEXT NOT NULL);
    CREATE TABLE TutorProfiles (UserId TEXT PRIMARY KEY, IsDiscoverable INTEGER NOT NULL);
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL);
    CREATE TABLE AspNetUserRoles (UserId TEXT, RoleId TEXT);
    CREATE TABLE SopReviewRequests (Id INTEGER PRIMARY KEY, SopDraftId INTEGER NOT NULL REFERENCES SopDrafts(Id) ON DELETE CASCADE, TutorUserId TEXT NOT NULL REFERENCES TutorProfiles(UserId), Status INTEGER NOT NULL, CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL);
    CREATE UNIQUE INDEX active_review ON SopReviewRequests (SopDraftId, TutorUserId) WHERE Status IN (1,2);
    INSERT INTO SopDrafts VALUES (1, 'fictional-owner');
    INSERT INTO TutorProfiles VALUES ('fictional-tutor', 1);
    INSERT INTO AspNetUsers VALUES ('fictional-tutor', 1);
    INSERT INTO AspNetRoles VALUES ('role-id', 'Tutor');
    INSERT INTO AspNetUserRoles VALUES ('fictional-tutor', 'role-id');
    """)
    values = dict(tutor="fictional-tutor", pending=1, now="fictional timestamp", draft=1, owner="fictional-owner", role="Tutor")
    assert db.execute(sql, {**values, "owner": "fictional-other"}).rowcount == 0
    db.execute("UPDATE TutorProfiles SET IsDiscoverable = 0")
    assert db.execute(sql, values).rowcount == 0
    db.execute("UPDATE TutorProfiles SET IsDiscoverable = 1")
    assert db.execute(sql, values).rowcount == 1
    try:
        db.execute(sql, values)
    except sqlite3.IntegrityError:
        pass
    else:
        raise AssertionError("duplicate active invitation was accepted")
    db.execute("DELETE FROM SopDrafts WHERE Id = 1")
    assert db.execute(sql, values).rowcount == 0
    assert db.execute("SELECT COUNT(*) FROM SopReviewRequests").fetchone()[0] == 0
print("PASS: synthetic in-memory SOP invitation INSERT SQL (not EF, HTTP or concurrency)")

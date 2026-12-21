"""Synthetic in-memory dispatch-claim SQL only; no EF, provider or concurrency test."""
from pathlib import Path
import re
import sqlite3

source = (Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Services/SandboxDispatchClaimService.cs').read_text(encoding='utf-8')
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(.*?)", cancellationToken\)', source, re.S)
assert match, 'claim SQL not found'
params = {'now': 'claimed', 'intentId': 'intent', 'ownerId': 'owner', '(int)BookingStatus.Accepted': 'accepted',
          'nowSeconds': 'now', 'AppRoles.Tutor': 'tutor_role', 'AppRoles.Student': 'student_role'}
sql = match.group(1)
assert set(re.findall(r'\{([^{}]+)\}', sql)) == set(params)
sql = re.sub(r'\{([^{}]+)\}', lambda m: ':' + params[m.group(1)], sql)
with sqlite3.connect(':memory:') as db:
    db.executescript('''
    CREATE TABLE BookingRequests (Id INTEGER PRIMARY KEY, StudentUserId TEXT, TutorUserId TEXT, Status INTEGER, StartUnixSeconds INTEGER, DurationMinutes INTEGER, ConversationVersion INTEGER);
    CREATE TABLE TutorRateDecisions (Id INTEGER PRIMARY KEY, TutorUserId TEXT, HourlyRateBdt INTEGER);
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT);
    CREATE TABLE AspNetUserRoles (UserId TEXT, RoleId TEXT);
    CREATE TABLE SandboxPriceSnapshots (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER, StudentUserId TEXT, TutorRateDecisionId INTEGER, StartUnixSeconds INTEGER, DurationMinutes INTEGER, BookingVersion INTEGER, HourlyRateBdt INTEGER, AmountPaisa INTEGER);
    CREATE TABLE SandboxPaymentIntents (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER, SandboxPriceSnapshotId INTEGER, DispatchClaimedAtUtc TEXT);
    INSERT INTO AspNetUsers VALUES ('student', 1), ('tutor', 1);
    INSERT INTO AspNetRoles VALUES ('s', 'Student'), ('t', 'Tutor');
    INSERT INTO AspNetUserRoles VALUES ('student', 's'), ('tutor', 't');
    INSERT INTO BookingRequests VALUES (1, 'student', 'tutor', 2, 2000, 30, 1);
    INSERT INTO TutorRateDecisions VALUES (1, 'tutor', 500);
    INSERT INTO SandboxPriceSnapshots VALUES (1, 1, 'student', 1, 2000, 30, 1, 500, 25000);
    INSERT INTO SandboxPaymentIntents VALUES (1, 1, 1, NULL);
    ''')
    args = dict(claimed='synthetic timestamp', intent=1, owner='student', accepted=2, now=1000, tutor_role='Tutor', student_role='Student')
    assert db.execute(sql, {**args, 'owner': 'other'}).rowcount == 0
    assert db.execute(sql, {**args, 'intent': 2}).rowcount == 0
    assert db.execute(sql, {**args, 'now': 2000}).rowcount == 0
    for change, values in [
        ('UPDATE BookingRequests SET Status=?', (4,)),
        ('UPDATE BookingRequests SET StartUnixSeconds=?', (2001,)),
        ('UPDATE BookingRequests SET DurationMinutes=?', (31,)),
        ('UPDATE BookingRequests SET ConversationVersion=?', (2,)),
        ('UPDATE SandboxPriceSnapshots SET AmountPaisa=?', (25001,)),
        ('UPDATE SandboxPriceSnapshots SET HourlyRateBdt=?', (501,)),
        ('UPDATE SandboxPaymentIntents SET BookingRequestId=?', (99,)),
        ('UPDATE AspNetUsers SET EmailConfirmed=0 WHERE Id=?', ('student',)),
        ('UPDATE AspNetUsers SET EmailConfirmed=0 WHERE Id=?', ('tutor',)),
        ('DELETE FROM AspNetUserRoles WHERE UserId=?', ('student',)),
        ('DELETE FROM AspNetUserRoles WHERE UserId=?', ('tutor',)),
        ('INSERT INTO TutorRateDecisions VALUES (2, ?, NULL)', ('tutor',)),
    ]:
        db.execute('SAVEPOINT changed')
        db.execute(change, values)
        assert db.execute(sql, args).rowcount == 0, change
        db.execute('ROLLBACK TO changed')
        db.execute('RELEASE changed')
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, args).rowcount == 0
    assert db.execute('SELECT DispatchClaimedAtUtc FROM SandboxPaymentIntents').fetchone()[0] == 'synthetic timestamp'
print('PASS: synthetic in-memory sandbox dispatch claim SQL (not EF, provider or concurrency)')

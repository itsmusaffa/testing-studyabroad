"""Synthetic dispatch-claim SQL; no EF, HTTP or provider behavior is tested."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from tempfile import TemporaryDirectory
import re
import sqlite3
import threading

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
    # Copy only this fixture into a newly-created local temporary directory; never
    # connect to or delete an existing database. Keep it beside this test rather
    # than deliberately using a system temp path on another drive.
    db.execute('UPDATE SandboxPaymentIntents SET DispatchClaimedAtUtc=NULL')
    db.commit()
    with TemporaryDirectory(prefix='.sandbox-claim-test-', dir=Path(__file__).resolve().parent) as directory:
        path = str(Path(directory) / 'synthetic.db')
        with sqlite3.connect(path) as fixture:
            db.backup(fixture)
        for mode in ('DELETE', 'WAL'):
            with sqlite3.connect(path) as setup:
                assert setup.execute('PRAGMA journal_mode=' + mode).fetchone()[0].upper() == mode
                setup.execute('UPDATE BookingRequests SET Status=2')
            # An uncommitted update is not the same as a persisted claim.
            with sqlite3.connect(path) as setup:
                setup.execute('UPDATE SandboxPaymentIntents SET DispatchClaimedAtUtc=NULL')
            with sqlite3.connect(path) as pending:
                pending.execute('BEGIN IMMEDIATE')
                assert pending.execute(sql, args).rowcount == 1
                try:
                    pending.execute('BEGIN IMMEDIATE')
                except sqlite3.OperationalError:
                    pass
                else:
                    raise AssertionError('SQLite unexpectedly allowed a nested BEGIN')
                with sqlite3.connect(path) as other:
                    assert other.execute('SELECT DispatchClaimedAtUtc FROM SandboxPaymentIntents').fetchone()[0] is None
                pending.rollback()
            with sqlite3.connect(path) as check:
                assert check.execute('SELECT DispatchClaimedAtUtc FROM SandboxPaymentIntents').fetchone()[0] is None
            for _ in range(5):
                with sqlite3.connect(path) as setup:
                    # Reset only the disposable synthetic fixture, not application state.
                    setup.execute('UPDATE SandboxPaymentIntents SET DispatchClaimedAtUtc=NULL')
                barrier = threading.Barrier(2, timeout=10)
                def claim(label):
                    with sqlite3.connect(path, timeout=10) as connection:
                        barrier.wait()
                        count = connection.execute(sql, {**args, 'claimed': label}).rowcount
                        connection.commit()
                        return count
                with ThreadPoolExecutor(max_workers=2) as pool:
                    futures = [pool.submit(claim, 'worker-1'), pool.submit(claim, 'worker-2')]
                    results = [future.result(timeout=20) for future in futures]
                assert sorted(results) == [0, 1], (mode, results)
                with sqlite3.connect(path) as check:
                    saved = check.execute('SELECT DispatchClaimedAtUtc FROM SandboxPaymentIntents').fetchone()[0]
                    assert saved in ('worker-1', 'worker-2')
            # A cancellation committed before the claim is visible to the claim.
            # A claim committed first does NOT lock a later cancellation; this is
            # a known dispatch/reconciliation gap, not an assertion of safety.
            with sqlite3.connect(path) as change:
                change.execute('UPDATE SandboxPaymentIntents SET DispatchClaimedAtUtc=NULL')
                change.execute('UPDATE BookingRequests SET Status=4')
            with sqlite3.connect(path) as claimant:
                assert claimant.execute(sql, args).rowcount == 0
            with sqlite3.connect(path) as change:
                change.execute('UPDATE BookingRequests SET Status=2')
            with sqlite3.connect(path) as claimant:
                assert claimant.execute(sql, args).rowcount == 1
            with sqlite3.connect(path) as change:
                assert change.execute('UPDATE BookingRequests SET Status=4').rowcount == 1
            with sqlite3.connect(path) as check:
                assert check.execute('SELECT Status FROM BookingRequests').fetchone()[0] == 4
                assert check.execute('SELECT DispatchClaimedAtUtc FROM SandboxPaymentIntents').fetchone()[0] is not None
print('PASS: synthetic SQLite dispatch claim SQL and two-connection races (not EF, HTTP, provider or crash recovery)')

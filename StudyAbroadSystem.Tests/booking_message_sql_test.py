"""Synthetic in-memory SQL exercise only; not EF, HTTP, privacy or concurrency testing."""
from pathlib import Path
import re
import sqlite3
source = (Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Controllers/BookingMessagesController.cs').read_text(encoding='utf-8')
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(INSERT INTO \[BookingMessages\].*?)"\)', source, re.S)
assert match, 'Booking message INSERT SQL missing'
params = {'userId':'user', 'body':'body', 'now':'now', 'bookingId':'booking', 'expectedConversationVersion':'version', '(int)BookingStatus.Accepted':'accepted', 'student':'student', 'tutor':'tutor', 'AppRoles.Student':'student_role', 'AppRoles.Tutor':'tutor_role'}
sql = match.group(1)
assert set(re.findall(r'\{([^{}]+)\}', sql)) == set(params)
sql = re.sub(r'\{([^{}]+)\}', lambda m: ':' + params[m.group(1)], sql)
with sqlite3.connect(':memory:') as db:
    db.executescript('''
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL);
    CREATE TABLE AspNetUserRoles (UserId TEXT, RoleId TEXT);
    CREATE TABLE BookingRequests (Id INTEGER PRIMARY KEY, StudentUserId TEXT, TutorUserId TEXT, Status INTEGER, ConversationVersion INTEGER NOT NULL);
    CREATE TABLE BookingMessages (Id INTEGER PRIMARY KEY, BookingRequestId INTEGER, ConversationVersion INTEGER NOT NULL, SenderUserId TEXT, Body TEXT, CreatedAtUtc TEXT);
    INSERT INTO AspNetUsers VALUES ('s',1),('t',1),('other',1);
    INSERT INTO AspNetRoles VALUES ('sr','Student'),('tr','Tutor');
    INSERT INTO AspNetUserRoles VALUES ('s','sr'),('t','tr'),('other','sr');
    INSERT INTO BookingRequests VALUES (1,'s','t',2,1);
    ''')
    args = dict(user='s', body='Fictional message', now='synthetic time', booking=1, accepted=2, version=1, student=1, tutor=0, student_role='Student', tutor_role='Tutor')
    assert db.execute(sql, {**args, 'user':'other'}).rowcount == 0
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, {**args, 'user':'t', 'student':0, 'tutor':1}).rowcount == 1
    db.execute("DELETE FROM AspNetUserRoles WHERE UserId='s'")
    assert db.execute(sql, args).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed=0 WHERE Id='t'")
    assert db.execute(sql, {**args, 'user':'t', 'student':0, 'tutor':1}).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed=1 WHERE Id='t'")
    db.execute('UPDATE BookingRequests SET Status=4 WHERE Id=1')
    assert db.execute(sql, {**args, 'user':'t', 'student':0, 'tutor':1}).rowcount == 0
    assert db.execute('SELECT SenderUserId FROM BookingMessages ORDER BY Id').fetchall() == [('s',),('t',)]
    db.execute('UPDATE BookingRequests SET Status=2, ConversationVersion=2 WHERE Id=1')
    assert db.execute(sql, {**args, 'user':'t', 'student':0, 'tutor':1}).rowcount == 0
    assert db.execute('SELECT COUNT(*) FROM BookingMessages WHERE ConversationVersion=2').fetchone()[0] == 0
    args['version'] = 2
    db.executescript('''CREATE TABLE UserNotifications (RecipientUserId TEXT, Message TEXT);
        CREATE TRIGGER RejectNotice BEFORE INSERT ON UserNotifications BEGIN SELECT RAISE(ABORT, 'synthetic'); END;''')
    db.execute('SAVEPOINT send_attempt')
    assert db.execute(sql, {**args, 'user':'t', 'student':0, 'tutor':1}).rowcount == 1
    try:
        db.execute('INSERT INTO UserNotifications VALUES (?, ?)', ('s', 'Generic notice'))
        raise AssertionError('Synthetic notice failure did not occur')
    except sqlite3.IntegrityError:
        db.execute('ROLLBACK TO send_attempt')
        db.execute('RELEASE send_attempt')
    assert db.execute('SELECT count(*) FROM BookingMessages').fetchone()[0] == 2
print('PASS: synthetic booking message INSERT and SQLite savepoint rollback (not EF, HTTP, privacy or concurrency)')

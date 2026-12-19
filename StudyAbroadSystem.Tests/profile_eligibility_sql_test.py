"""Extract profile UPSERTs and test fictional in-memory SQLite; not EF, HTTP or concurrency."""
from pathlib import Path
import re
import sqlite3

root = Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Controllers'

def statement(controller, placeholders):
    text = (root / (controller + 'Controller.cs')).read_text(encoding='utf-8')
    match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(INSERT INTO \[(?:Tutor|Alumni)Profiles\].*?)"\)', text, re.S)
    assert match, f'{controller} profile SQL missing'
    sql = match.group(1)
    assert set(re.findall(r'\{([^{}]+)\}', sql)) == set(placeholders)
    return re.sub(r'\{([^{}]+)\}', lambda m: ':' + placeholders[m.group(1)], sql)

tutor = statement('Tutors', {'input.DisplayName':'name', 'input.Expertise':'description', 'input.HourlyRateBdt':'rate', 'input.IsDiscoverable':'visible', 'id':'id', 'AppRoles.Tutor':'role'})
alumni = statement('Alumni', {'input.DisplayName':'name', 'input.Introduction':'description', 'input.IsDiscoverable':'visible', 'id':'id', 'AppRoles.Alumni':'role'})
with sqlite3.connect(':memory:') as db:
    db.executescript('''
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL);
    CREATE TABLE AspNetUserRoles (UserId TEXT, RoleId TEXT);
    CREATE TABLE TutorProfiles (UserId TEXT PRIMARY KEY, DisplayName TEXT NOT NULL, Expertise TEXT, HourlyRateBdt INTEGER, IsDiscoverable INTEGER NOT NULL);
    CREATE TABLE AlumniProfiles (UserId TEXT PRIMARY KEY, DisplayName TEXT NOT NULL, Introduction TEXT, IsDiscoverable INTEGER NOT NULL, IsVerifiedByAdmin INTEGER NOT NULL);
    INSERT INTO AspNetUsers VALUES ('fictional-user', 0);
    INSERT INTO AspNetRoles VALUES ('t', 'Tutor'), ('a', 'Alumni');
    INSERT INTO AspNetUserRoles VALUES ('fictional-user', 't'), ('fictional-user', 'a');
    ''')
    args = dict(id='fictional-user', name='Fictional', description=None, rate=500, visible=1, role='Tutor')
    assert db.execute(tutor, args).rowcount == 0
    assert db.execute(alumni, {**args, 'role':'Alumni'}).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed=1")
    assert db.execute(tutor, args).rowcount == 1
    assert db.execute(alumni, {**args, 'role':'Alumni'}).rowcount == 1
    db.execute("UPDATE AlumniProfiles SET IsVerifiedByAdmin=1")
    assert db.execute(alumni, {**args, 'role':'Alumni', 'name':'Updated', 'visible':0}).rowcount == 1
    assert db.execute('SELECT DisplayName, IsDiscoverable, IsVerifiedByAdmin FROM AlumniProfiles').fetchone() == ('Updated', 0, 1)
    db.execute('UPDATE TutorProfiles SET IsDiscoverable=0')
    db.execute('DELETE FROM AspNetUserRoles')
    assert db.execute(tutor, args).rowcount == 0
    assert db.execute(alumni, {**args, 'role':'Alumni'}).rowcount == 0
    assert db.execute('SELECT IsDiscoverable FROM TutorProfiles').fetchone() == (0,)
    assert db.execute('SELECT IsDiscoverable, IsVerifiedByAdmin FROM AlumniProfiles').fetchone() == (0, 1)
print('PASS: profile eligibility UPSERTs on synthetic in-memory SQLite (not EF, HTTP or concurrency)')

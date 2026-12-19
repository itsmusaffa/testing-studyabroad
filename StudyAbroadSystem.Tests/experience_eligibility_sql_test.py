"""Extract experience INSERT and exercise fictional SQLite; not EF, HTTP or concurrency."""
from pathlib import Path
import re
import sqlite3
source = (Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Controllers/ExperiencesController.cs').read_text(encoding='utf-8')
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(INSERT INTO \[AlumniExperiences\].*?)"\)', source, re.S)
assert match, 'Experience INSERT SQL missing'
params = {'input.Title':'title', 'input.Body':'body', 'now':'now', 'id':'owner', 'AppRoles.Alumni':'role'}
sql = match.group(1)
assert set(re.findall(r'\{([^{}]+)\}', sql)) == set(params)
sql = re.sub(r'\{([^{}]+)\}', lambda m: ':' + params[m.group(1)], sql)
with sqlite3.connect(':memory:') as db:
    db.executescript('''
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL);
    CREATE TABLE AspNetUserRoles (UserId TEXT, RoleId TEXT);
    CREATE TABLE AlumniProfiles (UserId TEXT PRIMARY KEY);
    CREATE TABLE AlumniExperiences (Id INTEGER PRIMARY KEY, AuthorUserId TEXT, Title TEXT, Body TEXT, CreatedAtUtc TEXT, UpdatedAtUtc TEXT);
    INSERT INTO AspNetUsers VALUES ('fictional-alumni', 0), ('fictional-other', 1);
    INSERT INTO AlumniProfiles VALUES ('fictional-alumni');
    INSERT INTO AspNetRoles VALUES ('alumni-role', 'Alumni');
    INSERT INTO AspNetUserRoles VALUES ('fictional-alumni', 'alumni-role');
    ''')
    args = dict(owner='fictional-alumni', title='Fictional', body='Synthetic text', now='synthetic time', role='Alumni')
    assert db.execute(sql, args).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed=1 WHERE Id='fictional-alumni'")
    assert db.execute(sql, {**args, 'owner':'fictional-other'}).rowcount == 0
    assert db.execute(sql, args).rowcount == 1
    db.execute('DELETE FROM AspNetUserRoles')
    assert db.execute(sql, args).rowcount == 0
    assert db.execute('SELECT AuthorUserId, Title FROM AlumniExperiences').fetchall() == [('fictional-alumni', 'Fictional')]
print('PASS: synthetic experience eligibility INSERT SQL (not EF, HTTP or concurrency)')

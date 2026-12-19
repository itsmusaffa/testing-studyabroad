"""Test extracted role-grant INSERT on fictional SQLite; not Identity, HTTP or concurrency."""
from pathlib import Path
import re
import sqlite3
source = (Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Controllers/AdminController.cs').read_text(encoding='utf-8')
match = re.search(r'ExecuteSqlInterpolatedAsync\(\$@"(INSERT INTO \[AspNetUserRoles\].*?)"\)', source, re.S)
assert match, 'Role-grant SQL missing'
sql = match.group(1)
names = {'input.UserId':'user', 'input.Role':'role'}
assert set(re.findall(r'\{([^{}]+)\}', sql)) == set(names)
sql = re.sub(r'\{([^{}]+)\}', lambda m: ':' + names[m.group(1)], sql)
with sqlite3.connect(':memory:') as db:
    db.executescript('''
    PRAGMA foreign_keys=ON;
    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, EmailConfirmed INTEGER NOT NULL);
    CREATE TABLE AspNetRoles (Id TEXT PRIMARY KEY, Name TEXT NOT NULL UNIQUE);
    CREATE TABLE AspNetUserRoles (UserId TEXT NOT NULL REFERENCES AspNetUsers(Id), RoleId TEXT NOT NULL REFERENCES AspNetRoles(Id), PRIMARY KEY(UserId, RoleId));
    INSERT INTO AspNetUsers VALUES ('fictional', 0);
    INSERT INTO AspNetRoles VALUES ('tutor-role', 'Tutor'), ('alumni-role', 'Alumni');
    ''')
    args = {'user':'fictional', 'role':'Tutor'}
    assert db.execute(sql, args).rowcount == 0
    db.execute("UPDATE AspNetUsers SET EmailConfirmed=1 WHERE Id='fictional'")
    assert db.execute(sql, {**args, 'user':'missing'}).rowcount == 0
    assert db.execute(sql, {**args, 'role':'Missing'}).rowcount == 0
    assert db.execute(sql, args).rowcount == 1
    assert db.execute(sql, args).rowcount == 0
    assert db.execute(sql, {**args, 'role':'Alumni'}).rowcount == 1
    assert db.execute('SELECT count(*) FROM AspNetUserRoles').fetchone()[0] == 2
print('PASS: synthetic role grant INSERT (not Identity, HTTP or concurrency)')

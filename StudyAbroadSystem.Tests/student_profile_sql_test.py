"""Synthetic SQLite constraint exercise; not EF, HTTP, data migration or concurrency testing."""
from pathlib import Path
import re
import sqlite3
source = (Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Data/ApplicationDbContext.cs').read_text(encoding='utf-8')
names = ['CK_StudentProfiles_DisplayName', 'CK_StudentProfiles_Subject', 'CK_StudentProfiles_StudyLevel', 'CK_StudentProfiles_ProfileKey', 'CK_StudentProfiles_Revision']
constraints = []
for name in names:
    match = re.search(r'HasCheckConstraint\("' + name + r'",\s*"([^"]+)"\)', source)
    assert match, name
    constraints.append('CONSTRAINT "' + name + '" CHECK (' + match.group(1) + ')')
with sqlite3.connect(':memory:') as db:
    db.execute('PRAGMA foreign_keys = ON')
    db.execute('CREATE TABLE Countries (Id INTEGER PRIMARY KEY)')
    db.execute('INSERT INTO Countries VALUES (1)')
    db.execute('CREATE TABLE StudentProfiles (UserId TEXT PRIMARY KEY, DisplayName TEXT NOT NULL, SubjectInterest TEXT, StudyLevel TEXT, Revision INTEGER NOT NULL, PreferredCountryId INTEGER REFERENCES Countries(Id) ON DELETE RESTRICT, ProfileKey TEXT NOT NULL, ' + ', '.join(constraints) + ')')
    old_key, new_key = 'a' * 32, 'b' * 32
    db.execute('INSERT INTO StudentProfiles VALUES (?, ?, ?, ?, ?, ?, ?)', ('a', 'Fictional student', None, None, 1, 1, old_key))
    for row in [('b', ' ', None, None, 1, None, old_key), ('b', 'Fictional', ' ', None, 1, None, old_key), ('b', 'Fictional', None, 'Invented', 1, None, old_key), ('b', 'Fictional', None, None, 0, None, old_key), ('b', 'Fictional', None, None, 1, 999, old_key), ('b', 'Fictional', None, None, 1, None, 'Z' * 32)]:
        try:
            db.execute('INSERT INTO StudentProfiles VALUES (?, ?, ?, ?, ?, ?, ?)', row)
        except sqlite3.IntegrityError:
            pass
        else:
            raise AssertionError('Invalid fictional profile accepted')
    update = 'UPDATE StudentProfiles SET DisplayName=?, Revision=Revision+1 WHERE UserId=? AND ProfileKey=? AND Revision=?'
    delete = 'DELETE FROM StudentProfiles WHERE UserId=? AND ProfileKey=? AND Revision=?'
    assert db.execute(update, ('Updated', 'a', old_key, 1)).rowcount == 1
    assert db.execute(update, ('Stale', 'a', old_key, 1)).rowcount == 0
    assert db.execute(update, ('Foreign', 'b', old_key, 2)).rowcount == 0
    assert db.execute(delete, ('b', old_key, 2)).rowcount == 0
    assert db.execute(delete, ('a', old_key, 1)).rowcount == 0
    assert db.execute(delete, ('a', old_key, 2)).rowcount == 1
    db.execute('INSERT INTO StudentProfiles VALUES (?, ?, ?, ?, ?, ?, ?)', ('a', 'Recreated fictional profile', None, None, 1, 1, new_key))
    assert db.execute(delete, ('a', old_key, 1)).rowcount == 0
    assert db.execute(update, ('Stale', 'a', old_key, 1)).rowcount == 0
    assert db.execute('SELECT DisplayName, Revision FROM StudentProfiles WHERE UserId=?', ('a',)).fetchone() == ('Recreated fictional profile', 1)
print('PASS: synthetic student profile constraints and sample revision SQL (not EF, HTTP, migration or concurrency)')

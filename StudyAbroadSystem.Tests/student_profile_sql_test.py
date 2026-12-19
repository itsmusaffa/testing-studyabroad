"""Synthetic SQLite constraint exercise; not EF, HTTP, data migration or concurrency testing."""
from pathlib import Path
import re
import sqlite3
source = (Path(__file__).resolve().parent.parent / 'StudyAbroadSystem/Data/ApplicationDbContext.cs').read_text(encoding='utf-8')
names = ['CK_StudentProfiles_DisplayName', 'CK_StudentProfiles_Subject', 'CK_StudentProfiles_StudyLevel', 'CK_StudentProfiles_Revision']
constraints = []
for name in names:
    match = re.search(r'HasCheckConstraint\("' + name + r'",\s*"([^"]+)"\)', source)
    assert match, name
    constraints.append('CONSTRAINT "' + name + '" CHECK (' + match.group(1) + ')')
with sqlite3.connect(':memory:') as db:
    db.execute('PRAGMA foreign_keys = ON')
    db.execute('CREATE TABLE Countries (Id INTEGER PRIMARY KEY)')
    db.execute('INSERT INTO Countries VALUES (1)')
    db.execute('CREATE TABLE StudentProfiles (UserId TEXT PRIMARY KEY, DisplayName TEXT NOT NULL, SubjectInterest TEXT, StudyLevel TEXT, Revision INTEGER NOT NULL, PreferredCountryId INTEGER REFERENCES Countries(Id) ON DELETE RESTRICT, ' + ', '.join(constraints) + ')')
    db.execute('INSERT INTO StudentProfiles VALUES (?, ?, ?, ?, ?, ?)', ('a', 'Fictional student', None, None, 1, 1))
    for row in [('b', ' ', None, None, 1, None), ('b', 'Fictional', ' ', None, 1, None), ('b', 'Fictional', None, 'Invented', 1, None), ('b', 'Fictional', None, None, 0, None), ('b', 'Fictional', None, None, 1, 999)]:
        try:
            db.execute('INSERT INTO StudentProfiles VALUES (?, ?, ?, ?, ?, ?)', row)
        except sqlite3.IntegrityError:
            pass
        else:
            raise AssertionError('Invalid fictional profile accepted')
    assert db.execute('UPDATE StudentProfiles SET DisplayName=?, Revision=Revision+1 WHERE UserId=? AND Revision=?', ('Updated', 'a', 1)).rowcount == 1
    assert db.execute('UPDATE StudentProfiles SET DisplayName=?, Revision=Revision+1 WHERE UserId=? AND Revision=?', ('Stale', 'a', 1)).rowcount == 0
    assert db.execute('UPDATE StudentProfiles SET DisplayName=?, Revision=Revision+1 WHERE UserId=? AND Revision=?', ('Foreign', 'b', 2)).rowcount == 0
    assert db.execute('SELECT DisplayName, Revision FROM StudentProfiles WHERE UserId=?', ('a',)).fetchone() == ('Updated', 2)
    assert db.execute('DELETE FROM StudentProfiles WHERE UserId=? AND Revision=?', ('b', 2)).rowcount == 0
    assert db.execute('DELETE FROM StudentProfiles WHERE UserId=? AND Revision=?', ('a', 1)).rowcount == 0
    assert db.execute('DELETE FROM StudentProfiles WHERE UserId=? AND Revision=?', ('a', 2)).rowcount == 1
print('PASS: synthetic student profile constraints and sample revision SQL (not EF, HTTP, migration or concurrency)')

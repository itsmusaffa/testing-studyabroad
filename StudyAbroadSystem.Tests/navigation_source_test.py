"""Source assertions only; not a Razor, browser or accessibility test."""
from pathlib import Path
root = Path(__file__).resolve().parent.parent
layout = (root / 'StudyAbroadSystem/Views/Shared/_Layout.cshtml').read_text(encoding='utf-8')
css = (root / 'StudyAbroadSystem/wwwroot/css/site.css').read_text(encoding='utf-8')
assert '<details class="account-menu">' in layout
assert '<summary>My workspace</summary>' in layout
assert 'aria-label="Workspace navigation"' in layout
for role in ('Student', 'Tutor', 'Alumni', 'Admin'):
    assert f'User.IsInRole(AppRoles.{role})' in layout
for target in ('Practice', 'Sop', 'Bookings', 'SopReviews', 'Alumni', 'Experiences', 'RetainedExperiences'):
    assert f'asp-controller="{target}"' in layout
assert 'asp-action="Logout" method="post"' in layout
assert '.account-menu>summary:focus-visible' in css and '@media(max-width:520px)' in css
print('PASS: workspace navigation source assertions (not Razor, browser or accessibility tests)')

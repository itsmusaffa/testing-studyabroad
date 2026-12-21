#!/usr/bin/env python3
"""Local visual preview of the actual home and catalogue views and CSS, without the .NET app.

This is not an app server: it has no accounts, database, forms, SMTP or payments.
Only the homepage and catalogue discovery pages are rendered from the real Razor
views (static HTML interpretation), plus explicitly allowed local assets. Other
links show an honest preview-only notice rather than impersonating application
features.
"""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import os
import re
from urllib.parse import urlsplit

ROOT = Path(__file__).resolve().parent.parent
ASSETS = {
    "/css/site.css": (ROOT / "StudyAbroadSystem/wwwroot/css/site.css", "text/css; charset=utf-8"),
    "/js/theme.js": (ROOT / "StudyAbroadSystem/wwwroot/js/theme.js", "text/javascript; charset=utf-8"),
    "/images/fictional-campus.jpg": (ROOT / "StudyAbroadSystem/wwwroot/images/fictional-campus.jpg", "image/jpeg"),
    "/images/fictional-discover.jpg": (ROOT / "StudyAbroadSystem/wwwroot/images/fictional-discover.jpg", "image/jpeg"),
    "/images/fictional-planning.jpg": (ROOT / "StudyAbroadSystem/wwwroot/images/fictional-planning.jpg", "image/jpeg"),
    "/images/fictional-community.jpg": (ROOT / "StudyAbroadSystem/wwwroot/images/fictional-community.jpg", "image/jpeg"),
    "/images/fictional-details.jpg": (ROOT / "StudyAbroadSystem/wwwroot/images/fictional-details.jpg", "image/jpeg"),
    "/images/fictional-mentors.jpg": (ROOT / "StudyAbroadSystem/wwwroot/images/fictional-mentors.jpg", "image/jpeg"),
}

HEADER = '''<header class="header"><div class="shell nav">
<a class="brand" href="/"><span class="brand-mark">S</span><span>Study<span class="gold">Abroad</span><small>YOUR NEXT CHAPTER</small></span></a>
<nav aria-label="Main navigation"><a href="/Catalog/Index">Universities</a><a href="/Catalog/Programmes">Programmes</a><a href="/Catalog/Scholarships">Scholarships</a><a href="/Catalog/Mentors">Mentors</a><a href="/#system-map">About</a><a href="/Faq/Index">FAQ</a></nav>
<div class="nav-actions"><button type="button" class="link-button" id="theme-toggle" hidden aria-pressed="false" aria-label="Use dark theme">Theme</button><a class="sign-in" href="/Account/Login">Sign in</a><a class="button small" href="/Account/Register">Get started <span aria-hidden="true">↗</span></a></div>
</div></header><div class="demo-banner"><strong>DEMO DATA</strong> University, programme, scholarship and mentor entries are fictional samples, not advice.</div>'''
FOOTER = '''<footer class="site-footer"><div class="shell footer-grid"><div class="footer-brand"><a class="brand" href="/"><span class="brand-mark">S</span><span>Study<span class="gold">Abroad</span><small>YOUR NEXT CHAPTER</small></span></a><p>A little more clarity for wherever you want to go next.</p></div><nav aria-label="Explore"><strong>EXPLORE</strong><a href="/Catalog/Index">Universities</a><a href="/Catalog/Programmes">Programmes</a><a href="/Catalog/Scholarships">Scholarships</a></nav><nav aria-label="Learn more"><strong>LEARN MORE</strong><a href="/Catalog/Mentors">Sample mentors</a><a href="/Faq/Index">Frequently asked questions</a><a href="/#system-map">About the journey</a></nav></div><div class="shell footer-bottom"><span>Fictional sample catalogue · Not admissions advice.</span><span>Made for your next chapter <span aria-hidden="true">✳</span></span></div></footer>'''
NOTICE = '<div class="visual-preview-banner"><strong>VISUAL PREVIEW ONLY</strong> · Homepage design, not the running application. Accounts, database and payments are not connected.</div>'
FAQ = '''<aside class="faq-assistant" aria-label="FAQ help"><details><summary>FAQ help</summary><div class="faq-panel"><p>Search the local help guide. It cannot perform actions or answer from external sources.</p><form action="/Faq/Index" method="get"><label for="faq-global-query">Search help</label><input id="faq-global-query" name="q" maxlength="100"><button class="button small" type="submit">Search FAQ</button></form><a href="/Faq/Index">Browse all questions</a></div></details></aside>'''


def home_view() -> str:
    return static_view("StudyAbroadSystem/Views/Home/Index.cshtml")


def static_view(relative: str) -> str:
    view = (ROOT / relative).read_text(encoding="utf-8")
    view = re.sub(r'^@\{[^\n]*\}\s*', '', view, count=1, flags=re.MULTILINE)
    view = re.sub(r'^@model [^\n]*\n\s*', '', view, count=1, flags=re.MULTILINE)
    view = re.sub(r'asp-controller="([A-Za-z]+)"\s+asp-action="([A-Za-z]+)"', r'href="/\1/\2"', view)
    view = view.replace('src="~/images/', 'src="/images/').replace(' asp-append-version="true"', '')
    return view


SAMPLE_CARD = '''<article class="catalogue-card"><div class="catalogue-card-top"><span class="catalogue-card-mark" aria-hidden="true">✳</span><span class="catalogue-badge">FICTIONAL SAMPLE</span></div><p class="catalogue-location">{meta}</p><h3>{title}</h3><p class="catalogue-card-copy">Visual preview sample card. The running application renders fictional database entries here.</p><a href="/Catalog/Details">Explore institution <span aria-hidden="true">↗</span></a></article>'''

CATALOGUE_ROUTES = {
    "/Catalog/Index": ("Index", (
        ("Sample University One", "Sample country · Sample city"),
        ("Sample University Two", "Sample country · Sample city"),
        ("Sample University Three", "Sample country · Sample city"),
    )),
    "/Catalog/Programmes": ("Programmes", (
        ("Sample Business Studies", "Undergraduate · Sample University One"),
        ("Sample Computing Studies", "Postgraduate · Sample University One"),
        ("Sample Business Studies", "Undergraduate · Sample University Two"),
    )),
    "/Catalog/Scholarships": ("Scholarships", (
        ("Sample Study Award", "Sample country · Sample University One"),
        ("Sample Study Award", "Sample country · Sample University Two"),
        ("Sample Study Award", "Sample country · Sample University Three"),
    )),
}


def catalogue_page(view_name: str, cards: tuple) -> str:
    view = static_view(f"StudyAbroadSystem/Views/Catalog/{view_name}.cshtml")
    hero = view.split('<section class="shell catalogue-section"', 1)[0]
    note = '<div class="catalogue-preview-note"><strong>STATIC DESIGN PREVIEW</strong> — these fixed sample cards stand in for database results in the running application.</div>'
    body = note + '<div class="catalogue-cards">' + "".join(
        SAMPLE_CARD.format(title=title, meta=meta) for title, meta in cards
    ) + '</div>'
    return hero + '<section class="shell catalogue-section">' + body + '</section>'


DETAIL_RESULTS = '''<section class="shell catalogue-section"><div class="catalogue-preview-note"><strong>STATIC DESIGN PREVIEW</strong> — these fixed sample rows stand in for database results in the running application.</div><div class="detail-layout"><div class="detail-programmes"><div class="home-kicker"><span class="kicker-dot"></span> SAMPLE PROGRAMMES</div><h2>What you could <em>study.</em></h2><div class="programme-list">{rows}</div></div><aside class="scholarship-aside"><div class="home-kicker"><span class="kicker-dot"></span> SAMPLE OPPORTUNITIES</div><h2>Scholarships</h2>{items}<p class="muted">Always verify real institutions, programmes and funding directly with their providers.</p></aside></div></section>'''

PROGRAMME_ROW = '<article class="programme-row"><div><h3>{title}</h3><p>{meta} · Fictional sample</p></div><span aria-hidden="true">↗</span></article>'
SCHOLARSHIP_ITEM = '<div class="scholarship-item"><strong>{title}</strong><span>Fictional example; no award is offered.</span></div>'
MENTOR_CARD = '<article class="mentor-card"><div class="mentor-avatar" aria-hidden="true">✳</div><div><h3>{title}</h3><p class="mentor-specialty">{meta}</p><p class="muted">Fictional profile · not available for contact</p></div></article>'


def details_page() -> str:
    view = static_view("StudyAbroadSystem/Views/Catalog/Details.cshtml")
    view = view.replace("@Model.Country.Name.ToUpperInvariant()", "SAMPLE COUNTRY")
    view = view.replace("@Model.Name", "Sample University One")
    view = view.replace("@Model.City", "Sample city")
    view = view.replace('@Model.Id', '1')
    view = re.sub(r'<div class="detail-actions">.*?</div>',
                  '<div class="detail-actions"><p class="detail-signin"><a href="/Account/Login">Sign in to save this sample institution</a></p></div>',
                  view, count=1, flags=re.S)
    hero = view.split('<section class="shell catalogue-section"', 1)[0]
    rows = "".join(PROGRAMME_ROW.format(title=t, meta=m) for t, m in (
        ("Sample Business Studies", "Undergraduate"),
        ("Sample Computing Studies", "Postgraduate"),
    ))
    items = SCHOLARSHIP_ITEM.format(title="Sample Study Award") * 2
    return hero + DETAIL_RESULTS.format(rows=rows, items=items)


def mentors_page() -> str:
    view = static_view("StudyAbroadSystem/Views/Catalog/Mentors.cshtml")
    hero = view.split('<section class="shell catalogue-section"', 1)[0]
    cards = "".join(MENTOR_CARD.format(title=t, meta=m) for t, m in (
        ("Sample Mentor One", "Sample specialty"),
        ("Sample Mentor Two", "Sample specialty"),
        ("Sample Mentor Three", "Sample specialty"),
    ))
    note = '<div class="catalogue-preview-note"><strong>STATIC DESIGN PREVIEW</strong> — these fixed sample cards stand in for database results in the running application.</div>'
    head = '<div class="catalogue-results-head"><div><div class="home-kicker"><span class="kicker-dot"></span> SAMPLE MENTORS</div><h2>Meet your <em>mentors.</em></h2></div></div>'
    return hero + '<section class="shell catalogue-section">' + note + head + '<div class="mentor-grid">' + cards + '</div></section>'


def document(content: str) -> bytes:
    page = '''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>StudyAbroad · visual preview</title><script src="/js/theme.js"></script><link rel="stylesheet" href="/css/site.css"></head><body><a class="skip" href="#main">Skip to content</a>'''
    page += NOTICE + HEADER + '<main id="main">' + content + '</main>' + FAQ + FOOTER + '</body></html>'
    return page.encode("utf-8")


class PreviewHandler(BaseHTTPRequestHandler):
    def send_content(self, data: bytes, content_type: str) -> None:
        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Content-Security-Policy", "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'")
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(data)

    def do_HEAD(self) -> None:
        self.do_GET()

    def do_GET(self) -> None:
        path = urlsplit(self.path).path
        if path in ASSETS:
            asset, content_type = ASSETS[path]
            self.send_content(asset.read_bytes(), content_type)
        elif path == "/":
            self.send_content(document(home_view()), "text/html; charset=utf-8")
        elif path in CATALOGUE_ROUTES:
            view_name, cards = CATALOGUE_ROUTES[path]
            self.send_content(document(catalogue_page(view_name, cards)), "text/html; charset=utf-8")
        elif path == "/Catalog/Details":
            self.send_content(document(details_page()), "text/html; charset=utf-8")
        elif path == "/Catalog/Mentors":
            self.send_content(document(mentors_page()), "text/html; charset=utf-8")
        else:
            info = '''<section class="shell section"><div class="home-kicker"><span class="kicker-dot"></span> VISUAL PREVIEW</div><h1>This is just a preview.</h1><p>This local preview displays the homepage design only. The actual ASP.NET application, accounts, database, email and payment are not running here.</p><a class="button home-primary" href="/">Return to homepage <span aria-hidden="true">↗</span></a></section>'''
            self.send_content(document(info), "text/html; charset=utf-8")

    def log_message(self, format: str, *args: object) -> None:
        pass  # No request URLs or query strings in preview logs.


if __name__ == "__main__":
    port = int(os.environ.get("PORT", "4173"))
    print(f"Visual-only homepage preview listening on port {port}; no application backend.", flush=True)
    ThreadingHTTPServer(("0.0.0.0", port), PreviewHandler).serve_forever()

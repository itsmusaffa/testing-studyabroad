"""Tests for the local visual-only preview; not an ASP.NET or browser test."""
from http.server import ThreadingHTTPServer
from html.parser import HTMLParser
import importlib.util
from pathlib import Path
import threading
import unittest
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parent.parent
SPEC = importlib.util.spec_from_file_location("visual_preview", ROOT / "tools/visual_preview.py")
preview = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(preview)


class VisualPreviewTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = ThreadingHTTPServer(("127.0.0.1", 0), preview.PreviewHandler)
        cls.thread = threading.Thread(target=cls.server.serve_forever, daemon=True)
        cls.thread.start()
        cls.origin = "http://127.0.0.1:" + str(cls.server.server_port)

    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown()
        cls.server.server_close()
        cls.thread.join(timeout=5)

    def get(self, path):
        with urlopen(self.origin + path, timeout=5) as response:
            return response.read().decode("utf-8"), response.headers

    def test_home_uses_actual_razor_content_and_real_preview_links(self):
        body, headers = self.get("/")
        self.assertIn('id="home-title"', body)
        self.assertIn("FICTIONAL SAMPLES", body)
        self.assertIn("VISUAL PREVIEW ONLY", body)
        self.assertIn('aria-label="FAQ help"', body)
        self.assertIn('href="/Catalog/Index"', body)
        self.assertIn('href="#system-map"', body)
        for name in ("fictional-campus", "fictional-discover", "fictional-planning", "fictional-community"):
            self.assertIn(f'src="/images/{name}.jpg"', body)
        self.assertIn('images are AI-generated', body)
        self.assertNotIn("YOUR WORLD", body)
        self.assertNotIn("POSSIBILITY PROJECT", body)
        self.assertNotIn("NEXT-YOU", body)
        self.assertIn("Your next<br /><em>chapter.</em>", body)
        self.assertIn("AI-generated fictional campus", body)
        self.assertNotIn("asp-append-version=", body)
        self.assertNotIn("asp-controller=", body)
        self.assertNotIn("@{", body)
        self.assertEqual(headers["Cache-Control"], "no-store")

    def test_preview_has_unique_ids_and_a_single_main_landmark(self):
        class Inventory(HTMLParser):
            def __init__(self):
                super().__init__()
                self.ids = []
                self.mains = 0
            def handle_starttag(self, tag, attrs):
                values = dict(attrs)
                if "id" in values:
                    self.ids.append(values["id"])
                if tag == "main":
                    self.mains += 1
        for path in ("/", "/Catalog/Index", "/Catalog/Programmes", "/Catalog/Scholarships", "/Catalog/Details", "/Catalog/Mentors"):
            body, _ = self.get(path)
            inventory = Inventory()
            inventory.feed(body)
            self.assertEqual(len(inventory.ids), len(set(inventory.ids)), path)
            self.assertEqual(inventory.mains, 1, path)
            self.assertIn("main", inventory.ids, path)

    def test_local_theme_and_styles_are_served(self):
        css, _ = self.get("/css/site.css")
        theme, _ = self.get("/js/theme.js")
        self.assertIn("@media(prefers-reduced-motion:no-preference)", css)
        self.assertIn(".journey-art", css)
        self.assertIn("studyabroad-theme", theme)
        for name in ("fictional-campus", "fictional-discover", "fictional-planning", "fictional-community", "fictional-details", "fictional-mentors"):
            with urlopen(self.origin + f"/images/{name}.jpg", timeout=5) as response:
                self.assertEqual(response.headers["Content-Type"], "image/jpeg")
                self.assertTrue(response.read().startswith(b"\xff\xd8\xff"))
        with urlopen(Request(self.origin + "/images/fictional-campus.jpg", method="HEAD"), timeout=5) as response:
            self.assertEqual(response.headers["Content-Type"], "image/jpeg")
            self.assertEqual(response.read(), b"")

    def test_catalogue_pages_use_real_view_hero_and_labeled_samples(self):
        cases = {
            "/Catalog/Index": ("Find a place to", "fictional-discover.jpg", "Sample University One"),
            "/Catalog/Programmes": ("Explore your", "fictional-planning.jpg", "Sample Business Studies"),
            "/Catalog/Scholarships": ("Explore", "fictional-community.jpg", "Sample Study Award"),
        }
        for path, (heading, image, sample) in cases.items():
            body, _ = self.get(path)
            self.assertIn(heading, body)
            self.assertIn(f'src="/images/{image}"', body)
            self.assertIn("STATIC DESIGN PREVIEW", body)
            self.assertIn(sample, body)
            self.assertIn("FICTIONAL SAMPLE", body)
            self.assertNotIn("@{", body)
            self.assertNotIn("@model", body)
            self.assertNotIn("@foreach", body)
            self.assertNotIn("asp-append-version=", body)

    def test_detail_and_mentor_pages_use_real_view_hero_and_labeled_samples(self):
        body, _ = self.get("/Catalog/Details")
        self.assertIn("Sample University One", body)
        self.assertIn('src="/images/fictional-details.jpg"', body)
        self.assertIn("Sign in to save this sample institution", body)
        self.assertIn("Sample Business Studies", body)
        self.assertIn("Sample Study Award", body)
        self.assertIn("STATIC DESIGN PREVIEW", body)
        self.assertNotIn("@Model", body)
        self.assertNotIn("User.IsInRole", body)
        body, _ = self.get("/Catalog/Mentors")
        self.assertIn("Meet your", body)
        self.assertIn('src="/images/fictional-mentors.jpg"', body)
        self.assertIn("Sample Mentor One", body)
        self.assertIn("FICTIONAL IMAGE", body)
        self.assertNotIn("@foreach", body)

    def test_non_home_links_do_not_pretend_backend_is_running(self):
        body, _ = self.get("/Account/Login")
        self.assertIn("actual ASP.NET application, accounts, database, email and payment are not running", body)
        self.assertIn('href="/"', body)
        body, _ = self.get("/Planning/Index")
        self.assertIn("actual ASP.NET application, accounts, database, email and payment are not running", body)
        body, _ = self.get("/../../README.md")
        self.assertNotIn("# StudyAbroadSystem", body)


if __name__ == "__main__":
    unittest.main()

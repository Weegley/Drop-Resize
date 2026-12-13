# Website publication and search indexing

The public website is static HTML and CSS. It uses local images, no JavaScript runtime, no analytics, and no build dependencies.

## GitHub Pages

Record website, SEO and Pages changes in the Git history of this directory. Reserve the root CHANGELOG.md for versioned changes to the Windows application.

- Repository: `Weegley/Drop-Resize`.
- Settings → Pages → Source: **Deploy from a branch**.
- Branch: **master**; directory: **/docs**.
- English: <https://weegley.github.io/Drop-Resize/>.
- Russian: <https://weegley.github.io/Drop-Resize/ru/>.
- Sitemap: <https://weegley.github.io/Drop-Resize/sitemap.xml>.

`docs/.nojekyll` enables direct static publication. Changes under `docs/` and Markdown documentation do not trigger the application release workflow. A website-only change does not require a BaseVersion bump or a new application ZIP. The latest-download links follow GitHub Releases automatically.

Each language page has its own title, description, canonical URL, reciprocal `hreflang` links, Open Graph/Twitter metadata, and SoftwareApplication structured data. Keep the sitemap synchronized with public language pages. Metadata describes the actual application; do not add ratings, benchmarks, or supported formats without evidence.

The screenshot in `assets/drop-resize-screenshot.png` was copied from the existing README attachment, without modifying the application image. Both the website and README use this repository copy.

## Google Search Console

1. Open <https://search.google.com/search-console/welcome> with the owner's Google account.
2. Add a **URL-prefix** property: `https://weegley.github.io/Drop-Resize/`.
3. If ownership is not inherited from a verified parent, use the HTML verification file or HTML meta tag supplied for this property. Put the file in `docs/`, or add the supplied meta tag to `docs/index.html`, publish, and finish verification. Keep the verification file or tag after verification.
4. Submit the full sitemap URL: `https://weegley.github.io/Drop-Resize/sitemap.xml`.
5. Use URL Inspection for the English and Russian URLs. Test the live URL and request indexing once for each page.

Do not copy DiskPrep's verification file as a substitute for confirming ownership of this property. Publishing a page or a sitemap does not mean Google has indexed it; check the status in Search Console.

## Checks after edits

- Check English and Russian pages on desktop and mobile, including language switching and keyboard navigation.
- Verify local image/CSS links, JSON-LD, self-canonicals, reciprocal language links, and both sitemap URLs.
- Check both languages after the first release with Setup. The two download links must resolve to `DropResize-Setup.exe` and `DropResize-Windows.zip` in the same latest release. The existing ZIP URL remains the structured data download URL.
- After publication, verify HTTP 200 for both pages, the stylesheet, both images, and the XML sitemap.

GitHub Pages hosts this project below `/Drop-Resize/`. A `robots.txt` placed here would not control crawling: robots directives are read from the host root. The page canonicals and sitemap use the complete project URL with the correct path case.

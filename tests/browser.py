"""Smoke test against the real Kestrel host, using only a generated stereo tone."""
from pathlib import Path
from subprocess import Popen, PIPE
from playwright.sync_api import sync_playwright, expect

root = Path(__file__).resolve().parents[1]
out = root / "out"
out.mkdir(exist_ok=True)
dll = root / "tests/bin/Release/net10.0-windows/Checks.dll"
host = Popen(["dotnet", str(dll), "--serve"], stdin=PIPE, stdout=PIPE, text=True)
try:
    link = host.stdout.readline().strip()
    assert link.startswith("http://127.0.0.1:")
    with sync_playwright() as p:
        browser = p.chromium.launch(channel="chrome", headless=True)
        ctx = browser.new_context(viewport={"width":390, "height":844}, has_touch=True, is_mobile=True)
        errors = []
        page = ctx.new_page()
        page.on("pageerror", lambda error: errors.append(str(error)))
        page.on("console", lambda m: errors.append(m.text) if m.type == "error" and "favicon" not in m.text else None)
        # Observe actual decoded samples en route to the Web Audio output.
        page.add_init_script("""window.channels = [0,0];window.starts = 0;
        const start = AudioBufferSourceNode.prototype.start;
        AudioBufferSourceNode.prototype.start = function(...args) {
          for (let c=0; c<2; ++c) {
            if (this.buffer.getChannelData(c).some(x=>Math.abs(x)>.01)) window.channels[c]++;
          }
          window.starts++;
          return start.apply(this,args);
        };""")
        page.goto(link)
        expect(page.locator('#start')).to_be_enabled()
        page.screenshot(path=out / 'phone.png', full_page=True)
        page.locator('#start').tap()
        for _ in range(80):
            if page.evaluate("channels.every(c=>c>=10)"):
                break
            page.wait_for_timeout(100)
        else:
            raise AssertionError((errors, page.evaluate("channels"), page.locator('#message').inner_text()))
        expect(page.locator('#heading')).to_have_text("Đang nghe")
        page.screenshot(path=out / 'live.png', full_page=True)
        page.select_option("#buffer", "160")
        page.locator("#volume").fill("44")
        expect(page.locator('#percent')).to_have_text("44%")
        for width,height in [(320,568),(375,667),(430,932),(844,390)]:
            page.set_viewport_size({"width":width,"height":height})
            assert page.evaluate('document.documentElement.scrollWidth <= innerWidth')
        page.set_viewport_size({"width":390,"height":844})
        ctx.set_offline(True)
        expect(page.locator("#badge")).to_have_text("Đang nối lại",timeout=4000)
        ctx.set_offline(False)
        expect(page.locator("#badge")).to_have_text("Đã kết nối",timeout=16000)
        page.locator("#start").tap()
        expect(page.locator("#badge")).to_have_text("Đã ngắt")
        page.goto(link.split("#")[0])
        page.reload()
        expect(page.locator("#start")).to_be_disabled()
        assert not errors, errors
        print("PASS mobile layout, stereo Web Audio, gain, buffer, Wi-Fi recovery, stop and missing key")
        browser.close()
finally:
    host.communicate("\n", timeout=10)
    assert host.returncode == 0

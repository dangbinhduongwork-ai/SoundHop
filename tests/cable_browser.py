"""Local integration test, opt-in when VB-CABLE is installed. No physical speakers."""
from pathlib import Path
from subprocess import Popen, PIPE
from playwright.sync_api import sync_playwright, expect

root = Path(__file__).resolve().parents[1]
dll = root / "tests/bin/Release/net10.0-windows/Checks.dll"
host = Popen(["dotnet", str(dll), "--serve-cable"], stdin=PIPE, stdout=PIPE, text=True)
try:
    link = host.stdout.readline().strip()
    assert link.startswith("http://127.0.0.1:")
    with sync_playwright() as p:
        browser = p.chromium.launch(channel="chrome", headless=True)
        page = browser.new_page(viewport={"width":390, "height":844}, is_mobile=True, has_touch=True)
        # Measure without ever returning raw audio to the test or saving audio to disk.
        page.add_init_script("""window.results = [0,0,0,0,0];
        const start = AudioBufferSourceNode.prototype.start;
        AudioBufferSourceNode.prototype.start = function(...args) {
          const offset = results[4];
          for (let side=0;side<2;side++) {
            const channel = this.buffer.getChannelData(side);
            for (const [index,hz] of [[0,440],[1,880]]) {
              let x=0,y=0;
              for (let i=0;i<channel.length;i++) {
                const a=(offset+i)*2*Math.PI*hz/48000;
                x+=channel[i]*Math.cos(a);
                y+=channel[i]*Math.sin(a);
              }
              results[side*2+index]+= Math.hypot(x,y);
            }
          }
          results[4]+=this.buffer.length;
          return start.apply(this,args);
        };""")
        page.goto(link)
        page.locator('#start').tap()
        expect(page.locator('#badge')).to_have_text('Đã kết nối')
        page.wait_for_timeout(3100)
        host.stdin.write("tone\n")
        host.stdin.flush()
        expect(page.locator('#heading')).to_have_text("Đang nghe")
        page.wait_for_timeout(500)
        ll, lr, rl, rr, frames = page.evaluate("results")
        print(f"Web Audio L440={ll:.2f} L880={lr:.2f} R440={rl:.2f} R880={rr:.2f} frames={frames}")
        assert ll > 100 and rr > 100 and ll > lr * 4 and rr > rl * 4
        page.locator('#start').tap()
        browser.close()
        print("PASS Windows VB-CABLE to WASAPI to Kestrel to WebSocket to browser stereo")
finally:
    host.communicate("\n", timeout=10)
    assert host.returncode == 0

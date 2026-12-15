"""Decode QR data independently, including the WPF-rendered code after session expiry."""
from pathlib import Path
import re
import subprocess
import cv2
import numpy as np

root = Path(__file__).resolve().parents[1]
out = root / "out"
out.mkdir(exist_ok=True)
raw = out / "qr.gray"
subprocess.run(["dotnet", str(root / "tests/bin/Release/net10.0-windows/Checks.dll"), "--qr", str(raw)], check=True)
matrix = np.fromfile(raw, np.uint8).reshape((41, 41))
detector = cv2.QRCodeDetector()
text = detector.detectAndDecode(cv2.resize(matrix, (205, 205), interpolation=cv2.INTER_NEAREST))[0]
assert text == "http://192.168.123.254:65535/#0123456789abcdef0123456789abcdef"
rendered = detector.detectAndDecode(cv2.imread(str(out / "pair.png")))[0]
assert re.fullmatch(r"http://127\.0\.0\.1:[0-9]{1,5}/#[0-9a-f]{32}", rendered)
print("PASS independent decoding of raw QR and rendered window")

'use strict';
(() => {
  const byId = id => document.getElementById(id);
  const button = byId('start'), label = byId('label'), volume = byId('volume'), buffer = byId('buffer');
  const key = location.hash.slice(1);
  const wave = byId('wave').getContext('2d');
  let ctx, gain, ws, timer, heartbeat, requested = false, connected = false;
  let retry = 0, nextTime = 0, lastSound = 0, lastPacket = 0, lastMessage = '';
  let interrupted = false, peak = 0, skipping = false;
  const levels = Array(65).fill(0);

  function show(badge, title, message, action, stop = false) {
    byId('badge').textContent = badge;
    byId('heading').textContent = title;
    byId('message').textContent = lastMessage = message;
    label.textContent = action;
    button.classList.toggle('stop', stop);
    document.body.classList.toggle('live', connected && !interrupted);
  }

  function setGain() {
    byId('percent').textContent = volume.value + '%';
    if (gain) gain.gain.setTargetAtTime(Number(volume.value) / 100, ctx.currentTime, .012);
  }
  volume.oninput = setGain;
  function clearSchedule() {
    if (gain) gain.disconnect();
    gain = ctx.createGain();
    gain.gain.value = Number(volume.value) / 100;
    gain.connect(ctx.destination);
    nextTime = 0;
    skipping = false;
  }
  buffer.onchange = () => { if (ctx) clearSchedule(); };

  function enqueue(data) {
    if (!connected || ctx.state !== 'running' || !data.byteLength || data.byteLength % 4) return;
    const now = ctx.currentTime, target = Number(buffer.value) / 1000;
    // TCP can deliver a burst of old packets after a Wi-Fi hiccup. Cap the
    // scheduled audio and wait for the queue to drain rather than accumulating lag.
    if (nextTime - now > target + .10) skipping = true;
    if (skipping && nextTime - now > target) return;
    skipping = false;
    const pcm = new Int16Array(data);
    const audio = ctx.createBuffer(2, pcm.length / 2, 48000);
    const left = audio.getChannelData(0), right = audio.getChannelData(1);
    let max = 0;
    for (let i = 0; i < left.length; i++) {
      left[i] = pcm[i * 2] / 32768;
      right[i] = pcm[i * 2 + 1] / 32768;
      max = Math.max(max, Math.abs(left[i]), Math.abs(right[i]));
    }
    peak = Math.max(max, peak);
    if (max > .0003) lastSound = performance.now();
    const node = ctx.createBufferSource();
    node.buffer = audio;
    node.connect(gain);
    if (nextTime < now + .004) nextTime = now + target;
    node.start(nextTime);
    nextTime += audio.duration;
  }

  function disconnect() {
    clearInterval(heartbeat);
    clearTimeout(timer);
    if (ws) {
      const old = ws;
      ws = null;
      old.onclose = old.onmessage = old.onopen = null;
      old.close();
    }
    connected = false;
    if (ctx) clearSchedule();
  }

  function end(hint = 'Bấm bên dưới để kết nối lại với PC.') {
    requested = interrupted = false;
    disconnect();
    if (ctx) {
      ctx.onstatechange = null;
      ctx.close().catch(() => {});
      ctx = gain = null;
    }
    show('Đã ngắt', 'Nghe từ PC', hint, 'Nghe lại');
  }

  function retrySoon() {
    disconnect();
    if (!requested) return;
    if (++retry > 10) return end('Kiểm tra Wi-Fi. Nếu PC đã tạo phiên mới, hãy quét lại mã QR.');
    show('Đang nối lại', 'Đang tìm PC', 'Giữ SoundHop mở trên PC và kiểm tra Wi-Fi.', 'Hủy kết nối', true);
    timer = setTimeout(connect, Math.min(500 * retry, 3500));
  }

  function connect() {
    if (!requested) return;
    const socket = ws = new WebSocket('ws://' + location.host + '/listen');
    socket.binaryType = 'arraybuffer';
    timer = setTimeout(retrySoon, 6000);
    socket.onopen = () => socket.send(key);
    socket.onmessage = event => {
      lastPacket = performance.now();
      if (event.data === 'ready') {
        clearTimeout(timer);
        connected = true;
        retry = lastSound = 0;
        updateState();
        heartbeat = setInterval(() => {
          if (performance.now() - lastPacket > 9000) return retrySoon();
          if (socket.readyState === WebSocket.OPEN) socket.send('ping');
        }, 3000);
      } else if (event.data instanceof ArrayBuffer) enqueue(event.data);
    };
    socket.onclose = event => {
      if (event.code === 1008) return end('Mã đã hết hiệu lực. Quét lại mã QR hiện tại trên PC.');
      if (event.code === 4009) {
        if (retry > 0) return retrySoon();
        return end('Đã có máy đang nghe. Ngắt phiên trên máy đó rồi thử lại.');
      }
      retrySoon();
    };
  }

  function updateState() {
    if (!requested || !ctx) return;
    interrupted = ctx.state !== 'running';
    if (interrupted) {
      clearSchedule();
      show('Tạm dừng', 'Âm thanh bị gián đoạn', 'Chạm để tiếp tục phát trong Safari.', 'Tiếp tục nghe');
    } else if (connected) {
      const sound = lastSound > 0 && performance.now() - lastSound < 1600;
      const message = sound ? 'Chọn tai nghe trong Trung tâm điều khiển của iPhone.' :
        'Đã kết nối. Hãy phát nhạc trên PC hoặc kiểm tra nguồn âm.';
      if (lastMessage !== message) show('Đã kết nối', sound ? 'Đang nghe' : 'Chờ âm thanh', message, 'Ngắt kết nối', true);
    }
  }

  button.onclick = async () => {
    if (requested && !interrupted) return end();
    try {
      // Resume in the tap handler itself. iOS requires a user gesture.
      if (!ctx) {
        const Audio = window.AudioContext || window.webkitAudioContext;
        ctx = new Audio({latencyHint:'interactive'});
        clearSchedule();
        ctx.onstatechange = updateState;
      }
      const audio = ctx;
      await audio.resume();
      if (audio !== ctx) return;
      interrupted = false;
      if (requested) { clearSchedule(); return updateState(); }
      requested = true;
      retry = 0;
      show('Đang kết nối', 'Đang tìm PC', 'Đang mở luồng âm thanh trong mạng nội bộ.', 'Hủy kết nối', true);
      connect();
    } catch { end('Safari chưa thể phát âm thanh. Mở trực tiếp liên kết trong Safari rồi thử lại.'); }
  };

  function draw() {
    levels.shift();
    levels.push(Math.min(1, Math.sqrt(peak) * 1.7));
    peak = 0;
    wave.clearRect(0, 0, 650, 68);
    wave.lineWidth = 5;
    wave.lineCap = 'round';
    levels.forEach((value, i) => {
      const h = 1 + value * 30;
      wave.beginPath();
      wave.strokeStyle = value > .01 ? '#7af2c6' : '#425465';
      wave.moveTo(i * 10 + 5, 34-h);
      wave.lineTo(i * 10 + 5, 34+h);
      wave.stroke();
    });
  }
  draw();
  setInterval(() => { if (!document.hidden && (requested || levels.some(Boolean))) draw(); }, 50);
  setInterval(() => { if (connected && !interrupted) updateState(); }, 400);
  window.addEventListener('offline', () => { if (requested) retrySoon(); });
  window.addEventListener('online', () => { if (requested && !ws) { clearTimeout(timer); connect(); } });
  window.addEventListener('pagehide', () => end());
  document.addEventListener('visibilitychange', () => {
    if (!document.hidden && requested) {
      if (connected && performance.now() - lastPacket > 9000) retrySoon();
      updateState();
    }
  });
  if (!/^[a-f0-9]{32}$/.test(key)) {
    button.disabled = true;
    show('Thiếu mã', 'Quét lại mã QR', 'Dùng Camera quét toàn bộ mã do SoundHop trên PC hiển thị.', 'Chưa có mã phiên');
  }
})();

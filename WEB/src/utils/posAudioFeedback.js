/**
 * Web Audio API POS Feedback & Optional Vietnamese TTS (Benchmark B4, ERP-SPEC-002 §11.4).
 * Không tải file MP3 ngoài mạng; hoạt động offline 100% và xử lý an toàn trường hợp AudioContext bị chặn.
 */

let sharedAudioCtx = null;

function getAudioContext() {
  if (typeof window === 'undefined') return null;
  const Ctx = window.AudioContext || window.webkitAudioContext;
  if (!Ctx) return null;
  if (!sharedAudioCtx) {
    try {
      sharedAudioCtx = new Ctx();
    } catch {
      return null;
    }
  }
  if (sharedAudioCtx.state === 'suspended') {
    sharedAudioCtx.resume().catch(() => {});
  }
  return sharedAudioCtx;
}

export function playScanSuccessBeep(enabled = true) {
  if (!enabled) return;
  const ctx = getAudioContext();
  if (!ctx) return;
  try {
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(1180, ctx.currentTime);
    osc.frequency.exponentialRampToValueAtTime(1520, ctx.currentTime + 0.06);
    gain.gain.setValueAtTime(0.08, ctx.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.09);
    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.start(ctx.currentTime);
    osc.stop(ctx.currentTime + 0.1);
  } catch {
    // Ignore audio errors on headless/restricted browsers
  }
}

export function playScanErrorBuzz(enabled = true) {
  if (!enabled) return;
  const ctx = getAudioContext();
  if (!ctx) return;
  try {
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(220, ctx.currentTime);
    osc.frequency.setValueAtTime(175, ctx.currentTime + 0.09);
    gain.gain.setValueAtTime(0.09, ctx.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.22);
    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.start(ctx.currentTime);
    osc.stop(ctx.currentTime + 0.23);
  } catch {
    // Ignore audio errors
  }
}

export function speakPaymentConfirmed(amountVnd, enabled = false) {
  if (!enabled || typeof window === 'undefined' || !window.speechSynthesis) return;
  try {
    const rounded = Math.round(Math.abs(Number(amountVnd) || 0));
    if (rounded <= 0) return;
    const utterance = new SpeechSynthesisUtterance(
      `Đã thanh toán thành công ${rounded.toLocaleString('vi-VN')} đồng`
    );
    utterance.lang = 'vi-VN';
    utterance.rate = 1.05;
    window.speechSynthesis.cancel();
    window.speechSynthesis.speak(utterance);
  } catch {
    // Ignore TTS failures
  }
}

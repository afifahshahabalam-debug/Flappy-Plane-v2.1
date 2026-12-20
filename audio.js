// audio.js - sound effects made with the Web Audio API (no audio files needed).
const Sfx = {
  ctx: null,
  muted: localStorage.getItem('fp_muted') === '1',

  // Browsers only allow sound after a user action, so this is called on the first click/key.
  unlock() {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
    }
    if (this.ctx.state === 'suspended') this.ctx.resume();
  },

  setMuted(value) {
    this.muted = value;
    localStorage.setItem('fp_muted', value ? '1' : '0');
  },

  // One beep: frequency, length, wave shape, loudness, optional pitch slide and start delay.
  tone(freq, duration, type = 'sine', volume = 0.12, slideTo = null, delay = 0) {
    if (this.muted || !this.ctx) return;
    const t0 = this.ctx.currentTime + delay;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, t0);
    if (slideTo) osc.frequency.exponentialRampToValueAtTime(slideTo, t0 + duration);
    gain.gain.setValueAtTime(volume, t0);
    gain.gain.exponentialRampToValueAtTime(0.0001, t0 + duration);
    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(t0);
    osc.stop(t0 + duration + 0.02);
  },

  // A burst of noise (used for the crash).
  noise(duration, volume = 0.25) {
    if (this.muted || !this.ctx) return;
    const length = Math.floor(this.ctx.sampleRate * duration);
    const buffer = this.ctx.createBuffer(1, length, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < length; i++) data[i] = (Math.random() * 2 - 1) * (1 - i / length);
    const source = this.ctx.createBufferSource();
    const gain = this.ctx.createGain();
    source.buffer = buffer;
    gain.gain.value = volume;
    source.connect(gain);
    gain.connect(this.ctx.destination);
    source.start();
  },

  flap()  { this.tone(420, 0.09, 'triangle', 0.1, 650); },
  score() { this.tone(880, 0.08, 'square', 0.06); this.tone(1320, 0.12, 'square', 0.06, null, 0.08); },
  crash() { this.noise(0.4, 0.3); this.tone(180, 0.4, 'sawtooth', 0.12, 40); },
  beep(isFinal) { this.tone(isFinal ? 880 : 440, isFinal ? 0.35 : 0.15, 'square', 0.08); },
  win()   { [523, 659, 784, 1047].forEach((f, i) => this.tone(f, 0.18, 'triangle', 0.12, null, i * 0.13)); },
  lose()  { [392, 330, 262].forEach((f, i) => this.tone(f, 0.25, 'triangle', 0.12, null, i * 0.18)); }
};

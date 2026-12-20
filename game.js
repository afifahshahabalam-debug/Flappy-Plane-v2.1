// game.js - the game engine: drawing, physics, obstacles, scoring and collisions.
// It knows nothing about the server. screens.js connects it to the rest of the app.

// ---------------------------------------------------------------------------
// Small helpers
// ---------------------------------------------------------------------------

// Seeded random numbers: the same seed always gives the same sequence.
// This is how both players in a match get exactly the same obstacles.
function mulberry32(seed) {
  let a = seed | 0;
  return function () {
    a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function clamp(value, min, max) {
  return Math.min(max, Math.max(min, value));
}

// Makes a canvas sharp on high-resolution screens and returns its 2D context.
function setupHiDpi(canvas, width, height) {
  const dpr = Math.min(window.devicePixelRatio || 1, 2);
  canvas.width = Math.round(width * dpr);
  canvas.height = Math.round(height * dpr);
  const ctx = canvas.getContext('2d');
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  return ctx;
}

// ---------------------------------------------------------------------------
// Drawing the plane (used for the player, the ghost and the home screen)
// ---------------------------------------------------------------------------
// angle = tilt in radians, propAngle = how far the propeller has turned.
function drawPlane(ctx, x, y, angle, propAngle, style) {
  const s = style || {};
  const alpha = s.alpha === undefined ? 1 : s.alpha;
  const body = s.body || '#ffffff';
  const wing = s.wing || '#e74c3c';
  const scale = s.scale || 1;

  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(angle);
  ctx.scale(scale, scale);
  ctx.globalAlpha = alpha;

  // tail fin
  ctx.fillStyle = wing;
  ctx.beginPath();
  ctx.moveTo(-20, -2);
  ctx.lineTo(-31, -17);
  ctx.lineTo(-22, -17);
  ctx.lineTo(-11, -2);
  ctx.closePath();
  ctx.fill();

  // fuselage
  ctx.fillStyle = body;
  ctx.strokeStyle = 'rgba(0,0,0,0.25)';
  ctx.lineWidth = 1.5;
  ctx.beginPath();
  ctx.ellipse(0, 0, 25, 10, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.stroke();

  // cockpit window
  ctx.fillStyle = '#9fdcff';
  ctx.beginPath();
  ctx.ellipse(5, -4, 6, 4, 0, 0, Math.PI * 2);
  ctx.fill();

  // wing (side view)
  ctx.fillStyle = wing;
  ctx.beginPath();
  ctx.moveTo(-6, 2);
  ctx.lineTo(8, 2);
  ctx.lineTo(1, 17);
  ctx.lineTo(-11, 17);
  ctx.closePath();
  ctx.fill();

  // nose and spinning propeller: the blade's height follows sin(), so it looks like it turns
  ctx.fillStyle = '#555';
  ctx.beginPath();
  ctx.ellipse(25, 0, 3, 3, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = 'rgba(255,255,255,0.18)';           // blur disc
  ctx.beginPath();
  ctx.ellipse(27, 0, 3, 14, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = 'rgba(50,50,50,0.75)';              // the blade
  ctx.beginPath();
  ctx.ellipse(27, 0, 2.5, Math.max(2, 14 * Math.abs(Math.sin(propAngle))), 0, 0, Math.PI * 2);
  ctx.fill();

  ctx.restore();
}

// ---------------------------------------------------------------------------
// Sky: gradient, sun, hills and parallax clouds (clouds on different layers move at different speeds)
// ---------------------------------------------------------------------------
class Sky {
  constructor(width, height, groundHeight) {
    this.w = width;
    this.h = height;
    this.groundH = groundHeight;
    this.hillShift = 0;
    this.clouds = [];
    for (let i = 0; i < 9; i++) {
      const layer = i % 3;                 // 0 = far (small, slow) ... 2 = near (big, fast)
      this.clouds.push({
        x: Math.random() * width,
        y: 25 + Math.random() * (height - groundHeight) * 0.5,
        scale: 0.5 + layer * 0.3 + Math.random() * 0.2,
        layer: layer
      });
    }
  }

  update(dt, worldSpeed) {
    const drift = [8, 18, 32];             // slow drift even when the world is standing still
    for (const c of this.clouds) {
      c.x -= (drift[c.layer] + worldSpeed * (0.05 + c.layer * 0.07)) * dt;
      if (c.x < -140) {
        c.x = this.w + 40 + Math.random() * 80;
        c.y = 25 + Math.random() * (this.h - this.groundH) * 0.5;
      }
    }
    this.hillShift += worldSpeed * dt;
  }

  draw(ctx) {
    // sky gradient
    const g = ctx.createLinearGradient(0, 0, 0, this.h);
    g.addColorStop(0, '#3fa0e6');
    g.addColorStop(1, '#d5f0ff');
    ctx.fillStyle = g;
    ctx.fillRect(0, 0, this.w, this.h);

    // sun
    ctx.fillStyle = 'rgba(255,244,180,0.35)';
    ctx.beginPath();
    ctx.arc(this.w * 0.8, this.h * 0.14, 52, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = '#fff3b0';
    ctx.beginPath();
    ctx.arc(this.w * 0.8, this.h * 0.14, 34, 0, Math.PI * 2);
    ctx.fill();

    // two layers of hills (far hills move slower)
    this.drawHills(ctx, '#a6d8b5', 46, 300, this.hillShift * 0.10, 40);
    this.drawHills(ctx, '#7cc08f', 34, 200, this.hillShift * 0.22, 0);

    // clouds, far layer first
    for (let layer = 0; layer < 3; layer++) {
      for (const c of this.clouds) {
        if (c.layer === layer) this.drawCloud(ctx, c);
      }
    }
  }

  drawHills(ctx, color, amplitude, wavelength, shift, lift) {
    const base = this.h - this.groundH - lift;
    ctx.fillStyle = color;
    ctx.beginPath();
    ctx.moveTo(0, this.h);
    for (let x = 0; x <= this.w + 8; x += 8) {
      const wave = 0.5 + 0.5 * Math.sin(((x + shift) / wavelength) * Math.PI * 2);
      ctx.lineTo(x, base - amplitude * wave);
    }
    ctx.lineTo(this.w, this.h);
    ctx.closePath();
    ctx.fill();
  }

  drawCloud(ctx, c) {
    const s = c.scale;
    ctx.save();
    ctx.globalAlpha = 0.5 + c.layer * 0.18;
    ctx.fillStyle = '#ffffff';
    ctx.beginPath();
    ctx.arc(c.x, c.y, 18 * s, 0, Math.PI * 2);
    ctx.arc(c.x + 22 * s, c.y - 8 * s, 23 * s, 0, Math.PI * 2);
    ctx.arc(c.x + 46 * s, c.y, 17 * s, 0, Math.PI * 2);
    ctx.arc(c.x + 22 * s, c.y + 6 * s, 19 * s, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();
  }
}

// ---------------------------------------------------------------------------
// Little animated banner for the home screen
// ---------------------------------------------------------------------------
class HomeScene {
  constructor(canvas) {
    this.ctx = setupHiDpi(canvas, 480, 200);
    this.sky = new Sky(480, 200, 0);
    this.t = 0;
    this.prop = 0;
    this.running = false;
    this.last = 0;
    this.tick = this.tick.bind(this);
  }

  start() {
    if (this.running) return;
    this.running = true;
    this.last = performance.now();
    requestAnimationFrame(this.tick);
  }

  stop() {
    this.running = false;
  }

  tick(ts) {
    if (!this.running) return;
    const dt = Math.min(0.05, (ts - this.last) / 1000) || 0;
    this.last = ts;
    this.t += dt;
    this.prop += dt * 40;

    this.sky.update(dt, 80);
    this.sky.draw(this.ctx);
    const y = 100 + Math.sin(this.t * 2) * 10;
    drawPlane(this.ctx, 240, y, Math.sin(this.t * 2) * 0.12, this.prop, { scale: 2 });
    requestAnimationFrame(this.tick);
  }
}

// ---------------------------------------------------------------------------
// The game itself
// ---------------------------------------------------------------------------
// States:  'idle' -> reset() -> 'ready' (plane hovers) -> begin() -> 'playing' -> crash -> 'crashed'
// Callbacks set by the app:  onFlap(), onScore(score), onCrash({score, survivalMs}), onAfterCrash({score, survivalMs})
class FlappyGame {
  constructor(canvas) {
    this.canvas = canvas;
    this.W = Config.W;
    this.H = Config.H;
    this.ctx = setupHiDpi(canvas, this.W, this.H);
    this.sky = new Sky(this.W, this.H, Config.GROUND_H);

    this.onFlap = () => {};
    this.onScore = () => {};
    this.onCrash = () => {};
    this.onAfterCrash = () => {};

    this.state = 'idle';
    this.running = false;
    this.lastTs = 0;
    this.ghost = { visible: false, y: this.H / 2, target: this.H / 2, name: '' };
    this.tick = this.tick.bind(this);

    this.reset(1);      // build a first scene so there is something to draw
    this.stop();
    this.state = 'idle';
  }

  // ---------- public controls ----------

  // Prepares a fresh game. The same seed always makes the same towers.
  reset(seed) {
    this.rng = mulberry32(seed);
    this.plane = { x: Config.PLANE_X, y: this.H / 2, vy: 0, angle: 0 };
    this.obstacles = [];
    this.nextIndex = 0;          // how many towers have been created so far
    this.lastCenter = null;
    this.scroll = 0;             // how far the world has moved
    this.score = 0;
    this.time = 0;
    this.propAngle = 0;
    this.shake = 0;
    this.pop = 0;
    this.crashTimer = 0;
    this.afterCrashFired = false;
    this.startTs = 0;
    this.survivalMs = 0;
    this.ghost.y = this.H / 2;
    this.ghost.target = this.H / 2;
    this.state = 'ready';
    this.fillObstacles();
    this.start();
  }

  // Ready -> playing (single player: first tap; multiplayer: after the server says GameStart).
  begin() {
    if (this.state !== 'ready') return;
    this.state = 'playing';
    this.startTs = performance.now();
    this.plane.vy = 0;
  }

  flap() {
    if (this.state !== 'playing') return;
    this.plane.vy = Config.FLAP_V;
    this.onFlap();
  }

  setGhost(visible, name) {
    this.ghost.visible = visible;
    if (name !== undefined) this.ghost.name = name;
  }

  setGhostY(y) {
    this.ghost.target = clamp(y, 0, this.H);
  }

  start() {
    if (this.running) return;
    this.running = true;
    this.lastTs = performance.now();
    requestAnimationFrame(this.tick);
  }

  stop() {
    this.running = false;
  }

  // Current scroll speed: slowly gets faster with the score.
  speed() {
    return Math.min(Config.MAX_SPEED, Config.BASE_SPEED + this.score * Config.SPEED_PER_SCORE);
  }

  // ---------- obstacles ----------

  // Create towers until there are enough to fill the screen.
  fillObstacles() {
    while (Config.FIRST_X + this.nextIndex * Config.SPACING - this.scroll < this.W + 150) {
      this.addObstacle();
    }
  }

  // Tower number k. Everything about it comes from the seeded random generator,
  // and we call it exactly once per tower, so every player sees the same towers.
  addObstacle() {
    const k = this.nextIndex++;
    const gap = Math.max(Config.MIN_GAP, Config.START_GAP - k * Config.GAP_SHRINK);
    const minCenter = Config.TOP_MARGIN + gap / 2;
    const maxCenter = this.H - Config.GROUND_H - Config.BOTTOM_MARGIN - gap / 2;

    if (this.lastCenter === null) this.lastCenter = (minCenter + maxCenter) / 2;

    // The opening may only move a limited distance, so the course is always possible to fly.
    let center = this.lastCenter + (this.rng() * 2 - 1) * Config.MAX_SHIFT;
    center = clamp(center, minCenter, maxCenter);
    this.lastCenter = center;

    this.obstacles.push({
      x: Config.FIRST_X + k * Config.SPACING,   // position in world coordinates
      gapTop: center - gap / 2,
      gapBottom: center + gap / 2,
      passed: false
    });
  }

  // ---------- the loop ----------

  tick(ts) {
    if (!this.running) return;
    const dt = Math.min(0.05, (ts - this.lastTs) / 1000) || 0;
    this.lastTs = ts;
    this.update(dt);
    this.draw();
    requestAnimationFrame(this.tick);
  }

  update(dt) {
    this.time += dt;
    const worldSpeed = this.state === 'playing' ? this.speed() : (this.state === 'ready' ? 40 : 0);

    this.sky.update(dt, worldSpeed);
    this.propAngle += dt * (this.state === 'crashed' ? 4 : 45);
    if (this.shake > 0) this.shake = Math.max(0, this.shake - dt);
    if (this.pop > 0) this.pop = Math.max(0, this.pop - dt);

    // the faint "ghost" plane glides toward the last position we heard from the opponent
    this.ghost.y += (this.ghost.target - this.ghost.y) * Math.min(1, dt * 12);

    if (this.state === 'ready') {
      this.plane.y = this.H / 2 + Math.sin(this.time * 3) * 8;
      this.plane.angle = 0;
    } else if (this.state === 'playing') {
      this.updatePlaying(dt);
    } else if (this.state === 'crashed') {
      this.updateCrashed(dt);
    }
  }

  updatePlaying(dt) {
    const p = this.plane;
    p.vy += Config.GRAVITY * dt;
    p.y += p.vy * dt;
    p.angle = clamp(p.vy * 0.0018, -0.45, 1.0);       // the plane tilts with its vertical speed

    this.scroll += this.speed() * dt;
    this.fillObstacles();
    while (this.obstacles.length > 0 &&
           this.obstacles[0].x - this.scroll < -Config.OB_W - 20) {
      this.obstacles.shift();
    }

    // scoring: a tower counts once it is completely behind the plane
    for (const ob of this.obstacles) {
      const rightEdge = ob.x - this.scroll + Config.OB_W;
      if (!ob.passed && rightEdge < p.x - Config.PLANE_R) {
        ob.passed = true;
        this.score++;
        this.pop = 0.3;
        this.onScore(this.score);
      }
    }

    if (this.hitsSomething()) this.crash();
  }

  hitsSomething() {
    const p = this.plane;
    const r = Config.PLANE_R;

    if (p.y - r <= 0) return true;                               // ceiling
    if (p.y + r >= this.H - Config.GROUND_H) return true;       // ground

    for (const ob of this.obstacles) {
      const left = ob.x - this.scroll;
      const right = left + Config.OB_W;
      const overlapsTower = p.x + r > left && p.x - r < right;
      if (overlapsTower && (p.y - r < ob.gapTop || p.y + r > ob.gapBottom)) return true;
    }
    return false;
  }

  crash() {
    this.state = 'crashed';
    this.survivalMs = Math.round(performance.now() - this.startTs);
    this.shake = 0.45;
    this.plane.vy = -120;
    this.crashTimer = 0;
    this.onCrash({ score: this.score, survivalMs: this.survivalMs });
  }

  // After a crash the plane tumbles to the ground; then we tell the app (once).
  updateCrashed(dt) {
    const p = this.plane;
    p.vy += Config.GRAVITY * dt;
    p.y = Math.min(p.y + p.vy * dt, this.H - Config.GROUND_H - Config.PLANE_R);
    p.angle = Math.min(p.angle + dt * 4, 1.4);

    this.crashTimer += dt;
    if (this.crashTimer >= 0.8 && !this.afterCrashFired) {
      this.afterCrashFired = true;
      this.onAfterCrash({ score: this.score, survivalMs: this.survivalMs });
    }
  }

  // ---------- drawing ----------

  draw() {
    const ctx = this.ctx;
    ctx.save();

    ctx.fillStyle = '#bfe9ff';                    // fills the edges while the screen shakes
    ctx.fillRect(0, 0, this.W, this.H);

    if (this.shake > 0) {
      const amount = (this.shake / 0.45) * 12;
      ctx.translate((Math.random() - 0.5) * amount * 2, (Math.random() - 0.5) * amount * 2);
    }

    this.sky.draw(ctx);
    this.drawObstacles(ctx);
    this.drawGround(ctx);

    if (this.ghost.visible) this.drawGhost(ctx);

    drawPlane(ctx, this.plane.x, this.plane.y, this.plane.angle, this.propAngle,
              { body: '#ffffff', wing: '#e74c3c' });

    this.drawScore(ctx);
    ctx.restore();
  }

  drawObstacles(ctx) {
    for (const ob of this.obstacles) {
      const x = Math.round(ob.x - this.scroll);
      if (x > this.W + 10 || x < -Config.OB_W - 10) continue;
      this.drawTower(ctx, x, 0, ob.gapTop, true);
      this.drawTower(ctx, x, ob.gapBottom, this.H - Config.GROUND_H - ob.gapBottom, false);
    }
  }

  // A tower with lit windows and a cap on the end that faces the gap.
  drawTower(ctx, x, y, h, capAtBottom) {
    if (h <= 0) return;
    const w = Config.OB_W;

    const g = ctx.createLinearGradient(x, 0, x + w, 0);
    g.addColorStop(0, '#3b556e');
    g.addColorStop(0.5, '#527595');
    g.addColorStop(1, '#34495e');
    ctx.fillStyle = g;
    ctx.fillRect(x, y, w, h);

    ctx.fillStyle = 'rgba(255,236,150,0.7)';
    for (let wy = y + 14; wy < y + h - 24; wy += 26) {
      for (let wx = x + 12; wx < x + w - 14; wx += 20) {
        ctx.fillRect(wx, wy, 8, 12);
      }
    }

    ctx.fillStyle = '#2c3e50';
    const capY = capAtBottom ? y + h - 14 : y;
    ctx.fillRect(x - 5, capY, w + 10, 14);
  }

  drawGround(ctx) {
    const gy = this.H - Config.GROUND_H;
    ctx.fillStyle = '#d9b26f';
    ctx.fillRect(0, gy, this.W, Config.GROUND_H);
    ctx.fillStyle = '#6fbf4a';
    ctx.fillRect(0, gy, this.W, 14);

    ctx.fillStyle = 'rgba(0,0,0,0.08)';
    const offset = -(this.scroll % 40);
    for (let x = offset; x < this.W; x += 40) {
      ctx.fillRect(x, gy + 14, 20, Config.GROUND_H - 14);
    }
  }

  drawGhost(ctx) {
    const g = this.ghost;
    const angle = clamp((g.target - g.y) * 0.01, -0.4, 0.8);
    drawPlane(ctx, this.plane.x, g.y, angle, this.propAngle,
              { alpha: 0.32, body: '#ffd29a', wing: '#d35400' });

    if (g.name) {
      ctx.save();
      ctx.globalAlpha = 0.6;
      ctx.fillStyle = '#ffffff';
      ctx.strokeStyle = 'rgba(0,0,0,0.5)';
      ctx.lineWidth = 3;
      ctx.font = 'bold 12px system-ui, sans-serif';
      ctx.textAlign = 'center';
      ctx.strokeText(g.name, this.plane.x, g.y - 24);
      ctx.fillText(g.name, this.plane.x, g.y - 24);
      ctx.restore();
    }
  }

  // Big score in the middle of the sky; it "pops" (grows, then shrinks back) after each point.
  drawScore(ctx) {
    const scale = 1 + this.pop * 1.4;
    ctx.save();
    ctx.translate(this.W / 2, 90);
    ctx.scale(scale, scale);
    ctx.font = 'bold 58px system-ui, sans-serif';
    ctx.textAlign = 'center';
    ctx.lineWidth = 7;
    ctx.strokeStyle = 'rgba(0,0,0,0.45)';
    ctx.strokeText(String(this.score), 0, 0);
    ctx.fillStyle = '#ffffff';
    ctx.fillText(String(this.score), 0, 0);
    ctx.restore();
  }
}

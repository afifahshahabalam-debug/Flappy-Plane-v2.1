// screens.js - the "app": moves between screens, talks to the API and the hub,
// and connects the game engine (game.js) to everything else.

const $ = (id) => document.getElementById(id);

const App = {
  user: null,            // username of the player in this browser tab
  game: null,            // FlappyGame
  home: null,            // HomeScene
  mode: 'single',        // 'single' or 'multi'
  screen: 'home',
  pending: null,         // what to do after registering
  match: null,           // { matchId, opponent, oppScore, oppDone } during a two-player match
  posTimer: null,        // sends our plane's Y position about 10 times a second
  pendingSubmit: null,   // the single-player score being saved
  best: 0,
  lb: { board: 'global', sort: 'score', query: '', searchTimer: null },
  hist: { user: null, position: 0 },
  toastTimer: null,

  // =========================================================================
  // Start-up
  // =========================================================================
  async init() {
    this.buildTeamFooter();
    this.game = new FlappyGame($('gameCanvas'));
    this.home = new HomeScene($('homeCanvas'));
    this.wireGameCallbacks();
    this.bindUi();
    this.bindNet();
    this.updateMuteButton();

    // Each browser TAB remembers its own player (sessionStorage), so two tabs can be two players.
    const saved = sessionStorage.getItem('fp_user');
    if (saved) {
      try {
        const player = await Api.getPlayer(saved);
        await this.setUser(player.username);
      } catch (e) {
        sessionStorage.removeItem('fp_user');
      }
    }
    this.show('home');
  },

  buildTeamFooter() {
    $('courseLine').textContent = Config.COURSE;
    const box = $('teamFooter');
    for (const member of Config.TEAM) {
      const line = document.createElement('div');
      line.className = 'member';
      line.textContent = member.name + ' (' + member.role + ') - ' + member.id;
      box.appendChild(line);
    }
  },

  bindUi() {
    // unlock sound on the first click / key press
    const unlock = () => Sfx.unlock();
    document.addEventListener('pointerdown', unlock);
    document.addEventListener('keydown', unlock);

    // top bar
    $('muteBtn').onclick = () => { Sfx.setMuted(!Sfx.muted); this.updateMuteButton(); Sfx.unlock(); };
    $('userChip').onclick = () => this.openProfile();
    Net.onStatus = (status) => this.setNetStatus(status);

    // home
    $('btnSingle').onclick = () => this.openSingle();
    $('btnMulti').onclick = () => this.startMatch();
    $('btnLeaderboard').onclick = () => this.show('leaderboard');
    $('btnProfile').onclick = () => this.openProfile();
    $('btnSwitch').onclick = () => this.switchPlayer();

    // register
    $('btnRegister').onclick = () => this.doRegister(false);
    $('btnContinue').onclick = () => this.doRegister(true);
    $('btnRegBack').onclick = () => { this.pending = null; this.show('home'); };
    $('regName').addEventListener('keydown', (e) => { if (e.key === 'Enter') this.doRegister(false); });

    // single player
    $('btnStartSingle').onclick = () => this.startSingleFlight();
    $('btnSingleBack').onclick = () => this.show('home');

    // matchmaking
    $('btnCancelMatch').onclick = () => this.cancelMatch();

    // game
    $('btnQuit').onclick = () => this.quitGame();
    $('gameWrap').addEventListener('pointerdown', (e) => { e.preventDefault(); this.handleInput(); });
    document.addEventListener('keydown', (e) => {
      if (this.screen !== 'game') return;
      if (e.code === 'Space' || e.code === 'ArrowUp' || e.code === 'KeyW') {
        e.preventDefault();
        if (!e.repeat) this.handleInput();
      }
    });

    // leaderboard
    for (const button of $('lbBoardTabs').querySelectorAll('button')) {
      button.onclick = () => this.lbSwitchBoard(button.dataset.board);
    }
    $('lbSearch').addEventListener('input', () => {
      clearTimeout(this.lb.searchTimer);
      this.lb.searchTimer = setTimeout(() => { this.lb.query = $('lbSearch').value.trim(); this.lbLoad(); }, 250);
    });
    $('lbMyRank').onclick = () => this.lbMyRank();
    $('btnLbBack').onclick = () => this.show('home');

    // profile / history
    $('histPrev').onclick = () => this.loadHistory(this.hist.position - 1);
    $('histNext').onclick = () => this.loadHistory(this.hist.position + 1);
    $('btnProfBack').onclick = () => this.show('home');
  },

  // Connect the engine's events to sounds, the network and the screens.
  wireGameCallbacks() {
    this.game.onFlap = () => Sfx.flap();
    this.game.onScore = (score) => {
      Sfx.score();
      if (this.mode === 'multi') Net.sendScore(score);
    };
    this.game.onCrash = (result) => this.handleCrash(result);
    this.game.onAfterCrash = (result) => this.handleAfterCrash(result);
  },

  // =========================================================================
  // Small helpers
  // =========================================================================
  show(name) {
    const previous = this.screen;
    if (previous === 'game' && name !== 'game') this.stopGameActivity();
    if (previous === 'home' && name !== 'home') this.home.stop();

    for (const section of document.querySelectorAll('.screen')) {
      section.classList.toggle('active', section.id === 'screen-' + name);
    }
    this.screen = name;
    window.scrollTo(0, 0);
    if (document.activeElement) document.activeElement.blur();

    if (name === 'home') this.home.start();
    if (name === 'leaderboard') this.lbEnter();
    if (name === 'register') { $('regError').textContent = ''; $('regName').value = localStorage.getItem('fp_last_user') || ''; }
  },

  toast(message) {
    const el = $('toast');
    el.textContent = message;
    el.classList.add('show');
    clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => el.classList.remove('show'), 3200);
  },

  setNetStatus(status) {
    $('netStatus').className = 'net ' + status;
    $('netText').textContent = status;
  },

  updateMuteButton() {
    $('muteBtn').textContent = Sfx.muted ? 'Sound: Off' : 'Sound: On';
  },

  updateUserChip() {
    const chip = $('userChip');
    chip.classList.toggle('hidden', !this.user);
    chip.textContent = this.user ? 'Pilot: ' + this.user : '';
  },

  formatTime(ms) {
    return (ms / 1000).toFixed(1) + ' s';
  },

  // Screens that need a player send you to Register first, then continue with "next".
  requireUser(next) {
    if (this.user) return true;
    this.pending = next;
    this.show('register');
    return false;
  },

  async setUser(username) {
    this.user = username;
    sessionStorage.setItem('fp_user', username);
    localStorage.setItem('fp_last_user', username);
    this.updateUserChip();
    try {
      await Net.connect(username);
    } catch (e) {
      this.toast('Live features are offline. Single player still works.');
    }
  },

  async switchPlayer() {
    this.user = null;
    sessionStorage.removeItem('fp_user');
    await Net.disconnect();
    this.updateUserChip();
    this.pending = null;
    this.show('register');
  },

  // =========================================================================
  // Register
  // =========================================================================
  async doRegister(existingPlayer) {
    const name = $('regName').value.trim();
    $('regError').textContent = '';
    if (!name) {
      $('regError').textContent = 'Please type a username.';
      return;
    }
    try {
      const player = existingPlayer ? await Api.getPlayer(name) : await Api.register(name);
      await this.setUser(player.username);
      const next = this.pending;
      this.pending = null;
      if (next) next(); else this.show('home');
    } catch (e) {
      $('regError').textContent = e.message;
    }
  },

  // =========================================================================
  // Single player
  // =========================================================================
  async openSingle() {
    if (!this.requireUser(() => this.openSingle())) return;
    this.mode = 'single';
    $('singleUser').textContent = this.user;
    try {
      const player = await Api.getPlayer(this.user);
      this.best = player.bestScore;
    } catch (e) { /* keep the old value */ }
    $('singleBest').textContent = this.best;
    this.show('single');
  },

  startSingleFlight() {
    this.mode = 'single';
    this.match = null;
    this.show('game');
    this.setHud(this.user, 'Best: ' + this.best);
    this.game.setGhost(false);
    this.game.reset(Math.floor(Math.random() * 2147483646) + 1);
    this.setMessage('Tap, click or press Space to take off');
    this.hideCountdown();
  },

  // =========================================================================
  // Game input and game events
  // =========================================================================
  handleInput() {
    if (this.screen !== 'game') return;
    const game = this.game;

    // In single player the first tap starts the flight.
    if (game.state === 'ready' && this.mode === 'single') {
      game.begin();
      this.setMessage('');
    }
    game.flap();
  },

  setHud(left, right) {
    $('hudLeft').textContent = left;
    $('hudRight').textContent = right;
  },

  setMessage(text) {
    $('gameMsg').textContent = text;
  },

  showCountdown(text) {
    const el = $('countdown');
    el.textContent = text;
    el.classList.remove('hidden', 'pop');
    void el.offsetWidth;            // restart the CSS animation
    el.classList.add('pop');
  },

  hideCountdown() {
    $('countdown').classList.add('hidden');
  },

  stopGameActivity() {
    this.game.stop();
    clearInterval(this.posTimer);
    this.posTimer = null;
    this.hideCountdown();
  },

  // The plane just crashed (called immediately by the engine).
  handleCrash(result) {
    Sfx.crash();
    clearInterval(this.posTimer);
    this.posTimer = null;

    if (this.mode === 'single') {
      // Save the score right away; the result screen waits for it.
      this.pendingSubmit = Api.submitScore(this.user, result.score, result.survivalMs)
        .catch((e) => ({ error: e.message }));
    } else {
      Net.reportGameOver(result.score, result.survivalMs).catch(() => {});
    }
  },

  // The crash animation is over (about 0.8 s later).
  async handleAfterCrash(result) {
    if (this.mode === 'single') {
      const saved = await this.pendingSubmit;
      if (this.screen === 'game') this.showSingleResult(result, saved);
    } else if (this.screen === 'game') {
      this.setMessage('You crashed with ' + result.score + ' points. Waiting for your opponent...');
    }
  },

  async quitGame() {
    if (this.mode === 'multi' && this.match) {
      if (!confirm('Leaving now means you forfeit the match. Leave?')) return;
      // Closing the connection makes the server give the win to the opponent.
      await Net.disconnect();
      try { await Net.connect(this.user); } catch (e) { /* ignore */ }
      this.match = null;
    }
    this.show('home');
  },

  // =========================================================================
  // Result screen
  // =========================================================================
  renderStats(headers, rows) {
    const table = document.createElement('table');
    if (headers) {
      const tr = document.createElement('tr');
      for (const h of headers) {
        const th = document.createElement('th');
        th.textContent = h;
        tr.appendChild(th);
      }
      table.appendChild(tr);
    }
    for (const row of rows) {
      const tr = document.createElement('tr');
      row.forEach((cell, i) => {
        const td = document.createElement('td');
        td.textContent = cell;
        if (i > 0) td.className = 'big';
        tr.appendChild(td);
      });
      table.appendChild(tr);
    }
    const box = $('resStats');
    box.innerHTML = '';
    box.appendChild(table);
  },

  setResultButtons(buttons) {
    const box = $('resButtons');
    box.innerHTML = '';
    for (const b of buttons) {
      const el = document.createElement('button');
      el.className = 'btn ' + (b.primary ? 'primary' : '');
      el.textContent = b.label;
      el.onclick = b.action;
      box.appendChild(el);
    }
  },

  showSingleResult(crash, saved) {
    const failed = saved && saved.error;
    $('resTitle').textContent = !failed && saved.isNewBest ? 'New personal best!' : 'Game over';
    $('resSub').textContent = failed ? 'Could not save your score: ' + saved.error : '';

    if (!failed) this.best = saved.bestScore;
    this.renderStats(null, [
      ['Score', crash.score],
      ['Best score', failed ? '-' : saved.bestScore],
      ['Global rank', !failed && saved.rank ? '#' + saved.rank : '-'],
      ['Flight time', this.formatTime(crash.survivalMs)]
    ]);
    this.setResultButtons([
      { label: 'Fly again', primary: true, action: () => this.startSingleFlight() },
      { label: 'Leaderboard', action: () => this.show('leaderboard') },
      { label: 'Home', action: () => this.show('home') }
    ]);
    this.show('result');
  },

  showMultiResult(r) {
    let title;
    if (r.winner === null || r.winner === undefined) title = 'Draw!';
    else title = r.youWon ? 'You win!' : 'You lose';
    $('resTitle').textContent = title;

    let sub = '';
    if (r.endReason === 'forfeit') {
      sub = r.youWon ? 'Your opponent disconnected - you win by forfeit.' : 'You left the match - forfeit.';
    } else if (r.yourScore === r.opponentScore && r.winner) {
      sub = 'Same score - the longer flight wins.';
    }
    $('resSub').textContent = sub;

    const opponent = this.match ? this.match.opponent : 'Opponent';
    this.renderStats(['', this.user, opponent], [
      ['Score', r.yourScore, r.opponentScore],
      ['Flight time', this.formatTime(r.yourSurvivalMs), this.formatTime(r.opponentSurvivalMs)]
    ]);
    this.setResultButtons([
      { label: 'Find new match', primary: true, action: () => this.startMatch() },
      { label: 'Match history', action: () => this.openProfile() },
      { label: 'Leaderboard', action: () => this.show('leaderboard') },
      { label: 'Home', action: () => this.show('home') }
    ]);

    if (r.youWon) Sfx.win(); else if (r.winner) Sfx.lose();
    this.match = null;
    this.show('result');
  },

  // =========================================================================
  // Two-player matchmaking and live events
  // =========================================================================
  async startMatch() {
    if (!this.requireUser(() => this.startMatch())) return;
    if (!Net.isReady()) {
      try { await Net.connect(this.user); }
      catch (e) { this.toast('Cannot connect to the game server.'); return; }
    }
    this.mode = 'multi';
    this.match = null;
    $('matchStatus').textContent = 'Searching for an opponent...';
    $('matchQueue').textContent = 'Open the game in a second browser window and press Find Match there too.';
    this.show('match');
    try {
      await Net.findMatch();
    } catch (e) {
      this.toast('Could not start matchmaking.');
      this.show('home');
    }
  },

  async cancelMatch() {
    try { await Net.cancelMatch(); } catch (e) { /* ignore */ }
    this.show('home');
  },

  // Every event the server can send, in one place.
  bindNet() {
    Net.on('MatchSearching', (queueSize) => {
      $('matchStatus').textContent = 'Searching for an opponent...';
      $('matchQueue').textContent = 'Players waiting: ' + queueSize;
    });

    Net.on('MatchCancelled', () => {
      if (this.screen === 'match') this.show('home');
    });

    // Both players get the same seed, so they see the same towers.
    Net.on('MatchFound', (matchId, opponent, seed) => {
      this.mode = 'multi';
      this.match = { matchId, opponent, oppScore: 0, oppDone: false };
      this.show('game');
      this.setHud(this.user, opponent + ': 0');
      this.game.setGhost(true, opponent);
      this.game.reset(seed);
      this.setMessage('Matched with ' + opponent + '! Get ready...');
      this.hideCountdown();
    });

    Net.on('Countdown', (value) => {
      this.setMessage('');
      this.showCountdown(String(value));
      Sfx.beep(false);
    });

    Net.on('GameStart', () => {
      if (this.screen !== 'game') return;
      this.showCountdown('GO!');
      setTimeout(() => this.hideCountdown(), 700);
      Sfx.beep(true);
      this.setMessage('');
      this.game.begin();
      // send our plane height about 10 times a second (drawn as a ghost on the other screen)
      clearInterval(this.posTimer);
      this.posTimer = setInterval(() => {
        if (this.game.state === 'playing') Net.sendPosition(Math.round(this.game.plane.y * 10) / 10);
      }, 100);
    });

    Net.on('OpponentScore', (score) => {
      if (!this.match) return;
      this.match.oppScore = score;
      this.setHud(this.user, this.match.opponent + ': ' + score);
    });

    Net.on('OpponentPosition', (y) => this.game.setGhostY(y));

    Net.on('OpponentFinished', (score) => {
      if (!this.match) return;
      this.match.oppDone = true;
      this.match.oppScore = score;
      this.setHud(this.user, this.match.opponent + ': ' + score + ' (crashed)');
      this.game.setGhost(false);
    });

    Net.on('MatchResult', (result) => {
      this.stopGameActivity();
      this.showMultiResult(result);
    });

    Net.on('LeaderboardChanged', () => {
      if (this.screen === 'leaderboard') this.lbLoad();
      if (this.screen === 'profile') this.loadProfile();
    });

    Net.on('ErrorMessage', (message) => {
      this.toast(message);
      if (this.screen === 'match') this.show('home');
    });
  },

  // =========================================================================
  // Leaderboard
  // =========================================================================
  lbEnter() {
    this.lbBuildSortTabs();
    this.lbLoad();
  },

  lbSwitchBoard(board) {
    this.lb.board = board;
    this.lb.sort = board === 'global' ? 'score' : 'wins';
    $('lbRankBanner').classList.add('hidden');
    for (const button of $('lbBoardTabs').querySelectorAll('button')) {
      button.classList.toggle('active', button.dataset.board === board);
    }
    this.lbBuildSortTabs();
    this.lbLoad();
  },

  // The sort tabs differ per board: global (score / name), multiplayer (wins / name).
  lbBuildSortTabs() {
    const options = this.lb.board === 'global'
      ? [['score', 'Top score'], ['name', 'Name A-Z']]
      : [['wins', 'Most wins'], ['name', 'Name A-Z']];

    const box = $('lbSortTabs');
    box.innerHTML = '';
    for (const [key, label] of options) {
      const button = document.createElement('button');
      button.textContent = label;
      button.className = this.lb.sort === key ? 'active' : '';
      button.onclick = () => { this.lb.sort = key; this.lbBuildSortTabs(); this.lbLoad(); };
      box.appendChild(button);
    }
    $('lbScoreHead').textContent = this.lb.board === 'global' ? 'Best score' : 'Wins';
    $('lbExtras').classList.toggle('hidden', this.lb.board !== 'global');
  },

  async lbLoad() {
    const { board, sort, query } = this.lb;
    try {
      const rows = board === 'global' ? await Api.globalBoard(sort, query) : await Api.multiBoard(sort, query);
      this.lbRender(rows);
      if (board === 'global') await this.lbLoadExtras();
    } catch (e) {
      this.toast(e.message);
    }
  },

  lbRender(rows) {
    const body = $('lbBody');
    body.innerHTML = '';
    $('lbEmpty').classList.toggle('hidden', rows.length > 0);

    for (const row of rows) {
      const tr = document.createElement('tr');
      if (this.user && row.username.toLowerCase() === this.user.toLowerCase()) tr.className = 'me';
      for (const text of [row.rank, row.username, row.score]) {
        const td = document.createElement('td');
        td.textContent = text;
        tr.appendChild(td);
      }
      tr.onclick = () => this.openProfile(row.username);    // click a row to see that player's profile
      body.appendChild(tr);
    }
  },

  // Top 5 (priority queue) and the score distribution chart (counting sort).
  async lbLoadExtras() {
    const top = await Api.top(5);
    $('lbTop5').textContent = top.length === 0
      ? 'No scores yet.'
      : top.map((r) => r.rank + '. ' + r.username + ' (' + r.score + ')').join('   ');

    const dist = await Api.distribution();
    const chart = $('distChart');
    chart.innerHTML = '';
    const maxCount = Math.max(1, ...dist.buckets.map((b) => b.count));
    for (const bucket of dist.buckets) {
      const bar = document.createElement('div');
      bar.className = 'bar';
      const fill = document.createElement('div');
      fill.className = 'fill';
      fill.style.height = Math.round((bucket.count / maxCount) * 85) + '%';
      fill.title = bucket.label + ': ' + bucket.count;
      const count = document.createElement('span');
      count.textContent = bucket.count;
      const label = document.createElement('span');
      label.textContent = bucket.label;
      bar.append(count, fill, label);
      chart.appendChild(bar);
    }
    $('distInfo').textContent = dist.totalGames === 0
      ? 'No games played yet.'
      : 'Games: ' + dist.totalGames + ' - lowest ' + dist.min + ' - median ' + dist.median + ' - highest ' + dist.max;
  },

  async lbMyRank() {
    if (!this.requireUser(() => this.show('leaderboard'))) return;
    try {
      const r = await Api.rank(this.user, this.lb.board);
      const banner = $('lbRankBanner');
      banner.classList.remove('hidden');
      const unit = this.lb.board === 'global' ? 'points' : 'wins';
      banner.textContent = r.rank
        ? 'Your rank: #' + r.rank + ' of ' + r.totalPlayers + ' (' + r.score + ' ' + unit + ')'
        : 'You are not on this board yet.';
    } catch (e) {
      this.toast(e.message);
    }
  },

  // =========================================================================
  // Profile and match history
  // =========================================================================
  async openProfile(name) {
    const target = name || this.user;
    if (!target) {
      this.requireUser(() => this.openProfile());
      return;
    }
    this.hist = { user: target, position: 0 };
    this.show('profile');
    await this.loadProfile();
  },

  async loadProfile() {
    try {
      const p = await Api.getPlayer(this.hist.user);
      $('profName').textContent = p.username;
      $('profBest').textContent = p.bestScore;
      $('profGames').textContent = p.gamesPlayed;
      $('profWins').textContent = p.wins;
      $('profLosses').textContent = p.losses;
      const played = p.wins + p.losses;
      $('profWinRate').textContent = played === 0
        ? 'No multiplayer matches yet.'
        : 'Multiplayer win rate: ' + Math.round((p.wins / played) * 100) + '%';
      await this.loadHistory(this.hist.position);
    } catch (e) {
      this.toast(e.message);
    }
  },

  // position 0 = newest match. Previous = newer, Next = older.
  async loadHistory(position) {
    try {
      const h = await Api.history(this.hist.user, Math.max(0, position));
      this.hist.position = h.position;
      this.renderHistory(h);
    } catch (e) {
      this.toast(e.message);
    }
  },

  renderHistory(h) {
    const card = $('histCard');
    card.innerHTML = '';
    $('histPrev').disabled = !h.hasPrevious;
    $('histNext').disabled = !h.hasNext;

    if (!h.match) {
      $('histPos').textContent = '';
      const p = document.createElement('p');
      p.className = 'hint';
      p.textContent = 'No multiplayer matches yet.';
      card.appendChild(p);
      return;
    }

    $('histPos').textContent = 'Match ' + (h.position + 1) + ' of ' + h.total;
    const m = h.match;

    const top = document.createElement('div');
    top.className = 'row';
    const badge = document.createElement('span');
    badge.className = 'badge ' + m.result;
    badge.textContent = m.result.toUpperCase();
    const vs = document.createElement('strong');
    vs.textContent = 'vs ' + m.opponent;
    top.append(badge, vs);
    if (m.endReason === 'forfeit') {
      const forfeit = document.createElement('span');
      forfeit.className = 'badge forfeit';
      forfeit.textContent = 'FORFEIT';
      top.appendChild(forfeit);
    }

    const score = document.createElement('div');
    score.className = 'match-score';
    score.textContent = m.yourScore + ' - ' + m.opponentScore;

    const info = document.createElement('p');
    info.className = 'hint';
    info.textContent = 'Flight time: ' + this.formatTime(m.yourSurvivalMs) + ' vs ' + this.formatTime(m.opponentSurvivalMs) +
      ' - ' + new Date(m.playedAt).toLocaleString();

    card.append(top, score, info);
  }
};

document.addEventListener('DOMContentLoaded', () => App.init());

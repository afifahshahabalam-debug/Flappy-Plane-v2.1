// net.js - the SignalR connection. The method and event names here are the
// binding contract with Backend/GameHub.cs - do not rename them on one side only.
const Net = {
  connection: null,
  username: null,
  handlers: {},
  onStatus: null,

  // Events the SERVER sends to us.
  EVENTS: [
    'Identified', 'MatchSearching', 'MatchCancelled', 'MatchFound', 'Countdown', 'GameStart',
    'OpponentScore', 'OpponentPosition', 'OpponentFinished', 'MatchResult',
    'LeaderboardChanged', 'ErrorMessage'
  ],

  // Register what to do when an event arrives:  Net.on('MatchFound', (matchId, opponent, seed) => ...)
  on(eventName, handler) {
    this.handlers[eventName] = handler;
  },

  emit(eventName, args) {
    const handler = this.handlers[eventName];
    if (handler) handler(...args);
  },

  setStatus(status) {
    if (this.onStatus) this.onStatus(status);
  },

  isReady() {
    return this.connection !== null &&
           this.connection.state === signalR.HubConnectionState.Connected;
  },

  // Connects and tells the server which player this browser is.
  async connect(username) {
    if (this.isReady() && this.username === username) return;
    await this.disconnect();

    this.username = username;
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/gamehub')
      .withAutomaticReconnect()
      .build();

    for (const name of this.EVENTS) {
      connection.on(name, (...args) => this.emit(name, args));
    }

    // Ignore status changes that come from an old, replaced connection.
    connection.onreconnecting(() => { if (this.connection === connection) this.setStatus('reconnecting'); });
    connection.onreconnected(async () => {
      if (this.connection !== connection) return;
      this.setStatus('online');
      try { await connection.invoke('Identify', username); } catch (e) { /* ignore */ }
    });
    connection.onclose(() => { if (this.connection === connection) this.setStatus('offline'); });

    this.connection = connection;
    this.setStatus('connecting');
    try {
      await connection.start();
      await connection.invoke('Identify', username);
    } catch (e) {
      this.connection = null;
      this.setStatus('offline');
      throw e;
    }
    this.setStatus('online');
  },

  async disconnect() {
    const connection = this.connection;
    this.connection = null;
    if (connection) {
      try { await connection.stop(); } catch (e) { /* ignore */ }
    }
    this.setStatus('offline');
  },

  // ---- methods the CLIENT calls on the server ----
  findMatch()   { return this.connection.invoke('FindMatch'); },
  cancelMatch() { return this.connection.invoke('CancelMatch'); },
  reportGameOver(score, survivalMs) { return this.connection.invoke('ReportGameOver', score, survivalMs); },

  // These two are sent very often, so we "send" without waiting for an answer.
  sendScore(score) {
    if (this.isReady()) this.connection.send('SendScore', score);
  },
  sendPosition(y) {
    if (this.isReady()) this.connection.send('SendPosition', y);
  }
};

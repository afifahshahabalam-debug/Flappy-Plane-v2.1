// api.js - one small function for every REST endpoint of the backend.
const Api = {
  async request(method, url, body) {
    const options = { method, headers: {} };
    if (body !== undefined) {
      options.headers['Content-Type'] = 'application/json';
      options.body = JSON.stringify(body);
    }

    let response;
    try {
      response = await fetch(url, options);
    } catch (e) {
      throw new Error('Cannot reach the server. Is it running?');
    }

    let data = null;
    try { data = await response.json(); } catch (e) { /* empty body */ }

    if (!response.ok) {
      throw new Error((data && data.error) || 'Request failed (' + response.status + ')');
    }
    return data;
  },

  register: (username) => Api.request('POST', '/api/players/register', { username }),
  getPlayer: (username) => Api.request('GET', '/api/players/' + encodeURIComponent(username)),
  submitScore: (username, score, survivalMs) =>
    Api.request('POST', '/api/scores', { username, score, survivalMs }),

  globalBoard: (sort, q) =>
    Api.request('GET', '/api/leaderboard/global?sort=' + sort + '&q=' + encodeURIComponent(q || '')),
  multiBoard: (sort, q) =>
    Api.request('GET', '/api/leaderboard/multiplayer?sort=' + sort + '&q=' + encodeURIComponent(q || '')),
  top: (n) => Api.request('GET', '/api/leaderboard/top?n=' + n),
  rank: (username, board) =>
    Api.request('GET', '/api/leaderboard/rank/' + encodeURIComponent(username) + '?board=' + board),
  distribution: () => Api.request('GET', '/api/leaderboard/distribution'),
  history: (username, position) =>
    Api.request('GET', '/api/history/' + encodeURIComponent(username) + '?position=' + position),
  recentMatches: (n) => Api.request('GET', '/api/matches/recent?n=' + n)
};

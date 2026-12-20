# Flappy Plane Simulator

Web-based Flappy-Bird-style plane game with a single-player mode and a real-time two-player mode.

**Course:** Data Structure and Algorithm Lab (CSC-221), Bahria University Karachi, BSE(3C)

| Member | Module |
|---|---|
| Sarah Godil | Frontend + game (`/wwwroot`) |
| Afifah Shahab | Backend + multiplayer (`/Backend`) |
| Haider Ali Bajwa | DSA + JSON storage (`/DSA`, `/Data`) |

Tech: C# ASP.NET Core (minimal API + SignalR) on .NET 10, plain HTML/CSS/JavaScript with an HTML5 canvas.
No database, no frameworks, no audio or image files (sound is generated with the Web Audio API, graphics are drawn on the canvas).

---

## 1. How to run

### Requirements
- .NET SDK 10 (LTS). Check with `dotnet --version`.
  - On .NET 8? Open `FlappyPlane.csproj` and change `net10.0` to `net8.0`.
- A modern browser (Chrome, Edge or Firefox).
- An internet connection the first time: the SignalR client script loads from cdnjs.

### Visual Studio
1. Extract the zip.
2. File -> Open -> Project/Solution -> select `FlappyPlane.csproj`.
3. Press **F5**. The browser opens `http://localhost:5000`.

### Command line
```
cd FlappyPlane
dotnet run
```
Then open **http://localhost:5000**. Stop the server with Ctrl+C.

### Two-player test
Open the game in **two separate browser windows** placed side by side (not two tabs of one window,
because browsers pause the game in a hidden tab). Register a different player in each window and press
**Find Match** in both. See `TESTING.md` for the full checklist.

---

## 2. Folder structure

```
FlappyPlane/
|- FlappyPlane.csproj
|- Program.cs                       start-up, services, routes
|- Properties/launchSettings.json   fixes the URL to http://localhost:5000
|- Models/                          Player, ScoreRecord, MatchRecord, LeaderboardEntry
|- DSA/                             hand-written data structures and algorithms (Haider)
|    CircularQueue, LeaderboardPriorityQueue, RecentEventsStack, DoublyLinkedList,
|    MergeSort, QuickSort, InsertionSort, SimpleSorts (bubble + selection), CountingSort,
|    BinarySearch, LinearSearch
|- Data/                            JSON storage (Haider)
|    JsonFileStore, PlayerRepository, ScoreRepository, MatchRepository
|    players.json, scores.json, matches.json   (created automatically if missing)
|- Backend/                         server logic (Afifah)
|    GameHub, Endpoints, Dtos, GameRules
|    Services/ MatchmakingService, MatchService, ActiveMatch, LeaderboardService,
|              HistoryService, GameNotifier
|- wwwroot/                         browser side (Sarah)
     index.html, dsa-demo.html, css/style.css
     js/ config, audio, api, net, game, screens
```

### Data files
`Data/players.json`, `Data/scores.json` and `Data/matches.json` are plain text. They are written after every change,
so the data survives a server restart. To start fresh, stop the server and delete the three files (they are re-created empty).
If a file is damaged, the server keeps a copy named `*.corrupt` and carries on with an empty list.

---

## 3. REST endpoints

| Method and route | Purpose |
|---|---|
| `POST /api/players/register` `{username}` | register (400 invalid, 409 taken) |
| `GET /api/players/{username}` | profile |
| `GET /api/players/search?q=` | partial name match (linear search) |
| `POST /api/scores` `{username, score, survivalMs}` | save a single-player score |
| `GET /api/leaderboard/global?sort=score\|name&q=` | global board |
| `GET /api/leaderboard/multiplayer?sort=wins\|name&q=` | multiplayer board |
| `GET /api/leaderboard/top?n=5` | top N (priority queue) |
| `GET /api/leaderboard/rank/{username}?board=global\|multiplayer` | "my rank" (binary search) |
| `GET /api/leaderboard/distribution` | score distribution (counting sort) |
| `GET /api/history/{username}?position=0` | one match at a time; 0 = newest (doubly linked list) |
| `GET /api/matches/recent?n=5` | recent matches (stack) |
| `GET /api/dsa/state` | everything the DSA Showcase page shows |

## 4. SignalR contract (hub URL `/gamehub`)

**Client -> server:** `Identify(username)`, `FindMatch()`, `CancelMatch()`, `SendScore(score)`,
`SendPosition(y)`, `ReportGameOver(score, survivalMs)`

**Server -> client:** `Identified(username)`, `MatchSearching(queueSize)`, `MatchCancelled()`,
`MatchFound(matchId, opponent, seed)`, `Countdown(value)`, `GameStart()`, `OpponentScore(score)`,
`OpponentPosition(y)`, `OpponentFinished(score)`, `MatchResult(result)`, `LeaderboardChanged()`, `ErrorMessage(message)`

`MatchResult` is one object: `{ matchId, winner, yourScore, opponentScore, yourSurvivalMs, opponentSurvivalMs, endReason, youWon }`.
All other events use plain positional parameters.

## 5. How a two-player match works
1. Both players press Find Match. `MatchmakingService` puts them in a `CircularQueue`; when two are waiting it pairs them.
2. `MatchService` creates the match with a random **seed**. Both browsers receive the same seed, so the seeded random
   generator builds identical towers.
3. The server sends `Countdown` 3, 2, 1 and then `GameStart`.
4. While flying, each browser sends its score on every point and its plane height about 10 times a second.
   The server forwards them to the opponent (live score + ghost plane).
5. When a plane crashes, the browser calls `ReportGameOver`. When both have crashed the server decides the winner:
   higher score wins; on a tie the longer flight wins; still equal = draw.
6. If a player disconnects (closes the window), the other wins by forfeit.
7. The server saves the match, updates both players' stats, sends `MatchResult` and broadcasts `LeaderboardChanged`.

## 6. Viva cheat sheet
- **Why a custom `CircularQueue`?** The built-in `Queue<T>` cannot remove someone from the middle; a player who presses Cancel must leave the waiting room.
- **Why merge sort for the global board and quick sort for wins?** Merge sort is stable and always O(n log n);
  quick sort (rightmost pivot) is a classic in-place sort, average O(n log n) but O(n^2) on already-sorted data.
- **Where is insertion sort used?** When a player beats their best score, the new entry is inserted into the sorted leaderboard cache.
- **Why binary search for "My rank"?** The cache is already sorted by score, so we can halve the search each step: O(log n).
  After a match we keep searching left so players with the same score share the same (best) rank.
- **Why linear search for names?** A partial match ("contains") cannot be found by halving a sorted list.
- **Why does the doubly linked list help the history screen?** Each node knows its Previous and Next match, so the buttons just follow a link.
- **Thread safety:** SignalR and REST calls run on many threads, so every shared structure and every JSON file is protected with a `lock`.
- **Why one seed?** A seeded random generator always gives the same numbers, so both players get exactly the same obstacles without sending the obstacles over the network.

## 7. Troubleshooting
| Problem | Fix |
|---|---|
| `dotnet` not found | Install the .NET SDK from dotnet.microsoft.com |
| Build error about `net10.0` | Change `TargetFramework` to your version (for example `net8.0`) |
| "Address already in use" | Another program uses port 5000. Close it, or change the port in `Properties/launchSettings.json` |
| Status shows "offline" | The server stopped, or the SignalR script could not load (check your internet) |
| A player name is "taken" after a restart | The data was saved. Use **I'm already registered** to continue as that player |
| Want a clean start | Stop the server, delete `Data/players.json`, `scores.json`, `matches.json`, start again |

## 8. Putting it online (optional)
Vercel cannot host this project: it is built for static sites and short serverless functions, has no .NET runtime,
and our server keeps the matchmaking queue, running matches and SignalR connections in memory and writes JSON files.
Use a host that runs a normal long-running server, for example **Render** (free plan, Docker):

1. Push the project to a GitHub repository (the `Dockerfile` is already included).
2. On render.com: New -> Web Service -> connect the repository -> Language: **Docker** -> Instance type: **Free** -> Create.
3. Wait for the build. Your game is at `https://<service-name>.onrender.com`. Every `git push` redeploys it.

Free-plan limits: the service sleeps after about 15 minutes without traffic (the next visit takes about a minute to wake it),
and the saved JSON data is lost whenever it restarts, sleeps or redeploys. Fine for a demo; for the viva, run it locally.

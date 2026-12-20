# Test checklist

Tick each box. Use **two separate browser windows side by side** for the multiplayer tests
(a hidden browser tab pauses the game). Start clean by deleting the three files in `/Data` when asked.

## A. Start-up
- [ ] `dotnet run` starts without errors and prints `Now listening on: http://localhost:5000`
- [ ] http://localhost:5000 shows the Home screen with an animated plane and the team names in the footer
- [ ] `Data/players.json`, `scores.json`, `matches.json` exist (created automatically)
- [ ] Top bar shows status **offline** before you register, then **online** after you register

## B. Registration (validation)
- [ ] Empty username -> "Please type a username."
- [ ] `ab` (too short) -> 3-16 characters message
- [ ] `bad name!` (invalid characters) -> rejected
- [ ] `Ali_1` registers and you land on the Home screen; the top bar shows "Pilot: Ali_1"
- [ ] Registering `ali_1` (different case) in the other window -> "already taken"
- [ ] **I'm already registered** with a name that does not exist -> "Player not found."

## C. Single player
- [ ] Take off: first tap / click / Space starts the flight; the plane climbs and falls, and tilts with its speed
- [ ] Propeller spins; clouds move at different speeds (parallax)
- [ ] Passing a tower gives +1 with a pop animation and a sound
- [ ] Hitting a tower, the ground or the ceiling: screen shake, crash sound, then the Result screen
- [ ] The game gets noticeably faster and the gaps smaller as the score grows
- [ ] Result screen shows score, best score, global rank and flight time
- [ ] A lower score later does not replace the best score; a higher one shows "New personal best!"
- [ ] Mute button silences everything and is remembered after a page reload
- [ ] Works with touch on a phone (tap to climb) and the page does not scroll while playing

## D. Persistence
- [ ] Play two or three single-player games, note the best score
- [ ] Stop the server (Ctrl+C) and start it again
- [ ] Reload the page, choose **I'm already registered**: profile and leaderboard still show the same data

## E. Two-player match (two windows)
- [ ] Window 1: Find Match shows "Searching..."; the DSA Showcase (`/dsa-demo`) shows the player in the waiting room
- [ ] Cancel returns to Home and the waiting room becomes empty
- [ ] Press Find Match in both windows -> both switch to the game, a 3-2-1-GO countdown appears
- [ ] Both windows show **identical towers**
- [ ] Each window shows the opponent's score updating live in the top corner
- [ ] A faint ghost plane (orange) moves with the opponent's height
- [ ] When one player crashes the other sees "(crashed)" next to the opponent's score; the crashed player sees "Waiting for your opponent..."
- [ ] After both crash, both see the Result screen; the higher score wins
- [ ] Equal scores: the longer flight wins (hard to test; check the message "Same score - the longer flight wins." if it happens)
- [ ] Both players' Profile -> history shows the match (WIN / LOSS) with the right scores
- [ ] Wins / Losses / Games played on both profiles increased correctly

## F. Forfeit and disconnects
- [ ] During the countdown or the game, close one window -> the other shows "You win by forfeit"
- [ ] The forfeit match appears in history with a FORFEIT badge
- [ ] Press Quit (and confirm) in the middle of a match -> the opponent wins by forfeit
- [ ] Reload one window while it is searching -> the server does not crash, and Find Match works again afterwards
- [ ] Press Find Match twice quickly -> an "already searching" message, no crash

## G. Leaderboards
- [ ] Global tab sorted by score (highest first) and by name A-Z
- [ ] Multiplayer tab sorted by wins and by name A-Z
- [ ] Search box filters by part of a name, ignoring upper/lower case
- [ ] **My rank** shows a banner such as "Your rank: #2 of 5"
- [ ] Players with equal scores share the same rank
- [ ] Top 5 line and the score distribution chart appear on the Global tab
- [ ] With the leaderboard open in window 1, finish a game in window 2: window 1 refreshes by itself
- [ ] Clicking a row opens that player's profile

## H. Match history (Previous / Next)
- [ ] Play at least three multiplayer matches
- [ ] History opens on the newest match ("Match 1 of 3")
- [ ] Next goes to older matches, Previous goes back to newer ones
- [ ] Previous is disabled on the newest match, Next is disabled on the oldest

## I. DSA Showcase (`/dsa-demo`)
- [ ] Page loads and shows "live - updated ..." in the header
- [ ] Waiting room, priority queue, recent-matches stack, sorted leaderboard and distribution all show data
- [ ] Find rank (binary search) returns the same rank as the leaderboard
- [ ] Partial name search returns matching players
- [ ] Data changes by itself when you play a game (live refresh)

## J. Responsive layout
- [ ] Resize the window to phone width: buttons and tables stay readable, the game canvas fits the screen
- [ ] On a real phone: no horizontal scrolling, the game fits without scrolling

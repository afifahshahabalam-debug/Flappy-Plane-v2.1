// config.js - settings shared by every other script.
// EDIT THE TEAM IDs HERE (they are shown in the footer of the home menu).
const Config = {
  COURSE: 'Data Structure and Algorithm Lab (CSC-221) - Bahria University Karachi - BSE(3C)',
  TEAM: [
    { name: 'Sarah Godil',      role: 'Frontend + Game',        id: 'ID: 00-000000-089' },
    { name: 'Afifah Shahab',    role: 'Backend + Multiplayer',  id: 'ID: 00-000000-060' },
    { name: 'Haider Ali Bajwa', role: 'DSA + JSON Storage',     id: 'ID: 00-000000-069' }
  ],

  // ---- game world (logical pixels; the canvas is scaled by CSS) ----
  W: 480,
  H: 720,
  GROUND_H: 90,
  TOP_MARGIN: 40,        // closest a gap may get to the ceiling
  BOTTOM_MARGIN: 40,     // closest a gap may get to the ground

  // ---- plane physics ----
  PLANE_X: 130,
  PLANE_R: 13,           // hit-box radius
  GRAVITY: 1500,         // pixels / second^2
  FLAP_V: -440,          // upward speed given by one tap

  // ---- obstacles and difficulty ----
  OB_W: 70,              // tower width
  SPACING: 240,          // distance between towers
  FIRST_X: 560,          // where the first tower appears
  START_GAP: 220,        // opening size of the first tower
  MIN_GAP: 148,          // the opening never gets smaller than this
  GAP_SHRINK: 2.5,       // opening shrinks by this much per tower
  MAX_SHIFT: 170,        // how far the opening may move up/down between two towers
  BASE_SPEED: 170,       // scroll speed at score 0
  SPEED_PER_SCORE: 3.5,  // extra speed per point
  MAX_SPEED: 300
};

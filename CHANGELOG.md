# Changelog

All notable changes to ClanSteamIDs are documented here.

## 1.0.5 - 2026-12-04

- Player lookup searches online players, sleepers and Oxide's known offline players without silently choosing between duplicate exact names.
- A valid SteamID64 is looked up as that ID, never as a partial name; an unknown name is labeled as such.
- Clan queries distinguish unavailable provider data or malformed rosters from a missing clan or a valid empty roster.
- Console commands reply directly to the caller; an entire clan roster is returned as one console/RCON response.
- Kept existing command and permission names and the previous Rust console-argument compatibility fix.

## 1.0.4 - 2026-08-21

- Fixed compatibility with current Rust server console argument types.
- Safely converts player lookup and clan tag arguments to text before processing them.
- Prevents the console command errors observed after the Rust/Oxide update.
- Verified to compile and operate on a live Oxide test server after a fresh wipe.

## 1.0.3 - 2026-03-09

- Previous public release.

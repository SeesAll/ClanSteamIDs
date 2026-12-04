# ClanSteamIDs
**Author:** SeesAll  
**Version:** 1.0.5
**Game:** Rust (uMod / Oxide)

ClanSteamIDs is a lightweight utility plugin that allows server administrators and authorized users to quickly retrieve SteamIDs for individual players or for all members of a clan.

This plugin integrates with the popular **Clans** plugin by **k1lly0u** and supports both the **free** and **premium** versions.

It is designed to be extremely lightweight and only performs work when commands are executed.

---

# Features

- Retrieve the SteamID of a player by name or SteamID
- Retrieve all SteamIDs belonging to a clan
- Works with **offline clan members**
- Compatible with both **free and premium Clans plugins**
- Permission-based command usage
- Chat and console commands supported
- No config required
- No background processing (zero performance impact when idle)

---

# Requirements

Clan features require the **Clans plugin** by **k1lly0u**. Individual SteamID lookups still work without Clans; clan information is shown as unavailable. Rust's built-in clans are not supported.

Supported versions:
- Free Clans plugin (uMod)
- Premium [Clans REBORN](https://rusthq.com/product/clans-reborn) plugin

If the Clans plugin is not installed, clan lookup commands will return an error.

---

# Installation

1. Download `ClanSteamIDs.cs`
2. Place the file into your server's:

```
/server/oxide/plugins/
```

3. Reload the plugin or restart the server:

```
oxide.reload ClanSteamIDs
```

---

# Permissions

Two permissions are included to allow granular control.

### Allow player SteamID lookups
```
clansteamids.player
```

### Allow clan roster SteamID lookups
```
clansteamids.clan
```

### Example permission commands

Grant to a group:
```
oxide.grant group admin clansteamids.player
oxide.grant group admin clansteamids.clan
```

Grant to a user:
```
oxide.grant user 76561198000000000 clansteamids.clan
```

---

# Chat Commands

### Get a player's SteamID

```
/playersteamid <player name or steamid>
```

Example:
```
/playersteamid SeesAll
```

Output example:
```
Player: SeesAll | SteamID: 76561198000000000 | Clan: HAVEN
```

---

### Get all SteamIDs from a clan

```
/clanallsteamid <clan tag>
```

Example:
```
/clanallsteamid HAVEN
```

Output example:
```
Clan [HAVEN] SteamIDs (3 members):
SeesAll - 76561198000000000
PlayerTwo - 76561198000000001
PlayerThree - 76561198000000002
```

Offline clan members are included.

---

# Console Commands

These commands can also be run from the server console or RCON, with results returned to the console caller. A player running them in their in-game console still needs the corresponding Oxide permission.

### Player SteamID lookup

```
playersteamid <player name or steamid>
```

### Clan SteamID lookup

```
clanallsteamid <clan tag>
```

---

# Notes

### Offline Players

Clan member SteamIDs are retrieved directly from the Clans plugin data, meaning **offline members are included**.

### Player Name Resolution

The plugin checks online players, sleepers, and then Oxide's known-player records. If the current server does not know a member's name, it may appear as:

```
Unknown
```

Their SteamID will still be returned correctly. You can also supply a valid SteamID64 directly even if the server has no matching name; this does not prove that the account has played on the server.

---

# Performance

This plugin is designed to have **negligible performance impact**.

Characteristics:

- No timers
- No repeating hooks
- No background processing
- No data files
- No database usage

The plugin only executes logic when a command is used.

---

# Changelog

### 1.0.5

- Added offline known-player lookup and candidate SteamIDs for ambiguous names, including duplicate exact names.
- Distinguished a missing clan provider or malformed roster from a valid empty roster.
- Returned console and RCON results directly to the caller, with complete rosters in a single response.

See [CHANGELOG.md](CHANGELOG.md) for previous versions.

### 1.0.4

- Restored compatibility with current Rust server console argument handling.
- Player names, SteamIDs, and clan tags supplied through the console are now safely converted to text.
- Verified on a live Oxide test server after a fresh wipe.

---

# Compatibility

Supports the documented `GetClan`, `GetClanOf` and `GetAllClans` APIs used by Clans (free) and Clans Reborn. Check the installed provider version if a lookup returns unavailable.

---

# Troubleshooting

### Clan lookup returns "Clans plugin not found"

Ensure the Clans plugin is installed and loaded.

Check with:

```
oxide.plugins
```

---

### No matching player found

Names can be found only if the player is online, sleeping, or known to Oxide on this server. If multiple names match, use the candidate SteamID to choose the correct account. An exact SteamID64 lookup can return the ID even when the name is unknown.

---

# Roadmap (Possible Future Features)

Potential future improvements:

- Optional config file
- Chat output formatting options
- Large clan output to console only
- Command aliases (ex: `/psid`, `/csid`)
- Logging of lookups

---

# License

This plugin is provided free for use by Rust server owners.

You may modify and redistribute it as needed.

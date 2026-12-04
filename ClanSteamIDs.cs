using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oxide.Core.Libraries.Covalence;
using Oxide.Core.Plugins;

namespace Oxide.Plugins
{
    [Info("ClanSteamIDs", "SeesAll", "1.0.5")]
    [Description("Provides SteamID lookup for individual players and full clan rosters using the Clans plugin.")]
    public class ClanSteamIDs : RustPlugin
    {
        [PluginReference] private Plugin Clans;

        private const string PermPlayer = "clansteamids.player";
        private const string PermClan = "clansteamids.clan";

        private void Init()
        {
            permission.RegisterPermission(PermPlayer, this);
            permission.RegisterPermission(PermClan, this);
        }

        [ChatCommand("playersteamid")]
        private void ChatCmdPlayerSteamId(BasePlayer player, string command, string[] args)
        {
            if (!HasPermission(player, PermPlayer))
            {
                ReplyToPlayer(player, "You do not have permission to use this command.");
                return;
            }

            if (args == null || args.Length == 0)
            {
                ReplyToPlayer(player, "Usage: /playersteamid <player name or steamid>");
                return;
            }

            HandlePlayerLookup(string.Join(" ", args), message => ReplyToPlayer(player, message));
        }

        [ChatCommand("clanallsteamid")]
        private void ChatCmdClanAllSteamId(BasePlayer player, string command, string[] args)
        {
            if (!HasPermission(player, PermClan))
            {
                ReplyToPlayer(player, "You do not have permission to use this command.");
                return;
            }

            if (args == null || args.Length == 0)
            {
                ReplyToPlayer(player, "Usage: /clanallsteamid <clan tag>");
                return;
            }

            HandleClanLookup(string.Join(" ", args), message => ReplyToPlayer(player, message));
        }

        [ConsoleCommand("playersteamid")]
        private void ConsoleCmdPlayerSteamId(ConsoleSystem.Arg arg)
        {
            if (!HasConsoleOrPlayerPermission(arg, PermPlayer))
                return;

            if (arg.Args == null || arg.Args.Length == 0)
            {
                ReplyToArg(arg, "Usage: playersteamid <player name or steamid>");
                return;
            }

            string input = string.Join(" ", arg.Args.Select(value => Convert.ToString(value, CultureInfo.InvariantCulture)));
            HandlePlayerLookup(input, message => ReplyToArg(arg, message));
        }

        [ConsoleCommand("clanallsteamid")]
        private void ConsoleCmdClanAllSteamId(ConsoleSystem.Arg arg)
        {
            if (!HasConsoleOrPlayerPermission(arg, PermClan))
                return;

            if (arg.Args == null || arg.Args.Length == 0)
            {
                ReplyToArg(arg, "Usage: clanallsteamid <clan tag>");
                return;
            }

            var lines = new List<string>();
            HandleClanLookup(string.Join(" ", arg.Args.Select(value => Convert.ToString(value, CultureInfo.InvariantCulture))), lines.Add);
            ReplyToArg(arg, string.Join("\n", lines));
        }

        private const ulong SteamIdBase = 76561197960265728UL;
        private const int MaxChatMatches = 10;

        private void HandlePlayerLookup(string input, Action<string> reply)
        {
            input = (input ?? string.Empty).Trim();
            if (input.Length == 0)
            {
                reply("No player name or SteamID was provided.");
                return;
            }

            string id;
            if (TryNormalizeSteamId(input, out id))
            {
                ReplyWithPlayer(id, ResolvePlayerName(id), reply);
                return;
            }

            if (input.Length == 17 && input.All(character => character >= '0' && character <= '9'))
            {
                reply("That number is not a valid individual SteamID64.");
                return;
            }

            var known = new Dictionary<string, string>(StringComparer.Ordinal);
            AddRuntimePlayers(BasePlayer.activePlayerList, known);
            AddRuntimePlayers(BasePlayer.sleepingPlayerList, known);
            foreach (IPlayer player in covalence.Players.All)
            {
                if (player != null)
                    AddKnownPlayer(known, player.Id, player.Name);
            }

            var matches = known.Where(player => string.Equals(player.Value, input, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
                matches = known.Where(player => player.Value.IndexOf(input, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (matches.Count == 0)
            {
                reply($"No matching player found for '{input}'.");
                return;
            }

            if (matches.Count != 1)
            {
                var candidates = matches.OrderBy(player => player.Value, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(player => player.Key, StringComparer.Ordinal)
                    .Take(MaxChatMatches)
                    .Select(player => $"{player.Value} - {player.Key}");
                string suffix = matches.Count > MaxChatMatches ? $" Showing the first {MaxChatMatches}." : string.Empty;
                string candidateList = string.Join("\n", candidates);
                reply($"Multiple players matched '{input}' ({matches.Count}). Use the SteamID.{suffix}\n{candidateList}");
                return;
            }

            ReplyWithPlayer(matches[0].Key, matches[0].Value, reply);
        }

        private void ReplyWithPlayer(string id, string name, Action<string> reply)
        {
            string clan = "Unavailable (Clans plugin not loaded)";
            if (Clans != null)
            {
                try
                {
                    object result = Clans.Call("GetClanOf", id);
                    if (result is string tag && !string.IsNullOrWhiteSpace(tag))
                        clan = tag;
                    else if (result == null && TryGetClanDirectory(out _))
                        clan = "None reported";
                    else
                        clan = "Unavailable (Clans lookup did not return usable data)";
                }
                catch (Exception)
                {
                    clan = "Unavailable (Clans lookup failed)";
                }
            }

            reply($"Player: {name} | SteamID: {id} | Clan: {clan}");
        }

        private void HandleClanLookup(string tag, Action<string> reply)
        {
            tag = (tag ?? string.Empty).Trim();
            if (tag.Length == 0)
            {
                reply("No clan tag was provided.");
                return;
            }

            if (Clans == null)
            {
                reply("Clans plugin not found.");
                return;
            }

            JObject clan;
            try
            {
                object result = Clans.Call("GetClan", tag);
                if (result == null)
                {
                    if (TryGetClanDirectory(out JArray tags) &&
                        !tags.Any(entry => string.Equals(entry.Value<string>(), tag, StringComparison.OrdinalIgnoreCase)))
                        reply($"Clan '{tag}' was not found.");
                    else
                        reply($"Clan lookup for '{tag}' is unavailable or could not be verified. Check the installed Clans provider and use the exact tag.");
                    return;
                }
                clan = result as JObject ?? JObject.FromObject(result);
            }
            catch (Exception)
            {
                reply($"Clan lookup for '{tag}' failed or returned unsupported data.");
                return;
            }

            var members = clan["members"] as JArray;
            if (members == null)
            {
                reply($"Clan '{tag}' was found, but the Clans provider returned an unsupported roster format.");
                return;
            }

            var memberIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (JToken entry in members)
            {
                if ((entry.Type != JTokenType.String && entry.Type != JTokenType.Integer) ||
                    !TryNormalizeSteamId(entry.ToString(), out string memberId))
                {
                    reply($"Clan '{tag}' was found, but its roster contains invalid member IDs. No partial roster was returned.");
                    return;
                }
                memberIds.Add(memberId);
            }

            JToken returnedTag = clan["tag"];
            var resolvedTag = returnedTag?.Type == JTokenType.String ? returnedTag.Value<string>() : null;
            if (string.IsNullOrWhiteSpace(resolvedTag))
                resolvedTag = tag;

            if (memberIds.Count == 0)
            {
                reply($"Clan [{resolvedTag}] has no members.");
                return;
            }

            reply($"Clan [{resolvedTag}] SteamIDs ({memberIds.Count} members):");
            foreach (var memberId in memberIds.OrderBy(id => id, StringComparer.Ordinal))
                reply($"{ResolvePlayerName(memberId)} - {memberId}");
        }

        private bool TryGetClanDirectory(out JArray tags)
        {
            tags = Clans.Call("GetAllClans") as JArray;
            return tags != null && tags.All(entry =>
                entry.Type == JTokenType.String && !string.IsNullOrWhiteSpace(entry.Value<string>()));
        }

        private static bool TryNormalizeSteamId(string value, out string id)
        {
            id = null;
            if (!ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong numeric) ||
                numeric <= SteamIdBase || numeric > SteamIdBase + uint.MaxValue)
                return false;

            id = numeric.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        private static void AddRuntimePlayers(IEnumerable<BasePlayer> players, IDictionary<string, string> known)
        {
            foreach (BasePlayer player in players)
            {
                if (player != null)
                    AddKnownPlayer(known, player.UserIDString, player.displayName);
            }
        }

        private static void AddKnownPlayer(IDictionary<string, string> known, string candidateId, string name)
        {
            if (!string.IsNullOrWhiteSpace(name) && TryNormalizeSteamId(candidateId, out string id) && !known.ContainsKey(id))
                known.Add(id, name);
        }

        private string ResolvePlayerName(string id)
        {
            if (ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out ulong userId))
            {
                BasePlayer player = BasePlayer.FindByID(userId) ?? BasePlayer.FindSleeping(userId);
                if (player != null && !string.IsNullOrWhiteSpace(player.displayName))
                    return player.displayName;
            }

            IPlayer known = covalence.Players.FindPlayerById(id);
            return known != null && !string.IsNullOrWhiteSpace(known.Name) ? known.Name : "Unknown";
        }

        private bool HasPermission(BasePlayer player, string perm)
        {
            return player != null && permission.UserHasPermission(player.UserIDString, perm);
        }

        private bool HasConsoleOrPlayerPermission(ConsoleSystem.Arg arg, string perm)
        {
            if (arg == null)
                return false;
            if (arg.Connection == null)
                return true;

            BasePlayer player = arg.Connection.player as BasePlayer;
            if (player == null)
            {
                ReplyToArg(arg, "Unable to determine player identity for permission check.");
                return false;
            }

            if (!HasPermission(player, perm))
            {
                ReplyToArg(arg, "You do not have permission to use this command.");
                return false;
            }

            return true;
        }

        private void ReplyToPlayer(BasePlayer player, string message)
        {
            if (player != null && !string.IsNullOrWhiteSpace(message))
                SendReply(player, message);
        }

        private static void ReplyToArg(ConsoleSystem.Arg arg, string message)
        {
            if (arg != null && !string.IsNullOrWhiteSpace(message))
                arg.ReplyWith(message);
        }
    }
}

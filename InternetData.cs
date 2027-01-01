using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oxide.Core.Libraries;
using Oxide.Core.Libraries.Covalence;

namespace Oxide.Plugins
{
    [Info("InternetData", "InternetData", "0.1.1")]
    [Description("Lets players in by country and network, and keeps out Tor, VPNs and proxies, by each address as it joins.")]
    public class InternetData : CovalencePlugin
    {
        private const string BypassPermission = "internetdata.bypass";
        private const string Api = "https://api.internetdata.io/";
        private const float TimeoutSeconds = 5f;

        private PluginConfig config;
        private readonly Answers answers = new Answers(10000);
        private readonly HashSet<string> saidMissing = new HashSet<string>();
        private readonly Waiting<IPlayer> waiting = new Waiting<IPlayer>(TimeSpan.FromSeconds(4 * TimeoutSeconds));

        private void Init()
        {
            permission.RegisterPermission(BypassPermission, this);
        }

        private void OnUserConnected(IPlayer player)
        {
            if (player.HasPermission(BypassPermission))
            {
                return;
            }
            string address = Verdict.Address(player.Address);
            if (address == null || config.Allows(address))
            {
                return;
            }
            Verdict.Result known;
            if (answers.TryGet(address, DateTime.UtcNow, out known))
            {
                Enforce(player, address, known);
                return;
            }
            if (waiting.Join(address, player, DateTime.UtcNow))
            {
                LookUp(address);
            }
        }

        // One request for each address, however many players join from it before its answer is in.
        private void LookUp(string address)
        {
            var headers = new Dictionary<string, string>
            {
                ["User-Agent"] = $"internetdata-umod/{Version}",
                ["Accept"] = "application/json",
            };
            if (!string.IsNullOrEmpty(config.ApiKey))
            {
                headers["Authorization"] = $"Bearer {config.ApiKey}";
            }
            try
            {
                webrequest.Enqueue(Api + address, null, (code, body) => Settle(address, code, body), this,
                    RequestMethod.GET, headers, TimeoutSeconds);
            }
            catch (Exception)
            {
                waiting.Leave(address);
                throw;
            }
        }

        private void Settle(string address, int code, string body)
        {
            List<IPlayer> players = waiting.Leave(address);
            Verdict.Result result = Verdict.Decide(code, body, config.Rules);
            if (result.Error != null)
            {
                PrintError($"{address} let in, not checked: {result.Error}");
            }
            else if (result.Phone)
            {
                Puts($"{address} let in: a proxy on a phone network, whose address thousands of people share");
            }
            foreach (string flag in result.Missing ?? new List<string>())
            {
                if (saidMissing.Add(flag))
                {
                    PrintWarning($"your config asks for {flag}, but your key's answers don't have it, so it kicks no one");
                }
            }
            if (result.Cacheable)
            {
                DateTime now = DateTime.UtcNow;
                answers.Keep(address, result, now, now.AddMinutes(config.CacheMinutes));
            }
            foreach (IPlayer player in players)
            {
                try
                {
                    Enforce(player, address, result);
                }
                catch (Exception e)
                {
                    PrintError($"{address} could not be kicked: {e.Message}");
                }
            }
        }

        private void Enforce(IPlayer player, string address, Verdict.Result result)
        {
            if (!result.Kick || !player.IsConnected)
            {
                return;
            }
            Puts($"{player.Name} ({address}) kicked: {result.Why}");
            player.Kick(lang.GetMessage(result.Message, this, player.Id));
        }

        // The players waiting on each address's one lookup, on the server's main thread alone.
        public class Waiting<T>
        {
            private class Lookup
            {
                public DateTime Since;
                public readonly List<T> Players = new List<T>();
            }

            private readonly Dictionary<string, Lookup> byAddress = new Dictionary<string, Lookup>();
            private readonly TimeSpan patience;

            public Waiting(TimeSpan patience)
            {
                this.patience = patience;
            }

            // True when the caller is to make the lookup: the first to wait, or one who joins long after an answer
            // should have come, so a lost one never leaves the address unchecked.
            public bool Join(string address, T who, DateTime now)
            {
                Lookup lookup;
                bool under = byAddress.TryGetValue(address, out lookup) && now - lookup.Since < patience;
                if (lookup == null)
                {
                    lookup = new Lookup();
                    byAddress[address] = lookup;
                }
                if (!under)
                {
                    lookup.Since = now;
                }
                lookup.Players.Add(who);
                return !under;
            }

            // Everyone who waited, and the address is free to be looked up again.
            public List<T> Leave(string address)
            {
                Lookup lookup;
                if (!byAddress.TryGetValue(address, out lookup))
                {
                    return new List<T>();
                }
                byAddress.Remove(address);
                return lookup.Players;
            }
        }

        // The answers kept for Cache minutes, never more than `most` of them.
        public class Answers
        {
            private struct Kept
            {
                public Verdict.Result Result;
                public DateTime Until;
            }

            private readonly Dictionary<string, Kept> byAddress = new Dictionary<string, Kept>();
            private readonly int most;

            public Answers(int most)
            {
                this.most = most;
            }

            public int Count
            {
                get { return byAddress.Count; }
            }

            public bool TryGet(string address, DateTime now, out Verdict.Result result)
            {
                Kept kept;
                bool fresh = byAddress.TryGetValue(address, out kept) && kept.Until > now;
                result = fresh ? kept.Result : default(Verdict.Result);
                return fresh;
            }

            // Each new answer first drops the expired ones, then, when it's still full, the one that expires soonest.
            public void Keep(string address, Verdict.Result result, DateTime now, DateTime until)
            {
                byAddress.Remove(address);
                var expired = new List<string>();
                string soonest = null;
                foreach (KeyValuePair<string, Kept> entry in byAddress)
                {
                    if (entry.Value.Until <= now)
                    {
                        expired.Add(entry.Key);
                    }
                    else if (soonest == null || entry.Value.Until < byAddress[soonest].Until)
                    {
                        soonest = entry.Key;
                    }
                }
                foreach (string old in expired)
                {
                    byAddress.Remove(old);
                }
                if (byAddress.Count >= most)
                {
                    byAddress.Remove(soonest);
                }
                byAddress[address] = new Kept { Result = result, Until = until };
            }
        }

        // Config
        public class PluginConfig
        {
            [JsonProperty("ApiKey")]
            public string ApiKey = "";

            [JsonProperty("ApiKey note")]
            public string ApiKeyNote = "Optional. A free key has its own quota, takes no card and is at"
                + " https://app.internetdata.io. Terms: https://internetdata.io/terms."
                + " Privacy: https://internetdata.io/privacy.";

            [JsonProperty("Kick countries")]
            public List<string> KickCountries = new List<string>();

            [JsonProperty("Only countries")]
            public List<string> OnlyCountries = new List<string>();

            [JsonProperty("Kick networks")]
            public List<string> KickNetworks = new List<string>();

            [JsonProperty("Kick on note")]
            public string KickOnNote = "Any key answers is_tor and is_relay, and the countries and networks above. The others"
                + " take a paid plan, and one your key doesn't answer kicks no one: https://internetdata.io/pricing.";

            [JsonProperty("Kick on")]
            public Dictionary<string, bool> KickOn = new Dictionary<string, bool>
            {
                ["is_tor"] = true,
                ["is_vpn"] = false,
                ["is_relay"] = false,
                ["is_resproxy"] = false,
                ["is_ispproxy"] = false,
                ["is_dcproxy"] = false,
                ["is_mobproxy"] = false,
                ["is_pubproxy"] = false,
                ["is_hosting"] = false,
            };

            [JsonProperty("Kick proxies on phone networks")]
            public bool KickPhoneProxies = false;

            [JsonProperty("Allowed addresses")]
            public List<string> AllowedAddresses = new List<string>();

            [JsonProperty("Cache minutes")]
            public int CacheMinutes = 60;

            private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ApiKey", "ApiKey note", "Kick countries", "Only countries", "Kick networks", "Kick on note", "Kick on",
                "Kick proxies on phone networks", "Allowed addresses", "Cache minutes",
            };

            // Written out, since a code no answer ever has, such as EU among the only countries, would kick everyone.
            private static readonly HashSet<string> Countries = new HashSet<string>((
                "AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ "
                + "BR BS BT BV BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ DE DJ DK DM "
                + "DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS "
                + "GT GU GW GY HK HM HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN "
                + "KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ "
                + "MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM "
                + "PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV "
                + "SX SY SZ TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI "
                + "VN VU WF WS XK YE YT ZA ZM ZW").Split(' '));

            public Verdict.Rules Rules
            {
                get
                {
                    return new Verdict.Rules
                    {
                        KickOn = KickOn, KickCountries = KickCountries, OnlyCountries = OnlyCountries,
                        KickNetworks = KickNetworks, KickPhoneProxies = KickPhoneProxies,
                    };
                }
            }

            public bool Allows(string address)
            {
                return AllowedAddresses.Contains(address);
            }

            // Each setting is read on its own, so a wrong one takes its default and the rest stay as written.
            public static PluginConfig Read(JObject file, List<string> problems)
            {
                var read = new PluginConfig();
                Take(file, "ApiKey", "text", problems, value =>
                {
                    if (!(value is JValue))
                    {
                        return false;
                    }
                    read.ApiKey = value.ToString().Trim();
                    return true;
                });
                Take(file, "Cache minutes", "a whole number", problems, value =>
                {
                    int minutes;
                    if (!int.TryParse(value.ToString(), out minutes))
                    {
                        return false;
                    }
                    read.CacheMinutes = minutes;
                    return true;
                });
                Take(file, "Allowed addresses", "a list of addresses", problems, value =>
                {
                    var addresses = value as JArray;
                    if (addresses == null)
                    {
                        return false;
                    }
                    foreach (JToken entry in addresses)
                    {
                        string address = Verdict.Address(entry.ToString());
                        if (Verdict.IsAddress(address))
                        {
                            read.AllowedAddresses.Add(address);
                        }
                        else
                        {
                            problems.Add($"\"{entry}\" in \"Allowed addresses\" is not an address, so it allows no one");
                        }
                    }
                    return true;
                });
                Take(file, "Kick proxies on phone networks", "true or false", problems, value =>
                {
                    return bool.TryParse(value.ToString(), out read.KickPhoneProxies);
                });
                TakeList(file, "Kick countries", "a country's two-letter code", problems, read.KickCountries, Country);
                TakeList(file, "Only countries", "a country's two-letter code", problems, read.OnlyCountries, Country);
                var only = file.GetValue("Only countries", StringComparison.OrdinalIgnoreCase);
                bool named = only != null && only.Type != JTokenType.Null && (only.HasValues || !(only is JArray));
                if (named && read.OnlyCountries.Count == 0)
                {
                    problems.Add("\"Only countries\" names no country, so players from EVERY country get in");
                }
                TakeList(file, "Kick networks", "an AS number such as AS64500", problems, read.KickNetworks, Network);
                Take(file, "Kick on", "a group of flags", problems, value =>
                {
                    var flags = value as JObject;
                    if (flags == null)
                    {
                        return false;
                    }
                    foreach (JProperty flag in flags.Properties())
                    {
                        // A name matching no flag would leave the one it was meant for on, or fail every lookup.
                        string known = null;
                        foreach (string name in read.KickOn.Keys)
                        {
                            if (string.Equals(name, flag.Name, StringComparison.OrdinalIgnoreCase))
                            {
                                known = name;
                            }
                        }
                        if (known == null)
                        {
                            problems.Add($"\"{flag.Name}\" in \"Kick on\" is not a flag, so it kicks no one");
                            continue;
                        }
                        Take(flags, flag.Name, "true or false", problems, set =>
                        {
                            bool on;
                            if (!bool.TryParse(set.ToString(), out on))
                            {
                                return false;
                            }
                            read.KickOn[known] = on;
                            return true;
                        });
                    }
                    return true;
                });
                foreach (JProperty setting in file.Properties())
                {
                    if (!Names.Contains(setting.Name))
                    {
                        problems.Add($"\"{setting.Name}\" is not a setting");
                    }
                }
                return read;
            }

            private static string Country(string entry)
            {
                string code = entry.Trim().ToUpperInvariant();
                code = code == "UK" ? "GB" : code;
                return Countries.Contains(code) ? code : null;
            }

            private static string Network(string entry)
            {
                string digits = entry.Trim().ToUpperInvariant();
                digits = digits.StartsWith("AS") ? digits.Substring(2) : digits;
                uint number;
                return uint.TryParse(digits, out number) && number > 0 ? "AS" + number : null;
            }

            // A list whose wrong entries are named and left out, so the rest of it stands.
            private static void TakeList(JObject from, string name, string wanted, List<string> problems, List<string> into,
                Func<string, string> clean)
            {
                Take(from, name, "a list", problems, value =>
                {
                    var entries = value as JArray;
                    if (entries == null)
                    {
                        return false;
                    }
                    foreach (JToken entry in entries)
                    {
                        string item = clean(entry.ToString());
                        if (item != null)
                        {
                            into.Add(item);
                        }
                        else
                        {
                            problems.Add($"\"{entry}\" in \"{name}\" is not {wanted}, so it counts for nothing");
                        }
                    }
                    return true;
                });
            }

            // A setting the file leaves out has its default and is no mistake. One `take` refuses is.
            private static void Take(JObject from, string name, string wanted, List<string> problems,
                Func<JToken, bool> take)
            {
                JToken value = from.GetValue(name, StringComparison.OrdinalIgnoreCase);
                if (value != null && !take(value))
                {
                    problems.Add($"\"{name}\" should be {wanted}, so its default is used");
                }
            }
        }

        protected override void LoadDefaultConfig()
        {
            config = new PluginConfig();
        }

        protected override void LoadConfig()
        {
            // Oxide writes the defaults to a new file here. A file already there is only read: written back, one mistake
            // in it would cost the owner their key and their list.
            base.LoadConfig();
            var problems = new List<string>();
            try
            {
                config = PluginConfig.Read(Config.ReadObject<JObject>() ?? new JObject(), problems);
            }
            catch (Exception e)
            {
                config = new PluginConfig();
                problems.Add($"the file can't be read, so every default is used: {e.Message}");
            }
            foreach (string problem in problems)
            {
                PrintError($"config left as it is, fix it and reload the plugin: {problem}");
            }
        }

        protected override void SaveConfig()
        {
            Config.WriteObject(config);
        }

        // What players read goes through the Lang API, so an owner can reword or translate it
        protected override void LoadDefaultMessages()
        {
            lang.RegisterMessages(new Dictionary<string, string>
            {
                ["Kicked"] = "This server does not allow connections through a VPN, proxy or Tor.",
                ["KickedCountry"] = "This server is not open to players from your country.",
                ["KickedNetwork"] = "This server does not allow connections from your network.",
            }, this);
        }

        // What an answer means, kept free of Oxide's types so it is tested on its own
        public static class Verdict
        {
            // Many addresses of iCloud Private Relay, WARP and company gateways are on hosting networks or seen in proxy
            // pools as well, so neither counts against a relay: is_relay alone says what becomes of its players.
            private static readonly HashSet<string> NotForRelays = new HashSet<string>
            {
                "is_hosting", "is_resproxy", "is_dcproxy", "is_ispproxy", "is_mobproxy", "is_pubproxy",
            };

            // The kinds a phone network's own address is listed as. It has thousands of people behind it, and one phone with a
            // proxy app, or one public proxy, marks it for all of them.
            private static readonly HashSet<string> PhoneProxies = new HashSet<string>
            {
                "is_resproxy", "is_mobproxy", "is_pubproxy",
            };

            public class Rules
            {
                public IDictionary<string, bool> KickOn = new Dictionary<string, bool>();
                public ICollection<string> KickCountries = new List<string>();
                public ICollection<string> OnlyCountries = new List<string>();
                public ICollection<string> KickNetworks = new List<string>();
                public bool KickPhoneProxies;
            }

            public struct Result
            {
                public bool Kick;
                // What did it, for the log, and which of the messages the player reads.
                public string Why;
                public string Message;
                // Let in though the answer has a proxy, since it is on a phone network.
                public bool Phone;
                // What the config asks for and the key's plan doesn't answer, when the rest of the answer stands.
                public List<string> Missing;
                public string Error;
                public bool Cacheable;
            }

            public static Result Decide(int code, string body, Rules rules)
            {
                if (code != 200)
                {
                    return new Result { Error = Refusal(body) ?? $"HTTP {code}" };
                }
                if (string.IsNullOrWhiteSpace(body))
                {
                    return new Result { Error = "empty answer" };
                }
                JObject answer;
                try
                {
                    answer = JObject.Parse(body);
                }
                catch (JsonException e)
                {
                    return new Result { Error = $"unreadable answer: {e.Message}" };
                }
                if (IsTrue(answer["is_bogon"]))
                {
                    // An address of the owner's own network, which is in no country and on no list.
                    return new Result { Cacheable = true };
                }
                var missing = new List<string>();
                bool phone = false;
                foreach (KeyValuePair<string, bool> flag in rules.KickOn)
                {
                    if (!flag.Value || (IsTrue(answer["is_relay"]) && NotForRelays.Contains(flag.Key)))
                    {
                        continue;
                    }
                    JToken value = answer[flag.Key];
                    if (value == null || value.Type != JTokenType.Boolean)
                    {
                        missing.Add(flag.Key);
                    }
                    else if (IsTrue(value))
                    {
                        if (!rules.KickPhoneProxies && PhoneProxies.Contains(flag.Key) && IsTrue(answer["is_carrier"]))
                        {
                            phone = true;
                            continue;
                        }
                        return Kicked("Kicked", flag.Key);
                    }
                }
                // After the flags, since a VPN's country and network are its own and not the player's.
                string country = Text(answer["location"], "country");
                if (rules.KickCountries.Count + rules.OnlyCountries.Count > 0)
                {
                    if (answer["location"] == null)
                    {
                        missing.Add("country");
                    }
                    // Kept, though no list names it, when nobody knows where the address is.
                    else if (country != null && (rules.KickCountries.Contains(country)
                        || (rules.OnlyCountries.Count > 0 && !rules.OnlyCountries.Contains(country))))
                    {
                        return Kicked("KickedCountry", "country " + country);
                    }
                }
                if (rules.KickNetworks.Count > 0)
                {
                    string number = Text(answer["asn"], "asn");
                    if (answer["asn"] == null)
                    {
                        missing.Add("network");
                    }
                    else if (number != null && rules.KickNetworks.Contains("AS" + number))
                    {
                        return Kicked("KickedNetwork", "network AS" + number);
                    }
                }
                return new Result { Cacheable = true, Missing = missing, Phone = phone };
            }

            private static Result Kicked(string message, string why)
            {
                return new Result { Kick = true, Message = message, Why = why, Cacheable = true };
            }

            // A member of one of the answer's groups, null where the answer has none.
            private static string Text(JToken group, string name)
            {
                var members = group as JObject;
                JToken value = members == null ? null : members[name];
                string text = value is JValue ? value.ToString() : null;
                return string.IsNullOrEmpty(text) ? null : text;
            }

            private static bool IsTrue(JToken value)
            {
                return value != null && value.Type == JTokenType.Boolean && value.Value<bool>();
            }

            // The API's own words for a refusal: whose lookups ran out, a key's or those without one, and what helps.
            private static string Refusal(string body)
            {
                if (string.IsNullOrEmpty(body))
                {
                    return null;
                }
                try
                {
                    JToken error = JObject.Parse(body)["error"];
                    string words = error != null && error.Type == JTokenType.String ? error.Value<string>() : null;
                    return string.IsNullOrWhiteSpace(words) ? null : words;
                }
                catch (JsonException)
                {
                    return null;
                }
            }

            public static bool IsAddress(string text)
            {
                UriHostNameType kind = text == null ? UriHostNameType.Unknown : Uri.CheckHostName(text);
                // CheckHostName takes an IPv6 range for an address.
                return (kind == UriHostNameType.IPv4 || kind == UriHostNameType.IPv6) && !text.Contains("/");
            }

            // Covalence gives the address alone on most games and with its port on some. One address is always one text,
            // as the allowed list, the kept answers and the lookups under way all go by it.
            public static string Address(string raw)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return null;
                }
                raw = raw.Trim().ToLowerInvariant();
                if (raw.StartsWith("["))
                {
                    int end = raw.IndexOf(']');
                    return end > 1 ? OneSpelling(raw.Substring(1, end - 1)) : null;
                }
                int colon = raw.IndexOf(':');
                if (colon > 0 && colon == raw.LastIndexOf(':'))
                {
                    return raw.Substring(0, colon);
                }
                return OneSpelling(raw);
            }

            // IPv6 can be written many ways, and a server that takes both kinds writes IPv4 as IPv6 (::ffff:203.0.113.7).
            private static string OneSpelling(string text)
            {
                const string Mapped = "::ffff:";
                Uri uri;
                string shortest = Uri.CheckHostName(text) == UriHostNameType.IPv6 && IsAddress(text)
                    && Uri.TryCreate("http://[" + text + "]/", UriKind.Absolute, out uri) ? uri.Host.Trim('[', ']') : text;
                foreach (string spelling in new[] { shortest, text })
                {
                    if (spelling.StartsWith(Mapped) && Uri.CheckHostName(spelling.Substring(Mapped.Length)) == UriHostNameType.IPv4)
                    {
                        return spelling.Substring(Mapped.Length);
                    }
                }
                return shortest;
            }
        }
    }
}

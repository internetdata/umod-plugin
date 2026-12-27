# [<img src="https://s3.internetdata.io/internetdata-public/brand/mark.svg" alt="InternetData" height="28"/>](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) InternetData for uMod

[![license](https://img.shields.io/github/license/internetdata/umod-plugin)](LICENSE)

Run a Rust server for the countries you choose, and keep Tor, VPNs and whole networks out of it. It's one file for Oxide and Carbon that looks up each player's IP address with [InternetData](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) as they join, and kicks the ones your rules name. It works for 7 Days to Die, Hurtworld and the other games Oxide runs too.

## Getting Started

1. Download `InternetData.cs` from [the latest release](https://github.com/internetdata/umod-plugin/releases/latest) and put it in `oxide/plugins`, or `carbon/plugins` on Carbon. The server loads it by itself and writes a config, `oxide/config/InternetData.json` (`carbon/configs` on Carbon).
2. Get [a free key](https://app.internetdata.io/auth/signup?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin), which takes no card, and put it in the config as `ApiKey`.
3. Name your countries. A server for Brazil and its neighbors:

```json
"Only countries": ["BR", "AR", "UY", "PY"],
```

4. Reload it with `oxide.reload InternetData`, or `c.reload InternetData` on Carbon.

When someone joins from anywhere else, the console says so:

```text
[InternetData] Moose (93.104.1.2) kicked: country DE
```

## Settings

| Setting | What it does |
| --- | --- |
| `ApiKey` | Your key. |
| `Only countries` | The only countries that can play, as two-letter codes. Leave it empty for all of them. |
| `Kick countries` | Countries that can't. |
| `Kick networks` | Networks that can't, by AS number, such as `AS14061`. [Look up a player's IP address](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) to find theirs. |
| `Kick on` | The kinds of connection to kick, each `true` or `false`. Only `is_tor` is on at first. |
| `Kick proxies on phone networks` | `false` lets in a home or mobile proxy when it's on a phone network, because thousands of phones share that IP address and one with a proxy app marks it for all. |
| `Allowed addresses` | IP addresses that are never checked. It takes no ranges. |
| `Cache minutes` | How long an answer is kept, 60 minutes at first. A player who comes back in that time costs no lookup. |

Countries, networks, `is_tor` and `is_relay` work with every key. `is_vpn`, `is_hosting` and the five kinds of proxy take [a paid plan](https://internetdata.io/pricing?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin). If you turn on one your key doesn't answer, it kicks nobody and the console tells you once.

Leave `is_relay` off unless people get around your bans with it. Cloudflare WARP is a relay, and plenty of players have it on all the time.

## Let someone in anyway

Give a player or a group the `internetdata.bypass` permission, and they're never checked:

```text
oxide.grant user STEAM_ID internetdata.bypass
oxide.grant group admin internetdata.bypass
```

On Carbon it's `c.grant`.

## What a player sees

A plugin only hears about a player once they've connected, and waiting for an answer would freeze the game for everyone. They're in for a moment, five seconds at most, and then they read one of three messages, such as "This server is not open to players from your country." You can change or translate all three in `oxide/lang/en/InternetData.json`, or `carbon/lang/en` on Carbon.

If a lookup fails or your quota is used up, players get in, and the console says `let in, not checked` and why.

## What it sends

Each player's IP address goes to `https://api.internetdata.io` with your key and the plugin's name and version. Their name and Steam ID stay on your server. [Our privacy policy](https://internetdata.io/privacy?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) says what we keep, and you can write to support@internetdata.io.

## Other Libraries

There are official InternetData client libraries available for many languages including PHP, Python, Go, Java, and Ruby. See our GitHub at https://github.com/internetdata for more.

## About InternetData

Geolocation, anonymity, ownership, network, service and domain data for any IP address, AS or domain, by API or as databases you download.

[<picture><source media="(prefers-color-scheme: dark)" srcset="https://s3.internetdata.io/internetdata-public/brand/logo-dark.svg"><img src="https://s3.internetdata.io/internetdata-public/brand/logo.svg" alt="InternetData" height="40"/></picture>](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin)

## License

This project is licensed under the [MIT License](LICENSE).

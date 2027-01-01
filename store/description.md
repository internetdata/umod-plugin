**This plugin needs an outside service:** it looks up each player's IP address with InternetData's API (`api.internetdata.io`). A free key takes no card. VPN, proxy and hosting checks take a paid plan, and everything else here works with the free key.

**Choose which countries can play on your server.** InternetData looks up each player as they join and kicks the ones you don't want: by country, by network, or because they came through Tor, a VPN or a proxy.

## What you can do

- Open a server to the countries you name and nobody else, or keep a few countries out
- Kick a whole network by its AS number, such as a hosting company your cheaters rent from
- Kick Tor, and with a paid plan VPNs, hosting networks and five kinds of proxy
- Let trusted players skip the check with a permission, or list their IP addresses
- Change or translate what a kicked player reads

## Set it up

1. Copy `InternetData.cs` into `oxide/plugins` (`carbon/plugins` on Carbon). The server loads it without a restart.
2. Put a free key from https://app.internetdata.io in `ApiKey` in the config.
3. Fill in `Only countries` or `Kick countries`, then reload the plugin.

## Good to know

- Players are kicked just after they join. A plugin only hears about a player once they've connected, and they can be in for up to 5 seconds.
- If a lookup fails or your quota is used up, players get in and the console says why.
- Players who join together from one IP address cost one lookup, and an answer is kept for an hour.
- A home, mobile or public proxy on a phone network is let in at first, since thousands of phones share that IP address.

## Permission

- `internetdata.bypass`: the player is never checked. `oxide.grant group admin internetdata.bypass`, or `c.grant` on Carbon.

There are no commands.

## Configuration

`oxide/config/InternetData.json` (`carbon/configs` on Carbon), as the plugin first writes it, less its two notes:

```json
{
  "ApiKey": "",
  "Kick countries": [],
  "Only countries": [],
  "Kick networks": [],
  "Kick on": {
    "is_tor": true,
    "is_vpn": false,
    "is_relay": false,
    "is_resproxy": false,
    "is_ispproxy": false,
    "is_dcproxy": false,
    "is_mobproxy": false,
    "is_pubproxy": false,
    "is_hosting": false
  },
  "Kick proxies on phone networks": false,
  "Allowed addresses": [],
  "Cache minutes": 60
}
```

- `Only countries` and `Kick countries`: two-letter codes, such as `"BR"`
- `Kick networks`: AS numbers, such as `"AS14061"`
- `Kick on`: turn each kind of connection on or off
- `Allowed addresses`: IP addresses that are never checked, with no ranges
- `Cache minutes`: how long an answer is kept

## Messages

`oxide/lang/en/InternetData.json` (`carbon/lang/en` on Carbon):

```json
{
  "Kicked": "This server does not allow connections through a VPN, proxy or Tor.",
  "KickedCountry": "This server is not open to players from your country.",
  "KickedNetwork": "This server does not allow connections from your network."
}
```

## What it sends

Each player's IP address, your key and the plugin's name and version, to `api.internetdata.io`. Names and Steam IDs stay on your server. Privacy policy: https://internetdata.io/privacy

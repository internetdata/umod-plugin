# Changelog

What each release changed for you, newest first. Each line is a commit's summary, linked to its full description and diff.

## 0.1.2 - 2027-01-01

### Fixes

- Let in a public proxy on a mobile carrier's IP address by default, as a residential or mobile proxy there already was. Thousands of phones share the address, and one in nine public proxies is on one. The server's log names each. To keep kicking them, set `Kick proxies on phone networks` to `true` ([`20bceeb`](https://github.com/internetdata/umod-plugin/commit/20bceeb08c62a3b09ca51a40cf26e50b805429e8))

## 0.1.1 - 2026-12-28

### Fixes

- Never look up a player at an allowed IPv4 address the server writes as IPv6, in two more spellings, such as `::ffff:cb00:7107` ([`dbe7715`](https://github.com/internetdata/umod-plugin/commit/dbe7715fbeedfd00ed6082e59de580b155260e38))

## 0.1.0 - 2026-12-27

### Features

- Look up each player's IP address as they join a Rust, 7 Days to Die or Hurtworld server on Oxide or Carbon, and kick for Tor, a VPN, a proxy or a hosting network ([`62f2bef`](https://github.com/internetdata/umod-plugin/commit/62f2befe14fe4b8e7c602d04ba64d9dd6e34b60c))
- Open a server to the countries you name, or keep some out, and kick whole networks by their AS number ([`208cbc7`](https://github.com/internetdata/umod-plugin/commit/208cbc7b355d3fb3591af9e3d670ca13eec7786b))
- Say in the console when a list of countries has none it knows, and take an IP address in any spelling ([`fe76dc5`](https://github.com/internetdata/umod-plugin/commit/fe76dc507518a09b45034f88cdfac32ebe8c0182))

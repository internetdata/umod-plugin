# [<img src="https://s3.internetdata.io/internetdata-public/brand/mark.svg" alt="InternetData" height="28"/>](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) InternetData for uMod

[![license](https://img.shields.io/github/license/internetdata/umod-plugin)](LICENSE)

The official [InternetData](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) plugin for uMod servers: Rust, 7 Days to Die, Hurtworld and the other games Oxide or Carbon runs. It checks each player's address as they join and keeps out the ones you choose.

## Getting Started

Copy `InternetData.cs` into your server's `oxide/plugins` folder (`carbon/plugins` on Carbon). The server compiles it and writes its config to `oxide/config/InternetData.json`.

It works without a key. A free key from [app.internetdata.io](https://app.internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) goes in the config's `ApiKey`.

## What it sends

The address of each player who joins, to `https://api.internetdata.io`, with your key when you set one. Nothing else: no name, no Steam ID. Our privacy policy is at [internetdata.io/privacy](https://internetdata.io/privacy?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin), and questions go to support@internetdata.io.

## Other Libraries

There are official InternetData client libraries available for many languages including PHP, Python, Go, Java, and Ruby. See our GitHub at https://github.com/internetdata for more.

## About InternetData

Geolocation, anonymity, ownership, network, service and domain data for any IP address, AS or domain, by API or as databases you download.

[<picture><source media="(prefers-color-scheme: dark)" srcset="https://s3.internetdata.io/internetdata-public/brand/logo-dark.svg"><img src="https://s3.internetdata.io/internetdata-public/brand/logo.svg" alt="InternetData" height="40"/></picture>](https://internetdata.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin)

## License

This project is licensed under the [MIT License](LICENSE).

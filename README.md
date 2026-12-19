# SlappyHook

a dalamud plugin with a cleaner interface for [Slappy & Grabby](https://github.com/CandyAppleUwU/SlappyGrabby) (18+).
it swaps slappy's windows for its own: the main window, dps, settings, sync, and the small ones like leash, carry, hold
hands and dangle. slappy still does everything, so you need it installed.

nothing in the game or in slappy gets patched. slappyhook reads the running slappy and uses its `/slappy` commands.

## install

in Dalamud Settings > Experimental > Custom Plugin Repositories, add

```
https://raw.githubusercontent.com/fakegoober/dalamud-plugins/main/repo.json
```

then install SlappyHook from the plugin list. it's not in the official repo, plugins there can't read another plugin's
internals.

## good to know

- 18+ is off until you turn it on.
- `/slappyhook` opens a status window. it shows if slappy was found and if everything slappyhook needs is in your
  version. "Copy report" gives you something to paste in a bug report, without names or codes.
- Settings > Interface > "Use Dalamud theme" drops slappy's colours.
- Settings > Interface > "Replace Slappy's windows" turns slappyhook's windows off.
- Settings > Help > "Replay tutorial" runs the tutorials again.

## building

`dotnet build -c Release` in `SlappyHook/`, with the .NET 10 SDK and dalamud's dev files. see `docs/code.md` for where
everything is.

## Credits

- **Slappy & Grabby** by CandyApple, GPL-3.0. the colours and the look come from there, and
  slappy does all the work.
- **Discord icon** (`Data/discord.a8.gz`): Font Awesome Free by Fonticons, Inc.,
  <https://fontawesome.com>, licensed CC BY 4.0 (<https://creativecommons.org/licenses/by/4.0/>).
  Rendered from the brands glyph as an alpha mask (`scripts/render-discord.py`); not otherwise changed.
- **Ko-fi icon** (`Data/kofi.a8.gz`): the cup with a heart, drawn for SlappyHook from plain shapes after
  Ko-fi's logo (`scripts/render-kofi.py`), only to link to Slappy's Ko-fi page. Ko-fi and its cup logo
  are trademarks of Ko-fi Labs Limited.
- **DPS button icons** (`Data/dps/`, rendered by `scripts/render-dps-icons.py`): cat and hands
  from Material Design Icons by Pictogrammers, Apache License 2.0 (<https://pictogrammers.com/library/mdi/>);
  lips by Lorc and peach by Delapouite from <https://game-icons.net>, licensed CC BY 3.0
  (<https://creativecommons.org/licenses/by/3.0/>), without their black background; eggplant from Fluent
  Emoji by Microsoft, MIT License (<https://github.com/microsoft/fluentui-emoji>).
  Melons: Twemoji's melon by Twitter, Inc. and other contributors, CC BY 4.0
  (<https://creativecommons.org/licenses/by/4.0/>, <https://github.com/twitter/twemoji>), changed: made one colour
  (its stripes cut out), and drawn twice, the second half over the first.
- Other icons: Font Awesome Free, as bundled with Dalamud.

## License

GPL-3.0-or-later, see `LICENSE`.

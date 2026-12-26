# SlappyHook

a cleaner interface for [Slappy & Grabby](https://github.com/CandyAppleUwU/SlappyGrabby) (18+). slappy still does
everything, slappyhook only swaps its windows.

## what it does

- new main window, dps, settings and sync
- small windows for leash, carry, hold hands, dangle, faces, hand signs, props, your status, the phone and toys
- three themes: Default, Dalamud and Catppuccin Mocha

## install

1. type `/xlsettings` in game, open **Experimental** and add this link under **Custom Plugin Repositories**:

```
https://raw.githubusercontent.com/fakegoober/dalamud-plugins/main/repo.json
```

2. click **+**, then save
3. type `/xlplugins`, search for **SlappyHook** and install it

you need Slappy & Grabby.

## good to know

- 18+ is off until you turn it on.
- nothing in the game or in slappy gets patched.
- `/slappyhook` shows if slappy was found. "Copy report" there gives you something to paste in a bug report, without
  names or codes.
- `/slappyhook bar` shows a small bar with your favorite buttons. pick them in Settings > Interface.
- Settings > Interface > "Replace Slappy's windows" turns slappyhook's windows off.

build with `dotnet build -c Release` in `SlappyHook/`. `docs/code.md` says where everything is.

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

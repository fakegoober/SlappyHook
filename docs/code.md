# how the code is laid out

slappyhook draws its own windows and leaves the work to slappy. nothing is hooked or patched: it finds the running
slappy, reads and calls it by reflection, and closes slappy's windows when they open so ours can show.

- `Plugin.cs` starts everything and runs once a frame. `Plugin.Windows.cs` opens our windows, from a button or in place
  of one of slappy's. `Plugin.Tours.cs` has the tutorials and the 18+ question.
- `Slappy/` is the only part that knows slappy. the windows only use `ISlappy`, `ReflectionSlappy` does the work.
- `Windows/Main`, `Windows/Dps` and `Windows/Settings` are the three big windows, `Windows/Small` is leash, balloon,
  carry, hold hands, dangle and the rest. `SmallPlaces` decides where those sit.
- `Windows/StatusWindow.cs` is what `/slappyhook` opens.
- `Ui/` is everything the windows draw with. colours are only in `Ui/Theme.cs`, words only in `Ui/Words/`.
- `Testing/` is the self test and the sample data for debug mode.

## when slappy updates

caught up with slappy 0.1.1933.

- every slappy member we use is in the list in `ReflectionSlappy.cs`. one that's gone only turns off what needs it, and
  the status window shows which.
- a member that only some versions have also goes in `Optional`.
- new settings show up under "New from Slappy" by themselves. add them to `KnownSettings.cs` once they have a control.
- it reads whichever `GrabbySlappy` is loaded, a dev build or the released one. both can have the same version number, so
  look for a feature's setting (like `HideLockNote`), never for a version. controls whose setting is missing are grey, with
  "This Slappy version doesn't have this setting.".
- a label that slappy renamed (Up / down mirror became Mirror grab) switches by the same test: `Words.Renamed`.

## checks

- `scripts/check-colours.sh` fails if a colour is named outside `Ui/Theme.cs`.
- only run the self test during ui polish or when asked for, not after every change.
- it goes through the default and dalamud themes. catppuccin lays out like the default, so it's skipped.
- `scripts/selftest.sh` needs the game running, with slappyhook as a dev plugin that reloads by itself. it draws every
  window in every state and checks that all text fits. your own windows and settings are left alone.
- debug mode (Settings > Help): ctrl+alt+click a button to open its window with sample data.

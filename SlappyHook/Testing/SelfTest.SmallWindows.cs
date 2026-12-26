#if SELFTEST
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using SlappyHook.Windows;

namespace SlappyHook;

internal sealed partial class SelfTest
{
    /// <summary>the small windows in made up states, plus catching slappy's windows</summary>
    internal sealed class SmallWindows
    {
        private readonly LeashWindow leash;
        private readonly CarryWindow carry;
        private readonly HoldHandsWindow hold;
        private readonly DangleWindow dangle;
        private readonly Func<string, bool> slappyOpen;
        private readonly Action<string, bool> setSlappyOpen;
        public Action? CatchNow { get; set; }
        private readonly List<Action> steps = new();
        private int step, beside;
        private ReflectionSlappy slappy = null!;
        public int CatchFailures, SettingsMissing, States;

        public SmallWindows(LeashWindow leash, CarryWindow carry, HoldHandsWindow hold, DangleWindow dangle,
            Func<string, bool> slappyOpen, Action<string, bool> setSlappyOpen)
        {
            this.leash = leash;
            this.carry = carry;
            this.hold = hold;
            this.dangle = dangle;
            this.slappyOpen = slappyOpen;
            this.setSlappyOpen = setSlappyOpen;
        }

        private string? prevState;
        private bool[] openWas = Array.Empty<bool>();

        /// <summary>your own open windows, put back by <see cref="Restore"/></summary>
        public void Save() => openWas = new[] { leash.IsOpen, leash.Panel.IsOpen, carry.IsOpen, hold.IsOpen, dangle.IsOpen };

        public void Restore()
        {
            if (openWas.Length == 0) return;
            (leash.IsOpen, leash.Panel.IsOpen, carry.IsOpen, hold.IsOpen, dangle.IsOpen) =
                (openWas[0], openWas[1], openWas[2], openWas[3], openWas[4]);
        }

        private void Box(SmallWindow w, bool expect, string part, bool? open = null)
        {
            var on = open ?? expect;
            var old = w == leash && leash.TestGposeLeash;
            w.ShowPart(on && !old ? part : null);
            if (w.Side is { } side)
            {
                side.IsOpen = on && old;
                side.MeasureCatalogueNext = on && old;
            }
            expectPanel = expect && old ? w : null;
        }

        private void State(string what, Action set)
        {
            steps.Add(() =>
            {
                LogSize();
                prevState = what;
                set();
                States++;
                Plugin.Log.Information($"SelfTest window state: {what}");
            });
        }

        public void Start(ReflectionSlappy s, bool replacing, MainWindow main)
        {
            slappy = s;
            steps.Clear();
            step = 0;
            CheckLists();
            Samples.LeashSample LS(string name) => Samples.Leash[Samples.LeashIndex(name)];
            foreach (var x in Samples.Leash.Where(x => x.Walk == 0 && !x.Gpose && x.Name != "Balloon"))
            foreach (var box in new[] { false, true })
                State(x.What + (box ? ", look box open" : ""), () =>
                {
                    leash.TestPlaces = x.Places; leash.TestInHand = x.InHand; leash.TestWalk = 0; leash.IsOpen = true; leash.MeasureCatalogueNext = true;
                    Box(leash, box, Words.ChainAndLook);
                });
            State(LS("Balloon").What + ", look box open", () =>
            {
                leash.TestPlaces = LS("Balloon").Places; Box(leash, true, Words.ChainAndLook);
            });
            State(LS("Walking Free").What, () =>
            {
                leash.TestPlaces = LS("Walking Free").Places; leash.TestWalk = 2; Box(leash, false, ""); leash.ShowPart(Words.Walking);
            });
            State("Leash: GPose, leashes between characters", () =>
            {
                leash.TestWalk = 0; leash.TestPlaces = Array.Empty<LeashPlace>(); leash.TestGposeLeash = true; leash.IsOpen = true; leash.MeasureCatalogueNext = true;
                leash.Panel.IsOpen = false; expectPanel = null;
            });
            State("Leash: GPose, look box open", () => Box(leash, true, Words.ChainAndLook));
            State("Leash closed", () =>
            {
                leash.IsOpen = false; expectPanel = null;
                leash.TestPlaces = null; leash.TestGposeLeash = false;
            });
            State("Leash closed: look box closed with it", () =>
            {
                if (leash.Panel.IsOpen) { PanelFaults++; Plugin.Log.Warning("SelfTest side panel OFF: still open after the leash window closed"); }
                else Plugin.Log.Information("SelfTest side panel closed with the leash window");
            });
            var carryStates = Samples.Carry.Select(x => (x.What, x.Places)).ToArray();
            foreach (var (what, places) in carryStates)
            foreach (var box in new[] { false, true })
                State(what + (box ? ", position box open" : ""), () =>
                {
                    carry.TestPlaces = places; carry.IsOpen = true; carry.MeasureCatalogueNext = true;
                    Box(carry, box && places.Any(p => !p.Asking), Words.Position, box);
                });
            State("Carry closed", () => { carry.IsOpen = false; carry.TestPlaces = null; expectPanel = null; });
            var holdStates = Samples.Hold.Select(x => (x.What, x.Hands)).ToArray();
            foreach (var (what, hands) in holdStates)
                State(what, () => { hold.TestHands = hands; hold.IsOpen = true; hold.MeasureCatalogueNext = true; hold.ShowPart(Words.Position); });
            State("Hold hands closed", () => { hold.IsOpen = false; hold.TestHands = null; });
            DebugSetting(main);
            foreach (var w in new SmallWindow[] { leash, carry, hold }) DebugWindow(w);
            // these run next to the main and dps windows' steps. dangle doesn't, the dps window draws its body
            beside = steps.Count;
            State("Dangle", () => { dangle.TestMode = true; dangle.TestGpose = false; dangle.IsOpen = true; dangle.MeasureCatalogueNext = true; dangle.ShowPart(Words.PartsName); });
            State("Dangle: in GPose", () => { dangle.TestGpose = true; });
            State("Dangle: live", () => { dangle.TestMode = false; dangle.TestGpose = false; });
            State("Dangle closed", () => dangle.IsOpen = false);
            foreach (var w in new SmallWindow[] { carry, hold, leash, dangle }.Concat(ActionWindows))
            {
                State(w.WindowName.Split("###")[0] + ": keys", () => { w.IsOpen = true; w.ShowPart(Words.KeysPart); w.MeasureCatalogueNext = true; });
                State(w.WindowName.Split("###")[0] + ": keys closed", () => { w.ShowPart(null); w.IsOpen = false; });
            }
            foreach (var face in ActionWindows.OfType<IdleFaceWindow>())
            {
                State("Face: two mixed, some saved", () => { face.TestMix = true; face.IsOpen = true; });
                State("Face: mixed closed", () => { face.TestMix = false; face.IsOpen = false; });
            }
            foreach (var toys in ActionWindows.OfType<ToyboxWindow>())
            {
                State("Toys: open", () => { toys.TestOut = true; toys.IsOpen = true; });
                State("Toys: closed", () => { toys.TestOut = false; toys.IsOpen = false; });
            }
            foreach (var phone in ActionWindows.OfType<PhoneWindow>())
            {
                State("Phone: out, groups open", () => { phone.TestOut = true; phone.IsOpen = true; });
                State("Phone: closed", () => { phone.TestOut = false; phone.IsOpen = false; });
            }
            foreach (var props in ActionWindows.OfType<PropsWindow>())
            {
                State("Props: a drink", () => { props.TestHeld = 0; props.IsOpen = true; });
                State("Props: a smoke", () => { props.TestHeld = 1; });
                State("Props: a painted one", () => { props.TestHeld = 3; });
                State("Props: empty hand", () => { props.TestHeld = 2; });
                State("Props: drunk and high", () => { props.ShowPart(Words.PropFeelsPart); });
                State("Props: with pairs", () => { props.ShowPart(Words.PropPairsPart); });
                State("Props: closed", () => { props.ShowPart(null); props.TestHeld = null; props.IsOpen = false; });
            }
            foreach (var status in ActionWindows.OfType<NameStatusWindow>())
            {
                State("Status: one on", () => { status.TestOn = true; status.IsOpen = true; });
                State("Status: closed", () => { status.TestOn = false; status.IsOpen = false; });
            }
            foreach (var signs in ActionWindows.OfType<SignsWindow>())
            {
                State("Signs: pointing", () => { signs.TestPoint = true; signs.IsOpen = true; });
                for (var i = 0; i < SignsWindow.DuoSamples.Length; i++)
                {
                    var at = i;
                    State($"Signs: pair emotes, sample {at + 1}", () => { signs.TestPoint = false; signs.TestDuo = at; signs.IsOpen = true; });
                }
                State("Signs: closed", () => { signs.TestPoint = false; signs.TestDuo = null; signs.IsOpen = false; });
            }

            var statusWas = false;
            State("Status window", () => { statusWas = Status!.IsOpen; Status.IsOpen = true; });
            State("Status window closed", () => Status!.IsOpen = statusWas);
            DebugWindow(dangle);
            State("Quick bar", () => { if (Bar != null) Bar.Testing = true; });
            State("Quick bar closed", () => { if (Bar != null) Bar.Testing = false; });
            HeartSteps();
            DebugSteps(main);
            if (!replacing || !SelfTest.WindowChecks)
            {
                Plugin.Log.Information("SelfTest catch skipped (situational): window checks not asked for, or Replace Slappy's windows is off.");
                return;
            }
            // slappy closes its empty windows itself, so check right after opening
            var now = new List<Action>();
            foreach (var (id, ours, name) in new (string, Dalamud.Interface.Windowing.Window, string)[]
                     {
                         ("###GrabbySlappyLeashPick", leash, "Which leash?"), ("###GrabbySlappyLeashes", leash, "Leashes"),
                         ("###GrabbySlappyBalloons", (Dalamud.Interface.Windowing.Window?)Balloon ?? leash, "Balloons"), ("###GrabbySlappyCarry", carry, "Carrying"),
                         ("###GrabbySlappyHoldHands", hold, "Holding hands"), ("###GrabbySlappyDangle", dangle, "Loose Limbs"),
                         ("###GrabbySlappyOptions", main, "Settings"), ("###GrabbySlappyDpsConfig", (Dalamud.Interface.Windowing.Window?)Dps ?? main, "Configure Holes"),
                         ("###GrabbySlappyCages", (Dalamud.Interface.Windowing.Window?)Dps ?? main, "Cages"),
                         ("###GrabbySlappyRemoteToy", (Dalamud.Interface.Windowing.Window?)Remote ?? main, "Toy remote"), ("###SlappyPairPermissions", main, "Permissions"),
                     })
            {
                now.Add(() =>
                {
                    ours.IsOpen = false;
                    setSlappyOpen(id, true);
                    CatchNow?.Invoke();
                    var ok = !slappyOpen(id) && ours.IsOpen;
                    if (ok) Plugin.Log.Information($"SelfTest catch OK: Slappy's {name} window replaced by ours");
                    else { CatchFailures++; Plugin.Log.Warning($"SelfTest catch FAILED: Slappy's {name} window replaced by ours"); }
                    setSlappyOpen(id, false);
                    ours.IsOpen = false;
                });
            }
            steps.Add(() => now.ForEach(a => a()));
            // these two stay open, so go through a real frame too
            foreach (var (id, ours, name) in new (string, Dalamud.Interface.Windowing.Window, string)[]
                     { ("###GrabbySlappyLeashPick", leash, "Which leash?"), ("###GrabbySlappyDangle", dangle, "Loose Limbs"), ("###GrabbySlappyOptions", main, "Settings") })
            {
                steps.Add(() => { ours.IsOpen = false; setSlappyOpen(id, true); });
                steps.Add(() =>
                {
                    var ok = !slappyOpen(id) && ours.IsOpen;
                    if (ok) Plugin.Log.Information($"SelfTest catch OK: Slappy's {name} window caught on the next frame");
                    else { CatchFailures++; Plugin.Log.Warning($"SelfTest catch FAILED: Slappy's {name} window caught on the next frame"); }
                    setSlappyOpen(id, false);
                    ours.IsOpen = false;
                });
            }
        }

        public DpsWindow? Dps { get; set; }

        public SmallWindow[] ActionWindows { get; set; } = Array.Empty<SmallWindow>();
        /// <summary>the toy remote, for catching slappy's</summary>
        public SmallWindow? Remote { get; set; }

        public LeashWindow? Balloon { get; set; }
        public StatusWindow? Status { get; set; }
        public HeartOverlay? Heart { get; set; }
        public QuickBarOverlay? Bar { get; set; }
        public int DebugFaults;

        /// <summary>our climax heart: its samples, then holding slappy's off and giving it back</summary>
        private void HeartSteps()
        {
            if (Heart is not { } heart) return;
            var before = 0;
            steps.Add(() => { before = heart.Drawn; HeartOverlay.Measure(); });
            for (var i = 0; i < HeartOverlay.Samples.Length; i++)
            {
                var at = i;
                steps.Add(() => heart.Sample = at);
            }
            steps.Add(() =>
            {
                heart.Sample = null;
                var n = heart.Drawn - before;
                if (n >= HeartOverlay.Samples.Length) Plugin.Log.Information($"SelfTest heart: {HeartOverlay.Samples.Length} samples drawn ({string.Join(", ", HeartOverlay.Samples)})");
                else DebugFault($"FAILED: heart samples drawn {n} of {HeartOverlay.Samples.Length}");
            });
            object? fieldWas = null;
            var realWas = false;
            var held = "";
            steps.Add(() => { fieldWas = slappy.GetSetting("ClimaxUi", true); realWas = slappy.ClimaxUiShown; SelfTest.HeartHold = true; });
            steps.Add(() =>
            {
                held = slappy.HeartTaken && slappy.GetSetting("ClimaxUi", true) is false && slappy.ClimaxUiShown == realWas ? "" : "not held";
                SelfTest.HeartHold = false;
            });
            steps.Add(() =>
            {
                var back = !slappy.HeartTaken && Equals(slappy.GetSetting("ClimaxUi", true), fieldWas);
                if (held == "" && back) Plugin.Log.Information($"SelfTest heart hold: Slappy's Climax UI held off while ours shows, back to {fieldWas} after");
                else DebugFault($"FAILED: heart hold {held} {(back ? "" : $"not given back ({slappy.GetSetting("ClimaxUi", true)}, was {fieldWas})")}");
            });
        }

        private void DebugFault(string what)
        {
            DebugFaults++;
            Plugin.Log.Warning("SelfTest debug " + what);
        }

        /// <summary>
        /// opens every window the way ctrl+alt+click does, checks the debug line, and that closing brings
        /// the real state back
        /// </summary>
        private void DebugSetting(MainWindow main)
        {
            steps.Add(() =>
            {
                var shown = main.Settings.Pages.First(p => p.Id == "help").Controls.Any(c => c.Label == Words.DebugModeLabel);
                var off = !new Configuration().DebugMode;
                if (shown && off) Plugin.Log.Information("SelfTest debug mode setting: on Settings > Help, off by default");
                else DebugFault($"setting FAILED: on the Help page {shown}, off by default {off}");
                DebugMode.Measure();
            });
        }

        private void DebugWindow(SmallWindow w)
        {
            var name = w == leash ? "Leash" : w.WindowName.Split("###")[0];
            for (var i = 0; i < w.SampleNames.Length; i++)
            {
                var at = i;
                var what = $"Debug {name}: {w.SampleNames[at]}";
                State(what, () =>
                {
                    CheckDebugLine();
                    w.OpenDebug(at);
                    w.MeasureCatalogueNext = true;
                    debugCheck = (what, () => w.DebugLinesDrawn);
                });
            }
            State($"Debug {name} closed", () => { CheckDebugLine(); w.IsOpen = false; });
            steps.Add(() =>
            {
                if (w.Debugging || w.Testing) DebugFault($"FAILED: the {name} window still shows sample data after closing");
                else Plugin.Log.Information($"SelfTest debug {name}: {w.SampleNames.Length} sample states drawn with the debug line, live again after closing");
            });
        }

        private void DebugSteps(MainWindow main)
        {
            if (Dps is { } dps)
            {
                var dpsWas = dps.IsOpen;
                for (var i = 0; i < Words.DebugGposeStates.Length; i++)
                {
                    var at = i;
                    var what = $"Debug DPS: {Words.DebugGposeStates[at]}";
                    steps.Add(() =>
                    {
                        CheckDebugLine();
                        dps.OpenDebug(at);
                        debugCheck = (what, () => dps.DebugLinesDrawn);
                    });
                }
                steps.Add(() => { CheckDebugLine(); dps.IsOpen = false; });
                steps.Add(() =>
                {
                    if (dps.Debugging || dps.TestGpose) DebugFault("FAILED: the DPS window still shows sample data after closing");
                    else Plugin.Log.Information($"SelfTest debug DPS: {Words.DebugGposeStates.Length} sample states drawn with the debug line, live again after closing");
                    dps.IsOpen = dpsWas;
                });
            }
            var syncCount = Samples.Sync().Count;
            var mainWas = false;
            steps.Add(() => { mainWas = main.IsOpen; main.OpenSyncDebug(); });
            for (var i = 0; i < syncCount; i++)
            {
                var at = i;
                steps.Add(() =>
                {
                    CheckDebugLine();
                    main.Settings.OpenSyncDebug(at);
                    debugCheck = ($"Debug Settings > Sync: state {at}", () => main.Settings.SyncDebugLinesDrawn);
                });
            }
            steps.Add(() => { CheckDebugLine(); main.SelectTab(0); });
            steps.Add(() =>
            {
                if (main.Settings.SyncDebugging || main.Sync.Test != null) DebugFault("FAILED: Settings > Sync still shows sample data on the Slappy tab");
                else Plugin.Log.Information($"SelfTest debug Settings > Sync: {syncCount} sample states drawn with the debug line, live again on the Slappy tab");
                main.IsOpen = mainWas;
            });
        }

        private (string What, Func<int> Lines)? debugCheck;

        private void CheckDebugLine()
        {
            if (debugCheck is not { } c) return;
            debugCheck = null;
            if (c.Lines() == 0) DebugFault($"line MISSING: {c.What}");
        }

        private SmallWindow? expectPanel;
        public int PanelFaults;

        private void LogSize()
        {
            if (prevState == null || prevState.Contains("closed")) return;
            foreach (var w in new SmallWindow[] { leash })
            {
                if (w.Side is not { } box) continue;
                var name = w.WindowName.Split("###")[0].ToLowerInvariant();
                if (w == expectPanel)
                {
                    // the side box has to touch its window
                    if (w.SideSize == null) { PanelFaults++; Plugin.Log.Warning($"SelfTest side panel OFF: not drawn beside the {name} window ({prevState})"); }
                    else if (MathF.Abs(box.AttachOffset) >= 0.5f)
                    {
                        PanelFaults++;
                        Plugin.Log.Warning($"SelfTest side panel OFF: {box.AttachOffset:0.0} px from the {name} window's edge ({prevState})");
                    }
                    else Plugin.Log.Information($"SelfTest side panel attached {(box.OnLeft ? "left" : "right")} of the {name} window, {box.AttachOffset:0.0} px off, " +
                                                $"tops {box.LastPos.Y - w.LastPos.Y:0} px apart ({prevState})");
                }
                else if (w.SideSize != null && w.IsOpen) { PanelFaults++; Plugin.Log.Warning($"SelfTest side panel OFF: drawn beside the {name} window while closed ({prevState})"); }
            }
            foreach (var w in new SmallWindow[] { leash, carry, hold, dangle }.Concat(ActionWindows))
                if (w.IsOpen && w.LastSize.X > 0)
                {
                    sizes[$"{Theme.Current.Name}|{prevState}|{(w == leash ? "Leash" : w.WindowName.Split("###")[0])}"] = w.LastSize;
                    Plugin.Log.Information($"SelfTest situational size {Theme.Current.Name}: {prevState}: {w.WindowName.Split("###")[0]} {w.LastSize.X:0}x{w.LastSize.Y:0}" +
                                           (w.SideSize is { } side ? $", side panel {side.X:0}x{side.Y:0}" : ""));
                }
        }

        private readonly Dictionary<string, System.Numerics.Vector2> sizes = new();
        public int AskingFaults;

        /// <summary>waiting for a yes must not make a window bigger</summary>
        public void CheckAskingSizes()
        {
            string L(string name) => Samples.Leash[Samples.LeashIndex(name)].What;
            string C(string name) => Samples.Carry.First(x => x.Name == name).What;
            string Hh(string name) => Samples.Hold.First(x => x.Name == name).What;
            var pairs = new (string Window, string Asking, string Same)[]
            {
                ("Leash", L("Asking"), L("One")), ("Leash", L("Asking") + ", look box open", L("One") + ", look box open"),
                ("Leash", L("Balloon asking") + ", look box open", L("Balloon") + ", look box open"),
                ("Carry", C("Asking"), C("One")), ("Hold hands", Hh("Asking"), Hh("One")),
                ("Leash", "Debug Leash: Asking", "Debug Leash: One"), ("Leash", "Debug Leash: Balloon asking", "Debug Leash: Balloon"),
                ("Carry", "Debug Carry: Asking", "Debug Carry: One"), ("Hold hands", "Debug Hold hands: Asking", "Debug Hold hands: One"),
            };
            foreach (var look in sizes.Keys.Select(k => k.Split('|')[0]).Distinct())
            foreach (var (window, asking, same) in pairs)
            {
                if (!sizes.TryGetValue($"{look}|{asking}|{window}", out var a) || !sizes.TryGetValue($"{look}|{same}|{window}", out var b))
                {
                    AskingFaults++;
                    Plugin.Log.Warning($"SelfTest asking size MISSING {look}: {asking} / {same}");
                    continue;
                }
                // clip back makes the other one taller, which is fine
                if (a == b || a.X <= b.X && a.Y <= b.Y) Plugin.Log.Information($"SelfTest asking size same {look}: {asking} {a.X:0}x{a.Y:0} = {same}");
                else
                {
                    AskingFaults++;
                    Plugin.Log.Warning($"SelfTest asking size CHANGES {look}: {asking} {a.X:0}x{a.Y:0}, {same} {b.X:0}x{b.Y:0}");
                }
            }
        }

        /// <summary>true when they're all done</summary>
        public bool StepBeside()
        {
            if (step >= beside) return true;
            steps[step++]();
            return step >= beside;
        }

        /// <summary>one step per call, true when they're all done</summary>
        public bool Step()
        {
            if (step >= steps.Count) { LogSize(); prevState = null; return true; }
            steps[step++]();
            return false;
        }

        private void CheckLists()
        {
            var fields = new[]
            {
                "DangleParts", "DangleStrength", "DangleStyle", "DangleNoLeft", "DangleNoRight", "PermaDangle", "DangleNpcs", "LeashType", "LeashSkin",
                "LeashHandleColor", "LeashMode", "LeashChainScale", "LeashClearance", "LeashDistanceScale", "LeashYankOnClick", "KissSounds", "KissCrouch",
                "LipsOffsetSet", "LipsOffset",
            };
            foreach (var f in fields)
            {
                if (slappy.HasSetting(f)) Plugin.Log.Debug($"SelfTest setting OK {f}");
                else { SettingsMissing++; Plugin.Log.Warning($"SelfTest setting MISSING situational: {f}"); }
            }
            var lists = new (string, int)[]
            {
                ("leash types", slappy.LeashTypes().Count), ("metals", slappy.LeashMetals().Count), ("handle colours", slappy.HandleColours().Count),
                ("carry styles", slappy.CarryStyleOrder().Count), ("side-by-side styles", slappy.HoldStyleCount(false)),
                ("face-to-face styles", slappy.HoldStyleCount(true)), ("dangle styles", slappy.DangleStyles().Count),
            };
            foreach (var (what, count) in lists)
                if (count == 0) { SettingsMissing++; Plugin.Log.Warning($"SelfTest situational MISSING: no {what}"); }
            Plugin.Log.Information("SelfTest situational lists: " + string.Join(", ", lists.Select(l => $"{l.Item2} {l.Item1}")));
            var carryNames = slappy.CarryStyleOrder().Select(i => $"{i}={slappy.CarryStyleName(i)}");
            Plugin.Log.Information("SelfTest carry styles (ours = Slappy's): " + string.Join("; ", slappy.CarryStyleOrder().Select(i => $"{Words.CarryStyle(i, null)} = {slappy.CarryStyleName(i)}")));
            Plugin.Log.Information("SelfTest hold styles (ours = Slappy's): " + string.Join("; ", new[] { false, true }.SelectMany(f =>
                Enumerable.Range(0, slappy.HoldStyleCount(f)).Select(i => $"{Words.HoldStyle(f, i, null)} = {slappy.HoldStyleName(f, i)}"))));
            var leashes = slappy.LeashPlaces();
            var hands = slappy.HandPlaces();
            Plugin.Log.Information($"SelfTest situational state: {leashes.Count} leashes/balloons ({leashes.Count(l => l.Asking)} asking), leash in hand {slappy.LeashInHand}, " +
                                   $"next look {slappy.NextLook}, {slappy.CarryPlaces().Count} carried, hands {hands.Count(h => h != null)}, lips picking {slappy.LipsPicking}");
            Plugin.Log.Information("SelfTest leash in hand: " + slappy.HandLookDiagnosis());
            // put back right after
            if (!slappy.LeashInHand)
            {
                var was = slappy.NextLook;
                var red = new System.Numerics.Vector3(0.8f, 0.1f, 0.1f);
                slappy.SetNextLook(was with { Handle = red });
                var got = slappy.NextLook.Handle;
                slappy.SetNextLook(was);
                var back = slappy.NextLook;
                Plugin.Log.Information($"SelfTest handle colour: set {red}, read {got?.ToString() ?? "none"}, put back {(back == was ? "OK" : "DIFFERENT " + back)}");
            }
        }
    }
}
#endif

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.Windowing;

namespace SlappyHook.Slappy;

/// <summary>
/// <see cref="ISlappy"/> on the running slappy, by reflection. members are looked up once. a missing one
/// turns off only what needs it, gets logged once and never throws while drawing. /slappy commands are used
/// where there is one.
/// </summary>
public sealed partial class ReflectionSlappy : ISlappy
{
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const int LooseAllFallback = 2043;   // Dangle.cs:18 in 0.1.1356 and 0.1.1385

    /// <summary>
    /// every slappy member we use: owner, name, kind (f field, p property, m method with its argument
    /// count). anything used has to be in here. the file:line notes are from slappy 0.1.1385
    /// </summary>
    public static readonly (string Owner, string Name, char Kind, int Args)[] Members =
    {
        ("Plugin", "mainConfig", 'f', 0),          // Plugin.cs:501
        ("Plugin", "Save", 'm', 0),                // Plugin.cs:1126
        ("Plugin", "LoadWearables", 'm', 0),
        ("Plugin", "wearables", 'f', 0),
        ("Plugin", "dyes", 'f', 0),
        ("Plugin", "UndressSlotKnown", 'm', 1),
        ("Plugin", "UnlockGrabs", 'm', 0),         // Hands.cs:648
        ("Plugin", "gposeCrouch", 'f', 0),         // Kiss.cs:841
        ("Plugin", "kissMine", 'f', 0),            // Kiss.cs:21
        ("Plugin", "kissLocked", 'f', 0),
        ("Plugin", "gposeHands", 'f', 0),          // GPose.cs:22
        ("Plugin", "ObjectAlive", 'm', 1),         // WalkWithPair.cs:780
        ("Plugin", "exportAsked", 'f', 0),         // GPose.cs:297
        ("Plugin", "exportSaid", 'f', 0),
        ("Plugin", "PosesFolder", 'p', 0),
        ("Plugin", "NameOf", 'm', 1),              // HandConsent.cs:247
        ("Plugin", "hands", 'f', 0),               // Hands.cs:210
        ("Plugin", "carries", 'f', 0),             // Carry.cs:152
        ("Plugin", "carriedByOwner", 'f', 0),      // Carry.cs:153
        ("Plugin", "leashLines", 'f', 0),          // Leash.cs:615
        ("Plugin", "leashCarry", 'f', 0),          // Leash.cs:616
        ("Plugin", "fightOn", 'f', 0),             // Fight.cs:73
        ("Plugin", "phoneUp", 'f', 0),             // Phone.cs:28
        ("Plugin", "hugOn", 'f', 0),               // Hug.cs:12
        ("Plugin", "kissTimedOn", 'f', 0),         // Kiss.cs:107
        ("Plugin", "kissMode", 'f', 0),            // Kiss.cs:20
        ("Plugin", "dpsNow", 'f', 0),              // Dps.cs:194
        ("Plugin", "oralNow", 'f', 0),             // Oral.cs:61
        ("Plugin", "remotes", 'f', 0),             // RemoteHands.cs:179
        ("Plugin", "onlineText", 'f', 0),          // OnlineCount.cs:9
        ("Plugin", "cumGroupActors", 'f', 0),      // CumGroup.cs:13
        ("Plugin", "cumGroup", 'f', 0),            // CumGroup.cs:12
        ("Plugin", "MoanFamilies", 'f', 0),        // Moans.cs:18 (static)
        ("Plugin", "MoanTakes", 'm', 1),           // Moans.cs:70 (static)
        ("Plugin", "MyMoanVoice", 'm', 0),         // Moans.cs:39
        ("Plugin", "HeadWorld", 'm', 1),           // Moans.cs:147
        // toys to hold and the phone's shot (0.1.1775)
        ("Plugin", "toyInHand", 'f', 0),
        ("Plugin", "HoldToy", 'm', 2),
        ("Plugin", "ToyColor", 'm', 1),
        ("Plugin", "ToyAccent", 'm', 1),
        ("Plugin", "SetToyColor", 'm', 3),
        ("Plugin", "ToyWidth", 'm', 1),
        ("Plugin", "ToyLength", 'm', 1),
        ("Plugin", "SetToyScale", 'm', 3),
        ("Plugin", "ToyMotionOn", 'p', 0),
        ("Plugin", "ToggleToyMotion", 'm', 0),
        ("Plugin", "phoneTextOn", 'f', 0),
        ("Plugin", "phoneTextTyping", 'f', 0),
        ("Plugin", "TypePhoneText", 'm', 0),
        ("Plugin", "crowdOpen", 'f', 0),
        ("Plugin", "TakePhonePhoto", 'm', 0),
        ("Plugin", "PlaySound", 'm', 8),           // Sounds.cs:62
        ("Plugin", "HeardWithin", 'm', 2),         // DpsSounds.cs:65 (static)
        ("Plugin", "dpsPropOn", 'f', 0),           // DpsProp.cs:17
        ("Plugin", "dpsPropShown", 'f', 0),        // DpsProp.cs:179
        ("Plugin", "dpsPicking", 'f', 0),          // Dps.cs:208
        ("Plugin", "dpsPickActor", 'f', 0),        // Dps.cs:209
        ("Plugin", "dpsPickSettings", 'f', 0),     // Dps.cs:210
        ("Plugin", "dpsShowMask", 'f', 0),         // Dps.cs:169
        ("Plugin", "HoleActor", 'p', 0),           // HolePresets.cs:36
        ("Plugin", "holeSeeThrough", 'f', 0),      // DpsWindows.cs:130 (how solid)
        ("Plugin", "holeSeeThroughOn", 'f', 0),    // DpsWindows.cs:131
        ("Plugin", "HoleSeeThroughApply", 'm', 0), // DpsWindows.cs:135
        ("Plugin", "HoleSeeThroughOff", 'm', 0),   // DpsWindows.cs:147
        ("Plugin", "DpsDefault", 'm', 1),          // Dps.cs:88 (static)
        ("Plugin", "CopyHole", 'm', 1),            // HolePresets.cs:21 (static)
        ("Plugin", "holePresetPicked", 'f', 0),    // HolePresets.cs:17
        ("Plugin", "Say", 'm', 1),                 // Plugin.cs:499 (static)
        ("Settings", "DpsHoles", 'f', 0),          // Plugin.cs:380
        ("Settings", "HolePresets", 'f', 0),       // Plugin.cs:236
        ("HolePreset", "Name", 'f', 0),            // HolePresets.cs:9
        ("HolePreset", "Holes", 'f', 0),           // HolePresets.cs:10
        ("DpsHole", "Set", 'f', 0),                // Dps.cs:18
        ("DpsHole", "At", 'f', 0),                 // Dps.cs:19
        ("DpsHole", "Way", 'f', 0),                // Dps.cs:20
        ("DpsHole", "InOut", 'f', 0),              // Dps.cs:21
        ("DpsHole", "StartBy", 'f', 0),            // Dps.cs:23
        ("DpsHole", "MidAlong", 'f', 0),           // Dps.cs:24
        ("DpsHole", "Mid", 'f', 0),                // Dps.cs:25
        ("DpsHole", "Inside", 'f', 0),             // Dps.cs:26
        ("Plugin", "heartForced", 'f', 0),         // ClimaxHeart.cs:55
        // the climax heart (ReflectionSlappy.Heart.cs)
        ("Plugin", "clock", 'f', 0),               // Bodies.cs:48
        ("Plugin", "SelfActor", 'm', 0),           // Hands.cs:226 (static)
        ("Plugin", "StrokingYourself", 'm', 0),    // Climax.cs:351
        ("Plugin", "FingeringYourself", 'm', 0),   // SoloClimax.cs:42
        ("Plugin", "GrabbedTitsNow", 'm', 1),      // GrabTits.cs:311
        ("Plugin", "SoloSeqOn", 'p', 0),           // SoloClimax.cs:36
        ("Plugin", "DpsSpeedGroup", 'm', 0),       // DpsSpeed.cs:33
        ("Plugin", "CumGroupCount", 'p', 0),       // CumGroup.cs:17
        ("Plugin", "ClimaxOn", 'p', 0),            // Climax.cs:40
        ("Plugin", "cumSource", 'f', 0),           // Climax.cs:46
        ("Plugin", "SequenceOn", 'p', 0),          // TimelineSequence.cs:47
        ("Plugin", "SequenceWatching", 'p', 0),    // TimelineSequence.cs:55
        ("Plugin", "GposeFluid", 'p', 0),          // ClimaxHeart.cs:59
        ("Plugin", "GposeActorFilled", 'm', 1),    // GposeHeart.cs:25
        ("Plugin", "HeartGposeActor", 'm', 0),     // GposeHeart.cs:15
        ("Plugin", "TestSequence", 'f', 0),        // TimelineSequence.cs:23 (static)
        ("SeqPart", "Length", 'f', 0),             // TimelineSequence.cs:16
        ("SeqPart", "Mode", 'f', 0),               // TimelineSequence.cs:18
        ("Plugin", "seqAt", 'f', 0),               // TimelineSequence.cs:33
        ("Plugin", "groupClimaxReadyAt", 'f', 0),  // ClimaxHeart.cs:24
        ("Plugin", "heartCameFor", 'f', 0),        // ClimaxHeart.cs:26
        ("Plugin", "sequenceWasOn", 'f', 0),       // ClimaxHeart.cs:27
        ("Plugin", "soloBeats", 'f', 0),           // ClimaxHeart.cs:28
        ("Plugin", "soloBeatNext", 'f', 0),        // ClimaxHeart.cs:29
        ("Plugin", "soloAt", 'f', 0),              // ClimaxHeart.cs:30
        ("Plugin", "holeFilled", 'f', 0),          // ClimaxHeart.cs:31
        ("Plugin", "cleanSyncCount", 'f', 0),      // ClimaxHeart.cs:32
        ("Plugin", "FaceDrive", 'm', 3),           // Faces.cs:34
        ("Plugin", "moanNow", 'f', 0),             // Moans.cs:89
        ("Plugin", "GrabTitsHeartT", 'p', 0),      // GrabTits.cs:368
        ("Plugin", "SoloBuild", 'f', 0),           // SoloClimax.cs:15 (const)
        ("Plugin", "SoloLength", 'f', 0),          // SoloClimax.cs:18 (const)
        ("Plugin", "SoloSeqToCome", 'p', 0),       // SoloClimax.cs:38
        ("Plugin", "climaxAt", 'f', 0),            // Climax.cs:30
        ("Plugin", "CumOnMe", 'm', 1),             // ClimaxHeart.cs:419
        ("Plugin", "GposeActorHasPenis", 'm', 1),  // GposeHeart.cs:19
        ("Plugin", "MeHasPenis", 'p', 0),          // PenisMode.cs:55
        ("Plugin", "MeHasPussy", 'p', 0),          // FluidTest.cs:179
        ("Plugin", "FluidActor", 'm', 1),          // FluidActors.cs:14
        ("Plugin", "FingeredInWords", 'm', 1),     // HandDps.cs:56
        ("Plugin", "SettingsFor", 'm', 1),         // GposeProfiles.cs:50
        ("Plugin", "cumShotUntil", 'f', 0),        // Climax.cs:37
        ("Plugin", "milkRun", 'f', 0),             // FluidTest.cs:94
        ("FluidRun", "Flowing", 'm', 1),           // FluidTest.cs:63
        ("Plugin", "MilkStart", 'm', 0),           // FluidTest.cs:112
        ("Plugin", "ActorMilkFlowing", 'm', 1),    // FluidActors.cs:37
        ("Plugin", "ActorMilkStart", 'm', 1),      // FluidActors.cs:31
        ("Plugin", "CumAimBegin", 'm', 0),         // CumAim.cs:23
        ("Plugin", "HeartClimax", 'm', 2),         // ClimaxHeart.cs:336
        ("Plugin", "HeartButton", 'm', 4),         // ClimaxHeart.cs:367
        ("Plugin", "gposeMineBefore", 'f', 0),     // GposeProfiles.cs:19
        ("Settings", "ClimaxUi", 'f', 0),          // Plugin.cs:283
        ("Settings", "HeartScale", 'f', 0),        // Plugin.cs:286
        ("Settings", "HeartOpacity", 'f', 0),      // Plugin.cs:285
        ("Settings", "HeartAt", 'f', 0),           // Plugin.cs:294
        ("Settings", "HeartHideWithUi", 'f', 0),   // Plugin.cs:143
        ("Settings", "LactateOnClimax", 'f', 0),   // Plugin.cs:362
        ("Settings", "DpsSpeed", 'f', 0),          // Plugin.cs:282
        ("Plugin", "settingsWindow", 'f', 0),      // Plugin.cs:506
        ("Plugin", "dpsWindow", 'f', 0),           // DpsWindows.cs:11
        ("Plugin", "carryWindow", 'f', 0),         // Carry.cs:328
        ("Plugin", "holdHandsWindow", 'f', 0),     // HoldHandsWindow.cs:14
        ("Plugin", "leashWindow", 'f', 0),         // LeashWindow.cs:13
        ("Plugin", "balloonWindow", 'f', 0),       // LeashWindow.cs:13
        ("Plugin", "dangleWindow", 'f', 0),        // Dangle.cs:254
        ("Plugin", "LooseAll", 'f', 0),            // Dangle.cs:18 (const)
        ("Plugin", "SyncStatus", 'p', 0),          // Sync.cs:68
        ("Plugin", "SelfLalafell", 'p', 0),        // Bodies.cs:574
        ("Plugin", "KissingNow", 'm', 1),          // Kiss.cs:289
        ("Plugin", "AnyHandHeld", 'm', 0),         // HoldHandsKey.cs:55
        ("Plugin", "GivingIn", 'm', 1),            // HoleOpen.cs:108
        ("Plugin", "ReceivingIn", 'm', 1),         // HoleOpen.cs:112
        ("Plugin", "DpsEnd", 'm', 3),              // Dps.cs:402
        ("Plugin", "FingeringNow", 'm', 3),        // HandDps.cs:66
        ("Plugin", "OralLicked", 'm', 3),          // ClimaxHeart.cs:344
        ("Plugin", "DpsAnal", 'm', 3),             // Dps.cs:196 (0.1.1385 only: front or ass)
        ("Plugin", "EndHandFromUi", 'm', 1),       // Hands.cs:720
        ("Plugin", "EndKissFromUi", 'm', 0),       // Kiss.cs:295
        ("Plugin", "HugRelease", 'm', 0),          // Hug.cs:47
        ("Plugin", "CarryStopOne", 'm', 2),        // Carry.cs:268
        ("Plugin", "UnclipLeash", 'm', 1),         // Leash.cs:836
        ("Plugin", "HideMyLeashNow", 'm', 0),      // LeashActor.cs:229
        ("Plugin", "PutPhoneAway", 'm', 0),        // Phone.cs:106
        ("Plugin", "KeepOnlineCount", 'm', 0),     // OnlineCount.cs:13
        ("Plugin", "HoldsMyHandOnly", 'm', 2),     // LeadSwap.cs:55
        ("Plugin", "BalloonButton", 'm', 0),       // Balloon.cs:70
        ("Plugin", "Fingered", 'm', 1),            // HandDps.cs:39
        ("Plugin", "PenisShown", 'm', 1),          // PenisMeasure.cs:33
        ("Plugin", "OralLickOf", 'm', 1),          // Oral.cs:42
        ("Plugin", "DpsChain", 'm', 2),            // Dps.cs:844 (shaft bones: what DpsCommand checks)
        ("Plugin", "DrawnLalafell", 'm', 1),       // Bodies.cs:588 (DpsCommand: a Lalafell target, nothing happens)
        ("SettingsWindow", "StopAll", 'm', 0),     // SettingsWindow.cs:369
        ("HandHold", "Side", 'f', 0),              // Hands.cs:20
        ("HandHold", "Actor", 'f', 0),             // Hands.cs:21
        ("HandHold", "Zone", 'f', 0),              // Hands.cs:22
        ("HandHold", "Releasing", 'f', 0),         // Hands.cs:36
        ("HandHold", "Finger", 'f', 0),
        ("HandHold", "Leash", 'f', 0),
        ("HandHold", "Pat", 'f', 0),
        ("Plugin", "ExprStyles", 'p', 0),          // ExpressionStyles.cs:115 (0.1.1610, static)
        ("Plugin", "ExprStyleNames", 'p', 0),      // ExpressionStyles.cs:125 (static, "Automatic" first)
        ("ExprStyle", "Id", 'p', 0),               // ExpressionStyles.cs:81
        ("Plugin", "AhegaoStyle", 'f', 0),         // ExpressionStyles.cs:114 (const)
        ("Plugin", "droolPick", 'f', 0),           // DroolPick.cs:76
        ("Plugin", "droolPickShown", 'f', 0),      // DroolPick.cs:77
        ("DroolPick", "Actor", 'f', 0),            // DroolPick.cs:67
        ("DroolPick", "Tongue", 'f', 0),
        ("Plugin", "renderFrame", 'f', 0),         // SkinTrack.cs:17
        ("Plugin", "FluidPickWho", 'm', 0),        // FluidPick.cs:132
        ("Plugin", "LalaGuard", 'm', 1),           // Bodies.cs:584 (static)
        ("Settings", "Cages", 'f', 0),             // Plugin.cs:243 (0.1.1610)
        ("CageSetup", "On", 'f', 0),               // Cages.cs:15
        ("CageSetup", "Name", 'f', 0),             // Cages.cs:16
        ("CageSetup", "Slot", 'f', 0),             // Cages.cs:17
        ("CageSetup", "Item", 'f', 0),             // Cages.cs:18
        ("CageSetup", "Model", 'f', 0),            // Cages.cs:19
        ("CageSetup", "Variant", 'f', 0),          // Cages.cs:20
        ("CageSetup", "Hole", 'f', 0),             // Cages.cs:21
        ("CageSetup", "Pitch", 'f', 0),            // Cages.cs:22
        ("CageSetup", "Yaw", 'f', 0),
        ("CageSetup", "Drip", 'f', 0),             // Cages.cs:23
        ("Plugin", "CageSlots", 'f', 0),           // Cages.cs:33 (static)
        ("Plugin", "CageWorn", 'm', 2),            // Cages.cs:49 (static)
        ("Plugin", "CageHole", 'm', 5),            // Cages.cs:77
        ("Plugin", "CageName", 'm', 1),            // Cages.cs:229
        ("Plugin", "CagePick", 'm', 2),            // Cages.cs:255
        ("Plugin", "CagePickWorn", 'm', 2),        // Cages.cs:234
        ("Plugin", "InvisiblePiece", 'm', 2),      // Cages.cs:74 (static)
        ("Settings", "ToysRoutes", 'f', 0),        // Plugin.cs:487 (0.1.1610)
        ("ToyRoute", "Impacts", 'f', 0),           // ToyLink.cs:342
        ("ToyRoute", "Depth", 'f', 0),
        ("ToyRoute", "Slaps", 'f', 0),
        ("ToyRoute", "Remote", 'f', 0),            // ToyLink.cs:343
        ("ToyRoute", "Strokes", 'f', 0),           // ToyLink.cs:344
        ("ToyLink", "SetRoutes", 'm', 1),          // ToyLink.cs:96
        ("Plugin", "remoteSession", 'f', 0),       // RemoteToy.cs:69 (0.1.1610)
        ("RemoteSession", "Target", 'f', 0),       // RemoteToy.cs:63
        ("RemoteSession", "To", 'f', 0),           // RemoteToy.cs:64
        ("Plugin", "RemoteConnected", 'm', 1),     // RemoteToy.cs:196
        ("Plugin", "RemoteTargetNow", 'm', 0),     // RemoteToy.cs:150
        ("Plugin", "RemoteStart", 'm', 0),         // RemoteToy.cs:158
        ("Plugin", "RemoteStop", 'm', 1),          // RemoteToy.cs:186
        ("Plugin", "MyRemoteGear", 'm', 0),        // RemoteToy.cs:50
        ("Plugin", "remotePattern", 'f', 0),       // RemoteToy.cs:70
        ("Plugin", "remoteSpeed", 'f', 0),         // RemoteToy.cs:71
        ("Plugin", "remoteLevels", 'f', 0),        // RemoteToy.cs:72
        ("Plugin", "remoteLinked", 'f', 0),        // RemoteToy.cs:73
        ("Plugin", "remoteMaster", 'f', 0),        // RemoteToy.cs:74
        ("Plugin", "remoteBurst", 'f', 0),         // RemoteToy.cs:75
        ("Plugin", "remoteToyPreview", 'f', 0),    // RemoteToy.cs:77
        ("Plugin", "remoteBurstFrame", 'f', 0),    // RemoteToy.cs:79
        ("Plugin", "remoteToySides", 'f', 0),      // RemoteToy.cs:90
        ("RemoteToySide", "Gear", 'f', 0),         // RemoteToy.cs:83
        ("RemoteToySide", "To", 'f', 0),           // RemoteToy.cs:86
        ("Plugin", "ToySideOf", 'm', 1),           // RemoteToy.cs:91
        ("Plugin", "RemoteToyEndFor", 'm', 1),     // RemoteToy.cs:200
        ("Plugin", "RemoteToyAccepted", 'm', 1),   // RemoteToy.cs:205
        ("Plugin", "MyIdent", 'm', 0),             // RemoteHands.cs:232
        ("Plugin", "testClone", 'f', 0),           // TestClone.cs:14
        ("Plugin", "tailDrag", 'f', 0),            // TailDrag.cs:32 (0.1.1610)
        ("TailDragOne", "Real", 'f', 0),           // TailDrag.cs:24
        ("TailDragOne", "Name", 'f', 0),           // TailDrag.cs:25
        ("TailDragOne", "Pair", 'f', 0),           // TailDrag.cs:27
        ("TailDragOne", "WasOn", 'f', 0),
        ("Plugin", "TailDragStop", 'm', 1),        // TailDrag.cs:116
        ("Plugin", "kissTimedEnd", 'f', 0),        // Kiss.cs:108
        ("Plugin", "CarryKindOk", 'm', 3),         // Carry.cs:317 (static, 0.1.1610)
        ("PairAudioSettings", "Overrides", 'f', 0),   // PairAudio.cs:12
        ("PairAudioSettings", "AutoNames", 'f', 0),   // PairAudio.cs:13
        ("PairPermissionsWindow", "target", 'f', 0),  // PairContextMenu.cs:138
        ("PairTarget", "Uid", 'f', 0),             // PairContextMenu.cs:19 (record properties)
        ("PairTarget", "Ident", 'f', 0),
        ("PairTarget", "Direct", 'f', 0),               // Hands.cs:134 (0.1.1610: tapping a soft penis)
        ("RemotePlayer", "Hands", 'f', 0),         // RemoteHands.cs:102
        ("CarryOne", "Target", 'f', 0),            // Carry.cs:140
        ("CarryOne", "Name", 'f', 0),              // Carry.cs:142
        ("LeashLine", "Actor", 'f', 0),            // Leash.cs:599
        ("LeashLine", "Side", 'f', 0),             // Leash.cs:600
        ("LeashLine", "Slot", 'f', 0),             // Leash.cs:601
        ("LeashLine", "Balloon", 'f', 0),          // Leash.cs:613
        ("RemotePlayer", "Owner", 'f', 0),         // RemoteHands.cs:77
        ("RemotePlayer", "LeashLines", 'f', 0),    // RemoteHands.cs:97
        ("ZoneDef", "All", 'f', 0),                // Physics.cs
        ("ZoneDef", "Name", 'p', 0),
        ("ZoneDef", "Kind", 'p', 0),
        ("Settings", "Enabled", 'f', 0),           // Plugin.cs:17
        ("Settings", "DangleParts", 'f', 0),       // Plugin.cs:136
        ("Settings", "SyncEnabled", 'f', 0),       // Plugin.cs:423
        ("Settings", "SyncOwner", 'f', 0),
        ("Plugin", "EditingSettings", 'p', 0),     // GposeProfiles.cs:119 (GPose: the picked character's settings)
        ("Plugin", "HandStrokeOf", 'm', 2),        // HandDps.cs:207 (makes HandStrokes whole)
        ("Plugin", "DpsStopAll", 'm', 0),          // Dps.cs:379 in 0.1.1356
        ("Plugin", "CumGroupHas", 'm', 1),         // CumGroup.cs:18
        ("Plugin", "DpsSpeedSet", 'p', 0),         // Plugin.cs:503 (0-4)
        ("Plugin", "alignNudge", 'f', 0),          // LineUp.cs:196 (cm: +X left, +Y up, +Z forward)
        ("Plugin", "alignNudgeTurn", 'f', 0),      // LineUp.cs:197
        ("Plugin", "AlignNudgeReady", 'p', 0),     // LineUp.cs:202
        ("Plugin", "AlignNudgeApply", 'm', 0),     // LineUp.cs:205
        ("Plugin", "dpsPresetPicked", 'f', 0),     // DpsPresets.cs:39
        ("Plugin", "dpsPresetName", 'f', 0),       // DpsPresets.cs:38
        ("Plugin", "DpsPresetLoad", 'm', 1),       // DpsPresets.cs:56
        ("Plugin", "DpsPresetSave", 'm', 0),       // DpsPresets.cs:49
        ("Settings", "DpsPresets", 'f', 0),        // Plugin.cs (List<DpsPreset>)
        ("DpsPreset", "Name", 'f', 0),             // DpsPresets.cs:12
        ("DpsPreset", "Settings", 'f', 0),         // DpsPresets.cs:13
        ("Settings", "AutoAlign", 'f', 0),
        ("Settings", "DpsAutoOpen", 'f', 0),
        ("Plugin", "LickingNow", 'm', 0),          // Oral.cs:63
        ("Plugin", "GrabbingTits", 'p', 0),        // GrabTits.cs:17 (0.1.1514)
        ("Plugin", "ToggleGrabTits", 'm', 0),      // GrabTits.cs:38
        ("Plugin", "SetGrabTitsMode", 'm', 1),     // GrabTits.cs:25
        ("Plugin", "GrabTitsModeNames", 'f', 0),   // GrabTits.cs:21
        ("Plugin", "grabTitsOf", 'f', 0),          // GrabTits.cs:12
        ("Plugin", "dpsConfigWindow", 'f', 0),     // DpsWindows.cs:11 (Configure holes)
        ("Plugin", "PlapNames", 'f', 0),           // Plaps.cs:11
        ("Plugin", "BjSuckNames", 'f', 0),         // MouthFace.cs:86
        ("Plugin", "BjGagNames", 'f', 0),          // MouthFace.cs:88
        ("Plugin", "MoanGenderNames", 'f', 0),     // Moans.cs:22
        ("Plugin", "MoanNames", 'f', 0),           // Moans.cs:15
        ("Plugin", "MoanFemaleCount", 'f', 0),     // Moans.cs:21 (const)
        ("Plugin", "MyVoiceMale", 'm', 0),         // Moans.cs:38
        ("Plugin", "HandStrokeFroms", 'f', 0),     // HandDps.cs:533
        ("Plugin", "HandThumbWays", 'f', 0),       // HandDps.cs:532
        ("Plugin", "RateSlides", 'm', 2),          // DpsRates.cs:69 (0.1.1385 only: live speed on running rows)
        ("Plugin", "RateShown", 'm', 2),           // DpsRates.cs:73
        ("Plugin", "RateChange", 'm', 3),          // DpsRates.cs:81
        ("Plugin", "RateReset", 'm', 2),           // DpsRates.cs:93
        ("Plugin", "RateMine", 'm', 2),            // DpsRates.cs:63
        ("Plugin", "RateRange", 'f', 0),           // DpsRates.cs:14
        ("Plugin", "DpsCommand", 'm', 3),          // Dps.cs:278 (0.1.1385 only: front or ass)
        ("Plugin", "leashPickWindow", 'f', 0),     // LeashWindow.cs:14 ("Which leash?")
        ("Plugin", "TakeLeashOff", 'm', 2),        // LeashWindow.cs:165
        ("Plugin", "MoveLeash", 'm', 3),           // LeashWindow.cs:141
        ("Plugin", "TriggerYank", 'm', 2),         // Leash.cs:326
        ("Plugin", "ToggleLeash", 'm', 1),         // Leash.cs:887 (Equip / Unequip, as the picker's button)
        ("Plugin", "LeashAcceptedBy", 'm', 1),     // LeashConsent.cs:79 (asking: not yet)
        ("Plugin", "fightDummyWho", 'f', 0),       // Fight.cs (only there when clones can be fought)
        ("Plugin", "PickedLook", 'm', 0),          // LeashActor.cs:121
        ("Plugin", "KnownSkin", 'm', 1),           // LeashActor.cs:106
        ("Plugin", "KnownType", 'm', 1),           // LeashActor.cs:115
        ("Plugin", "LookKey", 'm', 3),             // LeashActor.cs:92
        ("Plugin", "TypePart", 'm', 1),            // LeashActor.cs:69
        ("Plugin", "SkinPart", 'm', 1),            // LeashActor.cs:77
        ("Plugin", "HandlePart", 'm', 1),          // LeashActor.cs:84
        ("Plugin", "LeashTypes", 'f', 0),          // LeashActor.cs:51
        ("Plugin", "LeashSkins", 'f', 0),          // LeashActor.cs:37
        ("Plugin", "HandleColors", 'f', 0),        // LeashWindow.cs:19
        ("Plugin", "leashCarrySkin", 'f', 0),      // Leash.cs:617
        ("LeashLine", "Length", 'f', 0),           // Leash.cs:603
        ("LeashLine", "Relocating", 'f', 0),       // Leash.cs:602
        ("LeashLine", "Skin", 'f', 0),             // Leash.cs:604
        ("LeashLine", "SpotRest", 'f', 0),         // Leash.cs:609
        ("LeashLine", "SpotOut", 'f', 0),          // Leash.cs:610
        ("RemotePlayer", "Uid", 'f', 0),           // RemoteHands.cs:82
        ("Plugin", "RemoteFor", 'm', 1),           // LeadSwap.cs:29
        ("Plugin", "leashOnce", 'f', 0),           // LeashConsent.cs:30 (per-holder release: SlipLeashes for one)
        ("Plugin", "leashSlipped", 'f', 0),        // LeashConsent.cs:58
        ("Plugin", "leashDenied", 'f', 0),         // LeashConsent.cs:31
        ("Plugin", "leashedByPair", 'f', 0),       // WalkWithPair.cs:429
        ("Plugin", "onPairLeash", 'f', 0),         // WalkWithPair.cs:430
        ("Plugin", "carryDenied", 'f', 0),         // Carry.cs:156 (getting down: CarryCommand's own way)
        ("Plugin", "carryOnce", 'f', 0),           // Carry.cs:155
        ("CarryOne", "Slot", 'f', 0),              // Carry.cs:143
        ("CarryOne", "Kind", 'f', 0),              // Carry.cs:143
        ("CarryOne", "On", 'f', 0),                // Carry.cs:144 (asking: not yet)
        ("Plugin", "CarryCommand", 'm', 1),        // Carry.cs:207 (a free place clicked)
        ("Plugin", "CarryStop", 'm', 1),           // Carry.cs:274
        ("Plugin", "CarrySetKind", 'm', 2),        // Carry.cs:292
        ("Plugin", "CarryNudges", 'p', 0),         // Carry.cs:375
        ("Plugin", "CarryTurns", 'p', 0),          // Carry.cs:390
        ("Plugin", "CarryNudgeAt", 'm', 2),        // Carry.cs:405
        ("Plugin", "CarryNudgesKeep", 'm', 0),     // Carry.cs:407
        ("Plugin", "AudioPrefs", 'p', 0),          // PairAudio.cs:37
        ("Plugin", "RefreshPairAudio", 'm', 0),    // PairAudio.cs:92
        ("PairAudioSettings", "AllMuted", 'f', 0),    // PairAudio.cs:10
        ("PairAudioSettings", "DirectMuted", 'f', 0), // PairAudio.cs:10
        ("PairAudioSettings", "AutoMuted", 'f', 0),   // PairAudio.cs:10
        ("CarryData", "Names", 'f', 0),            // CarryData.cs:8
        ("CarryData", "Order", 'f', 0),            // CarryData.cs:44
        ("Plugin", "HoldSlotOf", 'm', 1),          // HoldHandsWindow.cs:157
        ("Plugin", "FacingPair", 'm', 2),          // HandHolding.cs:87
        ("Plugin", "HoldKindFor", 'm', 3),         // HoldPoses.cs:40
        ("Plugin", "HoldNudgeFor", 'm', 2),        // HoldHandsWindow.cs:100
        ("Plugin", "SetHoldNudge", 'm', 4),        // HoldHandsWindow.cs:118
        ("Plugin", "HoldXRange", 'm', 1),          // HoldHandsWindow.cs:82
        ("Plugin", "SwapHoldSlots", 'm', 0),       // HoldHandsWindow.cs:191
        ("Plugin", "HoldTargetWith", 'm', 1),      // HoldHandsWindow.cs:171
        ("Plugin", "SetBothHands", 'm', 2),        // HoldHandsWindow.cs:43
        ("Plugin", "SetHoldPose", 'm', 3),         // HoldHandsWindow.cs:28
        ("Plugin", "LinkedElsewhere", 'm', 2),     // HoldHandsWindow.cs:244
        ("Plugin", "HandsAgreedWith", 'm', 1),     // HandConsent.cs:58 (asking: not yet)
        ("Plugin", "holdHandsMode", 'f', 0),       // KeyCombos.cs:120
        ("Plugin", "holdHandsCommand", 'f', 0),    // HoldHandsKey.cs:17
        ("KeyMode", "On", 'f', 0),                 // KeyCombos.cs:119
        ("Plugin", "SideKinds", 'f', 0),           // HoldPoseData.cs:37
        ("Plugin", "FaceKinds", 'f', 0),           // HoldPoseData.cs:38
        ("Plugin", "HoldKinds", 'f', 0),           // HoldPoseData.cs:40
        ("HoldKind", "Name", 'f', 0),              // HoldPoseData.cs:25
        ("Plugin", "parkedHands", 'f', 0),         // Hands.cs:534 (paused: put aside for a grab)
        ("Plugin", "LooseStyles", 'f', 0),         // Dangle.cs:131
        ("LooseStyle", "Name", 'p', 0),            // Dangle.cs:130
        ("LooseStyle", "Tip", 'p', 0),
        ("Plugin", "lipsPicking", 'f', 0),         // Kiss.cs:967
        ("Plugin", "fluidPicking", 'f', 0),        // FluidPick.cs:13 (0.1.1514)
        ("Plugin", "DrawFluidSpots", 'm', 0),      // FluidPick.cs:134 (0.1.1514)
        ("Plugin", "CaptureMouseGuard", 'f', 0),   // KeyCombos.cs:138
        ("Plugin", "JiggleStyleNames", 'f', 0),    // Jiggle.cs:23
        ("Plugin", "ChatQuiet", 'f', 0),           // Plugin.cs:474 (static)
        ("Plugin", "StopSync", 'm', 0),            // Sync.cs:240
        ("Plugin", "SayAutoOff", 'm', 0),          // AutoPair.cs:188
        ("Plugin", "autoFound", 'f', 0),           // AutoPair.cs:28
        ("Plugin", "syncUid", 'f', 0),             // Sync.cs:71
        ("Plugin", "syncProblem", 'f', 0),         // Sync.cs:72
        ("Plugin", "hookProblem", 'f', 0),         // Plugin.cs:532
        ("Plugin", "walkProblem", 'f', 0),         // WalkWithPair.cs:43
        ("Settings", "SyncPairs", 'f', 0),
        ("SyncPair", "Uid", 'f', 0),               // Sync.cs:48
        ("SyncPair", "Note", 'f', 0),              // Sync.cs:49
        ("SyncPair", "Paused", 'f', 0),            // Sync.cs:57
        ("Plugin", "ComboLabel", 'm', 1),          // KeyCombos.cs:93 (static)
        ("Plugin", "CapturingKey", 'f', 0),        // Interaction.cs:57
        ("Plugin", "CaptureGuardTick", 'm', 0),    // KeyCombos.cs:141
        ("SettingsWindow", "CaptureKey", 'm', 1),  // SettingsWindow.cs:1318
        ("SettingsWindow", "keysDrawnFrame", 'f', 0),   // SettingsWindow.cs:61
        ("SettingsWindow", "capturingSoFar", 'f', 0),   // SettingsWindow.cs:1818
        ("Plugin", "KeyJobs", 'm', 0),             // KeyConditions.cs:12
        ("Plugin", "toyLink", 'f', 0),             // Toys.cs:20
        ("ToyLink", "Status", 'f', 0),             // ToyLink.cs:27
        ("ToyLink", "Connected", 'p', 0),          // ToyLink.cs:29
        ("ToyLink", "Devices", 'f', 0),            // ToyLink.cs:28
        ("ToyLink", "Scan", 'm', 0),               // ToyLink.cs:66
        ("ToyLink", "Pulse", 'm', 3),              // ToyLink.cs:60
        ("ToyLink", "SetDevicesOff", 'm', 1),      // ToyLink.cs:64
        ("Plugin", "StopToys", 'm', 0),            // Toys.cs:111
        ("Plugin", "ToysPanic", 'm', 1),           // Toys.cs:137
        ("Plugin", "DefaultToysUrl", 'f', 0),      // Toys.cs:16 (const)
        ("Plugin", "ResetStats", 'm', 0),          // Interaction.cs:701
        ("Plugin", "PenisModeOf", 'm', 1),         // PenisMode.cs:16
        ("Plugin", "RequestSkin", 'm', 1),         // SkinPoints.cs:203
        ("Plugin", "penisTipPicking", 'f', 0),     // PenisTipPick.cs:13
        ("Plugin", "penisSettingsSeenAt", 'f', 0), // PenisMode.cs:11
        ("Settings", "DefaultPenisTip", 'f', 0),   // Plugin.cs:276 (static)
        ("Plugin", "KeptCount", 'f', 0),           // CumKeep.cs:79
        ("Plugin", "CleanUpCum", 'm', 0),          // CumKeep.cs:80
        ("Plugin", "dpsPropInto", 'f', 0),         // DpsProp.cs:176
        ("Plugin", "DpsPropOffset", 'm', 1),       // DpsProp.cs:31
        ("Plugin", "DpsPropAngles", 'm', 1),       // DpsProp.cs:61
        ("Plugin", "SetDpsPropOffset", 'm', 3),    // DpsProp.cs:66
        ("Plugin", "DpsPoseActors", 'm', 0),       // Dps.cs:104
        ("Plugin", "dpsPose", 'f', 0),             // Dps.cs:100
        ("Plugin", "DpsPoseAdd", 'm', 3),          // Dps.cs:140
        ("Plugin", "DpsPoseTarget", 'm', 1),       // Dps.cs:133
        ("Plugin", "DpsInsideNow", 'm', 3),        // Dps.cs:396
        ("Plugin", "gposeEditing", 'f', 0),        // GposeProfiles.cs
        ("Plugin", "gposeSettings", 'f', 0),       // GposeProfiles.cs:15
        ("Plugin", "GposeEditActor", 'm', 1),      // GposeProfiles.cs:95
        ("Plugin", "CopyOfMySettings", 'm', 0),    // GposeProfiles.cs:140
        ("Plugin", "RebuildStyle", 'm', 1),        // GposeProfiles.cs:151
        ("Plugin", "FollowGposeTarget", 'm', 0),   // GposeProfiles.cs:87
        ("Plugin", "poseLeashes", 'f', 0),         // LeashGPose.cs:11
        ("Plugin", "PoseLeashAdd", 'm', 4),        // LeashGPose.cs:22
        ("Plugin", "PoseLeashesChanged", 'm', 0),  // LeashGPose.cs:37
        ("Plugin", "DpsPoseAddHand", 'm', 4),      // GposeActions.cs:18 (0.1.1519: a posed hand's stroke, pussy or ass)
        ("Plugin", "DpsPoseAddRim", 'm', 2),       // GposeActions.cs:28
        ("Plugin", "dpsPoseKinds", 'f', 0),        // GposeActions.cs:14
        ("Plugin", "sceneCarries", 'f', 0),        // GposeActions.cs:46
        ("SceneCarry", "Carrier", 'f', 0),         // GposeActions.cs:42
        ("SceneCarry", "One", 'f', 0),             // GposeActions.cs:43
        ("SceneCarry", "Nudge", 'f', 0),           // GposeActions.cs:44 (metres, degrees)
        ("SceneCarry", "Turn", 'f', 0),
        ("Plugin", "SceneCarryAdd", 'm', 2),       // GposeActions.cs:48
        ("Plugin", "SceneCarryRemove", 'm', 2),    // GposeActions.cs:54
        ("Plugin", "GposeHandHold", 'm', 2),       // GposeActions.cs:64
        ("Plugin", "GposeHandHolds", 'm', 0),      // GposeActions.cs:90
        ("Plugin", "SceneHoldPick", 'm', 2),       // GposeActions.cs:107
        ("Plugin", "SceneHoldPickSet", 'm', 3),    // GposeActions.cs:108
        ("Plugin", "GposeLeashAdd", 'm', 3),       // GposeActions.cs:116 (a balloon too)
        ("Plugin", "GposeLeashRemove", 'm', 2),    // GposeActions.cs:123
        ("Plugin", "DpsSectionHasReset", 'm', 1),  // DpsReset.cs:133
        ("Plugin", "DpsSectionIsDefault", 'm', 1), // DpsReset.cs:136
        ("Plugin", "DpsSectionReset", 'm', 1),     // DpsReset.cs:151
        ("Plugin", "optionsWindow", 'f', 0),       // Plugin.cs:507
        ("Settings", "SettingsPage", 'f', 0),      // Plugin.cs:327 (0.1.1660, the options window's page: "Keybinds" when keys was asked)
        ("Plugin", "syncPeers", 'f', 0),           // Sync.cs:73 (Dictionary<string, PeerInfo>)
        ("PeerInfo", "Online", 'f', 0),            // Sync.cs:79 (private nested class)
        ("PeerInfo", "Ident", 'f', 0),             // Sync.cs:80
        ("Plugin", "autoPairUids", 'f', 0),        // AutoPair.cs:27
        ("Plugin", "ForgetPeer", 'm', 1),          // Sync.cs:285
        ("Plugin", "SendPairs", 'm', 0),           // Sync.cs:445
        ("Plugin", "DropRemote", 'm', 1),          // RemoteHands.cs:578
        ("Plugin", "ValidSyncUid", 'm', 1),        // Sync.cs:254 (static)
        ("Plugin", "handsUnticked", 'f', 0),       // HandConsent.cs:35
        ("Settings", "IdleFace", 'f', 0),          // Plugin.cs:253 (0.1.1660)
        ("Settings", "IdleFaceMouth", 'f', 0),     // Plugin.cs (0.1.1697)
        ("Settings", "IdleFaceCombine", 'f', 0),
        ("Settings", "IdleFaceFavorites", 'f', 0), // Plugin.cs:265 (List<IdleFacePreset>)
        ("IdleFacePreset", "Name", 'f', 0),        // IdleFace.cs:682
        ("IdleFacePreset", "Face", 'f', 0),
        ("IdleFacePreset", "Mouth", 'f', 0),
        ("IdleFacePreset", "Combine", 'f', 0),
        ("IdleFacePreset", "Linked", 'f', 0),
        ("IdleFacePreset", "Strength", 'f', 0),
        ("IdleFacePreset", "MouthStrength", 'f', 0),
        ("IdleFacePreset", "CheekStrength", 'f', 0),
        ("IdleFacePreset", "Tongue", 'f', 0),
        ("IdleFacePreset", "TongueLift", 'f', 0),
        ("IdleFacePreset", "TongueSide", 'f', 0),
        ("IdleFacePreset", "Drool", 'f', 0),
        ("Plugin", "WearIdleFace", 'm', 1),        // PhonePoses.cs:59
        ("Plugin", "TongueStyleOn", 'm', 1),       // IdleFace.cs:129 (static)
        ("Settings", "PreserveEmotion", 'f', 0),
        ("Settings", "PreserveSign", 'f', 0),
        ("Plugin", "IdleLooks", 'f', 0),           // IdleExpressions.cs:19 (0.1.1660, static Lazy)
        ("IdleLook", "Style", 'p', 0),
        ("IdleLook", "Icon", 'p', 0),
        ("IdleLook", "Lips", 'p', 0),
        ("ExprStyle", "Name", 'p', 0),
        ("Plugin", "GestureNames", 'f', 0),        // CharacterSigns.cs:14 (static)
        ("Plugin", "characterSign", 'f', 0),       // CharacterSigns.cs:35
        ("SignChoice", "Kind", 'p', 0),
        ("SignChoice", "Sides", 'p', 0),
        ("SignChoice", "Animate", 'p', 0),
        ("SignChoice", "Height", 'p', 0),
        ("SignChoice", "Width", 'p', 0),
        ("SignChoice", "Reach", 'p', 0),
        ("SignChoice", "Tilt", 'p', 0),
        ("SignChoice", "Face", 'p', 0),
        ("SignChoice", "Tongue", 'p', 0),
        ("Plugin", "SignAllowed", 'm', 2),         // CharacterSigns.cs:21 (static)
        ("Plugin", "SignShown", 'm', 1),           // CharacterSigns.cs:59 (0.1.1700)
        ("Plugin", "HasSignEdit", 'm', 1),         // SignEdit.cs:67
        ("Plugin", "ResetSignEdit", 'm', 1),       // SignEdit.cs:62
        ("Plugin", "signsWindow", 'f', 0),         // CharacterSigns.cs:10
        ("Plugin", "pointMode", 'f', 0),           // SocialSigns.cs:100 (0.1.1700)
        ("Plugin", "pointSpot", 'f', 0),           // SocialSigns.cs:101 (Vector3?)
        ("Plugin", "pickPoint", 'f', 0),           // SocialSigns.cs:102
        ("Plugin", "PointAim", 'm', 0),            // SocialSigns.cs:103
        ("Plugin", "CollectPairRows", 'm', 1),     // AutoPair.cs:252 (0.1.1660, replaced AutoRows)
        ("Plugin", "visiblePairs", 'f', 0),        // AutoPair.cs:244 (List<PairRow>, a private record struct)
        ("Plugin", "configuredPairs", 'f', 0),
        ("Plugin", "AutoOnly", 'm', 1),            // AutoPair.cs:145
        ("Plugin", "AutoPrefMake", 'm', 2),        // AutoPair.cs:217
        ("Plugin", "AutoPrefFor", 'm', 1),         // AutoPair.cs:215
        ("Plugin", "autoAskedAt", 'f', 0),         // AutoPair.cs:30
        ("Settings", "AutoPair", 'f', 0),          // Plugin.cs:426
        ("Settings", "AutoPairPrefs", 'f', 0),     // Plugin.cs:427
        ("Settings", "DefHandsOk", 'f', 0),        // Plugin.cs:41
        ("Settings", "DefLeashOk", 'f', 0),
        ("Settings", "DefCarryOk", 'f', 0),
        ("Settings", "DefKissOk", 'f', 0),
        ("Settings", "DefUndressOk", 'f', 0),
        ("Settings", "DefDpsOk", 'f', 0),
        ("Settings", "DefTouchOk", 'f', 0),        // Plugin.cs:42
        ("SyncPair", "HandsOk", 'f', 0),           // Sync.cs:50-56
        ("SyncPair", "LeashOk", 'f', 0),
        ("SyncPair", "CarryOk", 'f', 0),
        ("SyncPair", "KissOk", 'f', 0),
        ("SyncPair", "UndressOk", 'f', 0),
        ("SyncPair", "DpsOk", 'f', 0),
        ("SyncPair", "TouchOk", 'f', 0),
        ("AutoPairPref", "Ident", 'f', 0),         // Sync.cs:21-30
        ("AutoPairPref", "Name", 'f', 0),
        ("AutoPairPref", "Paused", 'f', 0),
        ("AutoPairPref", "HandsOk", 'f', 0),
        ("AutoPairPref", "LeashOk", 'f', 0),
        ("AutoPairPref", "CarryOk", 'f', 0),
        ("AutoPairPref", "KissOk", 'f', 0),
        ("AutoPairPref", "UndressOk", 'f', 0),
        ("AutoPairPref", "DpsOk", 'f', 0),
        ("AutoPairPref", "TouchOk", 'f', 0),
        ("Settings", "PairEmotes", 'f', 0),        // Plugin.cs:44 (0.1.1700, EmotePolicy)
        ("SyncPair", "PairEmotes", 'f', 0),        // Sync.cs:49 (EmotePolicy?, null is the default)
        ("AutoPairPref", "PairEmotes", 'f', 0),    // Sync.cs:21
        ("Settings", "AnimSync", 'f', 0),          // Plugin.cs:48 (0.1.1885, EmotePolicy)
        ("SyncPair", "AnimSync", 'f', 0),          // Sync.cs:50
        ("AutoPairPref", "AnimSync", 'f', 0),      // Sync.cs:21
        ("Plugin", "AnimReadyFor", 'm', 1),       // AnimSync.cs:315
        ("Plugin", "HoleAt", 'm', 3),             // MeasuredBody.cs:657
        ("Plugin", "HoleInner", 'm', 3),          // MeasuredBody.cs:679
        ("Plugin", "MeasuredTipAsSet", 'm', 2),   // MeasuredBody.cs:787
        // props to hold and plappy's animations (RpWindow.cs, RpProps.cs, RpScene.cs, AnimSync.cs, 0.1.1885)
        ("Plugin", "rpWindow", 'f', 0),
        ("Plugin", "RpReady", 'm', 0),
        ("Plugin", "RpEquip", 'm', 5),
        ("Plugin", "RpHas", 'm', 2),
        ("Plugin", "RpGroups", 'f', 0),
        ("RpItem", "P", 'f', 0),
        ("Plugin", "rpProblem", 'f', 0),
        ("Plugin", "RpTabs", 'f', 0),
        ("Plugin", "rpRigs", 'f', 0),
        ("Plugin", "RpDevOnly", 'm', 1),
        ("PropScene", "Open", 'm', 1),
        ("Plugin", "RpInMouth", 'm', 1),
        ("Plugin", "RpName", 'm', 1),
        ("Prop", "Rig", 'p', 0),
        ("Prop", "Id", 'p', 0),
        ("Prop", "Type", 'p', 0),
        ("PropRig", "Kind", 'p', 0),
        ("Prop", "Mouth", 'p', 0),
        ("PropRig", "Can", 'p', 0),
        ("PropScene", "PoursOut", 'm', 1),
        ("Prop", "Pack", 'p', 0),
        ("PropScene", "Actions", 'm', 1),
        ("Plugin", "RpUse", 'm', 1),
        ("GlassTops", "Can", 'm', 1),
        ("Plugin", "RpTopsOn", 'm', 1),
        ("Plugin", "RpTopNames", 'f', 0),
        ("Plugin", "rpMaking", 'f', 0),
        ("RpMaking", "Glass", 'f', 0),
        ("Plugin", "RpLighterReady", 'm', 1),
        ("Plugin", "RpUnlit", 'm', 1),
        ("PropScene", "Doing", 'm', 1),
        ("Prop", "Lit", 'p', 0),
        ("RpItem", "Auto", 'f', 0),
        ("Prop", "Pose", 'p', 0),
        ("Prop", "Lips", 'p', 0),
        ("Prop", "Fill", 'p', 0),
        ("Prop", "Capacity", 'p', 0),
        ("Prop", "Strength", 'p', 0),
        ("Prop", "Liquid", 'p', 0),
        ("Plugin", "RpShown", 'm', 1),
        ("Prop", "Fizzy", 'p', 0),
        ("Plugin", "rpScene", 'f', 0),
        ("Plugin", "rpItems", 'f', 0),
        ("Prop", "Owner", 'p', 0),
        ("Prop", "Placed", 'p', 0),
        ("Plugin", "RpMakingSays", 'f', 0),
        ("Plugin", "rpSaid", 'f', 0),
        ("Plugin", "RpAnyMine", 'f', 0),
        ("Plugin", "RpTakeOne", 'm', 2),
        ("Plugin", "RpLetGo", 'm', 1),
        ("Plugin", "RpRemove", 'm', 1),
        ("Plugin", "RpTakeUp", 'm', 2),
        ("Plugin", "PutPropsAway", 'm', 1),
        ("Plugin", "RpUseIt", 'm', 3),
        ("Plugin", "RpDo", 'm', 7),
        ("Plugin", "RpStopIt", 'm', 1),
        ("PropScene", "PourTargets", 'm', 2),
        ("Plugin", "RpAutoStart", 'm', 1),
        ("Plugin", "RpAutoSet", 'm', 2),
        ("Plugin", "RpPoseSet", 'm', 2),
        ("Plugin", "rpPlacing", 'f', 0),
        ("Plugin", "rpPlaceYaw", 'f', 0),
        ("Plugin", "RpDress", 'm', 3),
        ("Plugin", "RpStir", 'm', 1),
        ("Plugin", "RpLinear", 'm', 1),
        ("Plugin", "RpColours", 'f', 0),
        ("RpKeptMix", "Name", 'f', 0),
        ("RpKeptMix", "Colour", 'f', 0),
        ("RpKeptMix", "Strength", 'f', 0),
        ("RpRecipes", "All", 'f', 0),
        ("RpRecipes", "Name", 'm', 1),
        ("Plugin", "RpMakePicked", 'm', 4),
        ("RpRecipes", "Things", 'f', 0),
        ("Plugin", "RpShelves", 'f', 0),
        ("Plugin", "RpAdd", 'm', 3),
        ("Plugin", "RpHoldType", 'm', 1),
        ("Plugin", "tipsy", 'f', 0),
        ("RpTipsy", "Feels", 'm', 2),
        ("RpTipsy", "Drunk", 'p', 0),
        ("RpTipsy", "High", 'p', 0),
        ("Plugin", "RpFreeHand", 'm', 2),
        ("RpPropsWindow", "hand", 'f', 0),
        ("Plugin", "RpMineNamed", 'm', 0),
        ("Plugin", "AnimOn", 'f', 0),
        ("Plugin", "AnimRows", 'm', 0),
        ("Plugin", "AnimStop", 'm', 0),
        ("Plugin", "AnimAsks", 'm', 0),
        ("Plugin", "AnimDeny", 'm', 2),
        ("AnimRow", "What", 'p', 0),
        ("AnimRow", "Rest", 'p', 0),
        ("PropScene", "SetLit", 'm', 3),
        ("PropScene", "SetLips", 'm', 3),
        ("PropScene", "Stock", 'm', 4),
        ("PropScene", "SetFizz", 'm', 3),
        ("PropScene", "SetColour", 'm', 2),
        ("PropScene", "SetStrength", 'm', 2),
        ("Settings", "RpMixes", 'f', 0),
        ("Settings", "RpEdits", 'f', 0),
        ("Settings", "RpLipAt", 'f', 0),
        ("Plugin", "SwapPhoneHand", 'm', 0),      // RpPhone.cs:51
        ("Plugin", "DpsPresetSaveAs", 'm', 1),    // DpsPresets.cs:107
        ("Plugin", "alignDrawerOpen", 'f', 0),
        ("Plugin", "myDps", 'f', 0),
        ("MyDps", "Target", 'f', 0),
        ("MyDps", "AskedAt", 'f', 0),
        ("Plugin", "alignInDpsWas", 'f', 0),
        ("Plugin", "actors", 'f', 0),
        ("Plugin", "actorSaid", 'f', 0),
        ("Plugin", "actorClicked", 'f', 0),
        ("Plugin", "ActorsMost", 'f', 0),
        ("Plugin", "CrouchMost", 'f', 0),
        ("Plugin", "handLock", 'f', 0),
        ("Plugin", "notesMoving", 'f', 0),
        ("Plugin", "ActorControlOn", 'p', 0),
        ("Plugin", "ActorPicked", 'm', 0),
        ("Plugin", "SpawnActorClone", 'm', 0),
        ("Plugin", "SpawnActorFromFile", 'm', 1),
        ("Plugin", "ActorRemove", 'm', 1),
        ("Plugin", "ActorCopyAnim", 'm', 1),
        ("Plugin", "ActorFreeAnim", 'm', 1),
        ("Plugin", "ActorHandsDrop", 'm', 1),
        ("Plugin", "ActorLookRenew", 'm', 1),
        ("Plugin", "ActorLed", 'm', 1),
        ("Plugin", "ActorCrouchNow", 'm', 1),
        ("Plugin", "ActorCrouchPut", 'm', 2),
        ("Plugin", "ActorTargetStraight", 'm', 1),
        ("Plugin", "GposeSelfCopy", 'm', 0),
        ("ActorOne", "Address", 'f', 0),
        ("ActorOne", "Label", 'f', 0),
        ("ActorOne", "Note", 'f', 0),
        ("ActorOne", "Offset", 'f', 0),
        ("ActorOne", "Turn", 'f', 0),
        ("ActorOne", "Anim", 'f', 0),
        ("ActorOne", "TargetsYou", 'f', 0),
        ("ActorOne", "HandsOn", 'f', 0),
        ("ActorOne", "Look", 'f', 0),
        ("ActorOne", "GameTargets", 'f', 0),
        ("ActorOne", "Drawn", 'f', 0),
        ("ActorLook", "FromYou", 'f', 0),
        ("ActorLook", "Stage", 'f', 0),
        ("Plugin", "phoneCam", 'f', 0),   // Phone.cs:29
        ("Plugin", "SelfieDistance", 'p', 0),   // SelfieStick.cs:32 (0.1.1700)
        ("Plugin", "SelfieStickLeast", 'f', 0),   // SelfieStick.cs:18 (const)
        ("Plugin", "SelfieStickMost", 'f', 0),
        ("Plugin", "selfieStickDirty", 'f', 0),
        ("Plugin", "phoneFovNow", 'f', 0),   // Phone.cs:149
        ("Plugin", "PhoneFovLow", 'p', 0),
        ("Plugin", "PhoneFovHigh", 'p', 0),
        ("Plugin", "PhoneZoomFov", 'm', 1),   // PhoneToolbar.cs
        ("Plugin", "PhoneZoomLeast", 'f', 0),   // PhoneToolbar.cs (const)
        ("Plugin", "PhoneZoomMost", 'f', 0),
        ("Plugin", "phoneLightFailed", 'f', 0),   // PhoneLight.cs:19
        ("Plugin", "PhoneAngles", 'm', 0),   // PhoneFraming.cs
        ("Plugin", "phoneFrameRequest", 'f', 0),   // PhoneFraming.cs:8 (Vector2?)
        ("Plugin", "phoneFramePan", 'f', 0),
        ("Plugin", "phoneLockDistance", 'f', 0),
        ("Plugin", "ResetPhoneFraming", 'm', 0),
        ("Plugin", "SelfieMostLeft", 'p', 0),   // Phone.cs:405
        ("Plugin", "SelfieMostRight", 'p', 0),
        ("Plugin", "SelfieMostUp", 'p', 0),
        ("Plugin", "SelfieMostDown", 'p', 0),
        ("Settings", "PhoneStickLength", 'f', 0),
        ("Settings", "PhoneFovStart", 'f', 0),
        ("Settings", "PhoneRightHand", 'f', 0),
        ("Plugin", "duoState", 'f', 0),   // PairEmotes.cs:27 (0.1.1700)
        ("Plugin", "DuoNames", 'f', 0),
        ("Plugin", "DevOnlyDuo", 'm', 1),   // CharacterSigns.cs:33 (static)
        ("Plugin", "IsDev", 'm', 0),   // DevWindow.cs:43
        ("Plugin", "duoPeer", 'f', 0),
        ("Plugin", "duoActor", 'f', 0),
        ("Plugin", "rpsChoice", 'f', 0),
        ("Plugin", "duoNote", 'f', 0),
        ("Plugin", "PickPlay", 'm', 0),
        ("Plugin", "NearDuo", 'm', 1),
        ("Plugin", "DuoOffer", 'm', 0),
        ("Plugin", "PreviewProblem", 'm', 2),
        ("Plugin", "StartPreview", 'm', 2),
        ("Plugin", "SameDuo", 'm', 3),
        ("Plugin", "DuoElapsed", 'm', 2),
        ("Plugin", "Outcome", 'm', 2),
        ("Plugin", "WonThumbWar", 'm', 1),
        ("Plugin", "ThumbPinAt", 'f', 0),   // const
        ("Plugin", "FightActive", 'p', 0),   // Fight.cs:107
        ("Plugin", "actorsShown", 'f', 0),   // Actors.cs:78
        ("Plugin", "ActorOfMine", 'm', 1),   // Actors.cs:97
        ("DuoState", "Peer", 'p', 0),
        ("DuoState", "Kind", 'p', 0),
        ("DuoState", "Stage", 'p', 0),
        ("DuoState", "Play", 'p', 0),
        ("DuoState", "Preview", 'p', 0),
        ("ActorPreview", "Actor", 'p', 0),
        ("ActorPreview", "Reply", 'p', 0),
        ("RemotePlayer", "Duo", 'f', 0),   // RemoteHands.cs:188
        // slappy 0.1.1933
        ("Plugin", "RpWorn", 'm', 1),               // RpGymHold.cs:273
        ("Plugin", "RpSetUp", 'm', 1),              // RpBallGame.cs:16
        ("PropScene", "Fixture", 'm', 1),
        ("PropScene", "BurnsDown", 'm', 1),
        ("PropScene", "Gym", 'm', 1),
        ("PropScene", "BagPoses", 'm', 1),
        ("TopHold", "Of", 'm', 2),
        ("Prop", "Worn", 'p', 0),
        ("Prop", "Wakes", 'p', 0),
        ("Prop", "ByStraw", 'p', 0),
        ("Prop", "Lipping", 'p', 0),
        ("PropRig", "Zones", 'p', 0),
        ("PropRig", "Bits", 'p', 0),
        ("RpItem", "Test", 'f', 0),
        ("RpStrength", "Name", 'm', 1),
        ("RpKeptMix", "Wakes", 'f', 0),
        ("RpCaffeine", "Ways", 'f', 0),
        ("Plugin", "CaffeineFeels", 'm', 0),        // RpJittery.cs:21
        ("Plugin", "RpTumbles", 'm', 1),            // RpTumble.cs:25
        ("Plugin", "RpPuffHeld", 'm', 2),           // RpAuto.cs:94
        ("Plugin", "rpAims", 'f', 0),               // RpTossing.cs:16
        ("Plugin", "RpAimToss", 'm', 1),
        ("Plugin", "RpForThem", 'm', 1),            // RpSharing.cs:69
        ("Plugin", "RpOnWrist", 'm', 1),
        ("Plugin", "RpDyesOf", 'm', 1),             // RpPurseHold.cs:236
        ("Plugin", "RpDye", 'm', 2),
        ("Plugin", "RpDyeNames", 'f', 0),
        ("Plugin", "RpDyeSets", 'f', 0),
        ("Plugin", "RpPistolPoses", 'f', 0),        // RpPistol.cs:79
        ("Plugin", "RpPistolPoseTips", 'f', 0),
        ("Plugin", "RpPistolDyes", 'f', 0),
        ("Plugin", "RpPistolSets", 'f', 0),
        ("Plugin", "RpGlassWords", 'm', 1),         // RpGlass.cs:5
        ("Plugin", "RpShelfWords", 'm', 1),         // RpBookHold.cs:108
        ("Plugin", "RpPlayWords", 'm', 1),          // RpBallHold.cs:121
        ("Plugin", "RpGymWords", 'm', 1),           // RpGymHold.cs:267
        ("Plugin", "RpTopNames_", 'f', 0),          // RpTopHold.cs:11
        ("Plugin", "RpTopTips", 'f', 0),
        ("Settings", "RpLollyAt", 'f', 0),
        ("Plugin", "myStatus", 'f', 0),             // CharacterStatus.cs:15
        ("Plugin", "StatusFits", 'm', 2),
        ("StatusLine", "All", 'f', 0),
        ("Plugin", "TakeAutoChoices", 'm', 1),      // ConsentRules.cs:141
        ("Plugin", "LeaveRefusals", 'm', 1),
        ("Plugin", "onceKept", 'f', 0),
        ("Plugin", "autoPairSaid", 'f', 0),         // AutoPair.cs:28
        ("Plugin", "hereAt", 'f', 0),
        ("Plugin", "hereSentAt", 'f', 0),
        ("AutoPairPref", "Own", 'f', 0),
        ("AutoPairPref", "LewdOk", 'f', 0),
        ("SyncPair", "LewdOk", 'f', 0),
        ("Settings", "HonorificStats", 'f', 0),     // HonorificTitle.cs
        ("HonorificStat", "On", 'f', 0),
        ("HonorificStat", "Text", 'f', 0),
        ("Plugin", "TitleStats", 'f', 0),
        ("TitleStat", "Key", 'p', 0),
        ("TitleStat", "Name", 'p', 0),
        ("TitleStat", "Adult", 'p', 0),
        ("TitleStat", "Message", 'p', 0),
        ("Plugin", "titleTurns", 'f', 0),
        ("TitleTurns", "Show", 'm', 2),
        ("Plugin", "titleTypedAt", 'f', 0),
        ("StatTitle", "Made", 'm', 2),
        ("StatTitle", "GradientNames", 'f', 0),
        ("StatTitle", "Motions", 'f', 0),
    };

    /// <summary>only some slappy versions have these, so missing them is fine</summary>
    public static readonly HashSet<string> Optional = new()
    {
        "HandHold.Pat", "Plugin.ExprStyles", "Plugin.ExprStyleNames", "ExprStyle.Id", "Plugin.AhegaoStyle", "Plugin.droolPick", "Plugin.droolPickShown",
        "DroolPick.Actor", "DroolPick.Tongue", "Plugin.renderFrame", "Plugin.FluidPickWho", "Plugin.LalaGuard",
        "Settings.Cages", "CageSetup.On", "CageSetup.Name", "CageSetup.Slot", "CageSetup.Item", "CageSetup.Model", "CageSetup.Variant", "CageSetup.Hole",
        "CageSetup.Pitch", "CageSetup.Yaw", "CageSetup.Drip", "Plugin.CageSlots", "Plugin.CageWorn", "Plugin.CageHole", "Plugin.CageName",
        "Plugin.CagePick", "Plugin.CagePickWorn", "Plugin.InvisiblePiece", "Settings.ToysRoutes", "ToyRoute.Impacts", "ToyRoute.Depth", "ToyRoute.Slaps",
        "ToyRoute.Remote", "ToyRoute.Strokes", "ToyLink.SetRoutes",
        "Plugin.remoteSession", "RemoteSession.Target", "RemoteSession.To", "Plugin.RemoteConnected", "Plugin.RemoteTargetNow", "Plugin.RemoteStart",
        "Plugin.RemoteStop", "Plugin.MyRemoteGear", "Plugin.remotePattern", "Plugin.remoteSpeed", "Plugin.remoteLevels", "Plugin.remoteLinked",
        "Plugin.remoteMaster", "Plugin.remoteBurst", "Plugin.remoteToyPreview", "Plugin.remoteBurstFrame", "Plugin.remoteToySides", "RemoteToySide.Gear",
        "RemoteToySide.To", "Plugin.ToySideOf", "Plugin.RemoteToyEndFor", "Plugin.RemoteToyAccepted", "Plugin.MyIdent", "Plugin.testClone", "Plugin.tailDrag",
        "TailDragOne.Real", "TailDragOne.Name", "TailDragOne.Pair", "TailDragOne.WasOn", "Plugin.TailDragStop", "Plugin.kissTimedEnd", "Plugin.CarryKindOk",
        "PairAudioSettings.Overrides", "PairAudioSettings.AutoNames", "PairPermissionsWindow.target", "PairTarget.Uid", "PairTarget.Ident", "PairTarget.Direct",
        "Settings.IdleFace", "Settings.IdleFaceMouth", "Settings.IdleFaceCombine", "Settings.IdleFaceFavorites", "Plugin.WearIdleFace", "Plugin.TongueStyleOn",
        "IdleFacePreset.Name", "IdleFacePreset.Face", "IdleFacePreset.Mouth", "IdleFacePreset.Combine", "IdleFacePreset.Linked", "IdleFacePreset.Strength",
        "IdleFacePreset.MouthStrength", "IdleFacePreset.CheekStrength", "IdleFacePreset.Tongue", "IdleFacePreset.TongueLift", "IdleFacePreset.TongueSide", "IdleFacePreset.Drool",
        "Settings.PreserveEmotion", "Settings.PreserveSign", "Plugin.IdleLooks", "IdleLook.Style", "IdleLook.Icon", "IdleLook.Lips", "ExprStyle.Name", "Plugin.GestureNames", "Plugin.characterSign",
        "SignChoice.Kind", "SignChoice.Sides", "SignChoice.Animate", "SignChoice.Height", "SignChoice.Width", "SignChoice.Reach", "SignChoice.Tilt",
        "SignChoice.Face", "SignChoice.Tongue", "Plugin.SignAllowed", "Plugin.SignShown", "Plugin.HasSignEdit", "Plugin.ResetSignEdit", "Plugin.signsWindow",
        "Plugin.pointMode", "Plugin.pointSpot", "Plugin.pickPoint", "Plugin.PointAim", "Settings.PairEmotes", "SyncPair.PairEmotes", "AutoPairPref.PairEmotes",
        "Settings.AnimSync", "SyncPair.AnimSync", "AutoPairPref.AnimSync", "Plugin.AnimReadyFor", "Plugin.SwapPhoneHand", "Plugin.HoleAt", "Plugin.HoleInner", "Plugin.MeasuredTipAsSet", "Plugin.DpsPresetSaveAs",
        "Plugin.rpWindow", "Plugin.RpReady", "Plugin.RpEquip", "Plugin.RpHas", "Plugin.RpGroups", "RpItem.P",
        "Plugin.rpProblem", "Plugin.RpTabs", "Plugin.rpRigs", "Plugin.RpDevOnly", "PropScene.Open", "Plugin.RpInMouth",
        "Plugin.RpName", "Prop.Rig", "Prop.Id", "Prop.Type", "PropRig.Kind", "Prop.Mouth",
        "PropRig.Can", "PropScene.PoursOut", "Prop.Pack", "PropScene.Actions", "Plugin.RpUse", "GlassTops.Can",
        "Plugin.RpTopsOn", "Plugin.RpTopNames", "Plugin.rpMaking", "RpMaking.Glass", "Plugin.RpLighterReady", "Plugin.RpUnlit",
        "PropScene.Doing", "Prop.Lit", "RpItem.Auto", "Prop.Pose", "Prop.Lips", "Prop.Fill",
        "Prop.Capacity", "Prop.Strength", "Prop.Liquid", "Plugin.RpShown", "Prop.Fizzy", "Plugin.rpScene",
        "Plugin.rpItems", "Prop.Owner", "Prop.Placed", "Plugin.RpMakingSays", "Plugin.rpSaid", "Plugin.RpAnyMine",
        "Plugin.RpTakeOne", "Plugin.RpLetGo", "Plugin.RpRemove", "Plugin.RpTakeUp", "Plugin.PutPropsAway", "Plugin.RpUseIt",
        "Plugin.RpDo", "Plugin.RpStopIt", "PropScene.PourTargets", "Plugin.RpAutoStart", "Plugin.RpAutoSet", "Plugin.RpPoseSet",
        "Plugin.rpPlacing", "Plugin.rpPlaceYaw", "Plugin.RpDress", "Plugin.RpStir", "Plugin.RpLinear", "Plugin.RpColours",
        "RpKeptMix.Name", "RpKeptMix.Colour", "RpKeptMix.Strength", "RpRecipes.All", "RpRecipes.Name", "Plugin.RpMakePicked",
        "RpRecipes.Things", "Plugin.RpShelves", "Plugin.RpAdd", "Plugin.RpHoldType", "Plugin.tipsy", "RpTipsy.Feels",
        "RpTipsy.Drunk", "RpTipsy.High", "Plugin.RpFreeHand", "RpPropsWindow.hand", "Plugin.RpMineNamed", "Plugin.AnimOn",
        "Plugin.AnimRows", "Plugin.AnimStop", "Plugin.AnimAsks", "Plugin.AnimDeny", "AnimRow.What", "AnimRow.Rest",
        "PropScene.SetLit", "PropScene.SetLips", "PropScene.Stock", "PropScene.SetFizz", "PropScene.SetColour", "PropScene.SetStrength",
        "Settings.RpMixes", "Settings.RpEdits", "Settings.RpLipAt",
        "Plugin.moanNow", "Plugin.notesMoving", "Plugin.cumGroup", "Plugin.MoanFamilies", "Plugin.MoanTakes", "Plugin.MyMoanVoice", "Plugin.HeadWorld",
        "Plugin.PlaySound", "Plugin.HeardWithin",
        "Plugin.toyInHand", "Plugin.HoldToy", "Plugin.ToyColor", "Plugin.ToyAccent", "Plugin.SetToyColor", "Plugin.ToyWidth", "Plugin.ToyLength", "Plugin.SetToyScale",
        "Plugin.ToyMotionOn", "Plugin.ToggleToyMotion", "Plugin.phoneTextOn", "Plugin.phoneTextTyping", "Plugin.TypePhoneText", "Plugin.crowdOpen", "Plugin.TakePhonePhoto",
        "Plugin.DpsPoseAddHand", "Plugin.DpsPoseAddRim", "Plugin.dpsPoseKinds", "Plugin.sceneCarries", "SceneCarry.Carrier", "SceneCarry.One",
        "SceneCarry.Nudge", "SceneCarry.Turn", "Plugin.SceneCarryAdd", "Plugin.SceneCarryRemove", "Plugin.GposeHandHold", "Plugin.GposeHandHolds",
        "Plugin.SceneHoldPick", "Plugin.SceneHoldPickSet", "Plugin.GposeLeashAdd", "Plugin.GposeLeashRemove",
        "Plugin.DpsSectionHasReset", "Plugin.DpsSectionIsDefault", "Plugin.DpsSectionReset",
        "Plugin.fluidPicking", "Plugin.DrawFluidSpots",
        "Plugin.GrabbingTits", "Plugin.ToggleGrabTits", "Plugin.SetGrabTitsMode", "Plugin.GrabTitsModeNames", "Plugin.grabTitsOf",
        "Plugin.DpsAnal", "Plugin.DpsCommand", "Plugin.RateSlides", "Plugin.RateShown", "Plugin.RateChange", "Plugin.RateReset",
        "Plugin.RateMine", "Plugin.RateRange",
        "Plugin.alignDrawerOpen", "Plugin.alignInDpsWas", "Plugin.actors", "Plugin.actorSaid", "Plugin.actorClicked",
        "Plugin.ActorsMost", "Plugin.CrouchMost", "Plugin.ActorControlOn", "Plugin.ActorPicked", "Plugin.SpawnActorClone",
        "Plugin.SpawnActorFromFile", "Plugin.ActorRemove", "Plugin.ActorCopyAnim", "Plugin.ActorFreeAnim", "Plugin.ActorHandsDrop",
        "Plugin.ActorLookRenew", "Plugin.ActorLed", "Plugin.ActorCrouchNow", "Plugin.ActorCrouchPut", "Plugin.ActorTargetStraight",
        "Plugin.GposeSelfCopy", "Plugin.fightDummyWho", "ActorOne.Address", "ActorOne.Label", "ActorOne.Note", "ActorOne.Offset",
        "ActorOne.Turn", "ActorOne.Anim", "ActorOne.TargetsYou", "ActorOne.HandsOn", "ActorOne.Look",
        "ActorOne.GameTargets", "ActorOne.Drawn", "ActorLook.FromYou", "ActorLook.Stage",
        "Plugin.dpsPicking", "Plugin.dpsPickActor", "Plugin.dpsPickSettings", "Plugin.dpsShowMask", "Plugin.HoleActor",
        "Plugin.holeSeeThrough", "Plugin.holeSeeThroughOn", "Plugin.HoleSeeThroughApply", "Plugin.HoleSeeThroughOff", "Plugin.DpsDefault",
        "Plugin.CopyHole", "Plugin.holePresetPicked", "Plugin.Say", "Settings.DpsHoles", "Settings.HolePresets", "HolePreset.Name",
        "HolePreset.Holes", "DpsHole.Set", "DpsHole.At", "DpsHole.Way", "DpsHole.InOut", "DpsHole.StartBy", "DpsHole.MidAlong",
        "DpsHole.Mid", "DpsHole.Inside",
        "Plugin.clock", "Plugin.SelfActor", "Plugin.StrokingYourself", "Plugin.FingeringYourself", "Plugin.GrabbedTitsNow",
        "Plugin.SoloSeqOn", "Plugin.DpsSpeedGroup", "Plugin.CumGroupCount", "Plugin.ClimaxOn", "Plugin.cumSource", "Plugin.SequenceOn",
        "Plugin.SequenceWatching", "Plugin.GposeFluid", "Plugin.GposeActorFilled", "Plugin.HeartGposeActor", "Plugin.TestSequence",
        "SeqPart.Length", "SeqPart.Mode", "Plugin.seqAt", "Plugin.groupClimaxReadyAt", "Plugin.heartCameFor", "Plugin.sequenceWasOn",
        "Plugin.soloBeats", "Plugin.soloBeatNext", "Plugin.soloAt", "Plugin.holeFilled", "Plugin.cleanSyncCount", "Plugin.FaceDrive",
        "Plugin.moanNow", "Plugin.GrabTitsHeartT", "Plugin.SoloBuild", "Plugin.SoloLength", "Plugin.SoloSeqToCome", "Plugin.climaxAt",
        "Plugin.CumOnMe", "Plugin.GposeActorHasPenis", "Plugin.MeHasPenis", "Plugin.MeHasPussy", "Plugin.FluidActor",
        "Plugin.FingeredInWords", "Plugin.SettingsFor", "Plugin.cumShotUntil", "Plugin.milkRun", "FluidRun.Flowing", "Plugin.MilkStart",
        "Plugin.ActorMilkFlowing", "Plugin.ActorMilkStart", "Plugin.CumAimBegin", "Plugin.HeartClimax", "Plugin.HeartButton",
        "Plugin.gposeMineBefore", "Settings.ClimaxUi", "Settings.HeartScale", "Settings.HeartOpacity", "Settings.HeartAt",
        "Settings.HeartHideWithUi", "Settings.LactateOnClimax", "Settings.DpsSpeed",
        "Plugin.phoneCam", "Plugin.SelfieDistance", "Plugin.SelfieStickLeast", "Plugin.SelfieStickMost", "Plugin.selfieStickDirty",
        "Plugin.phoneFovNow", "Plugin.PhoneFovLow", "Plugin.PhoneFovHigh", "Plugin.PhoneZoomFov", "Plugin.PhoneZoomLeast",
        "Plugin.PhoneZoomMost", "Plugin.phoneLightFailed", "Plugin.PhoneAngles", "Plugin.phoneFrameRequest", "Plugin.phoneFramePan",
        "Plugin.phoneLockDistance", "Plugin.ResetPhoneFraming", "Plugin.SelfieMostLeft", "Plugin.SelfieMostRight", "Plugin.SelfieMostUp",
        "Plugin.SelfieMostDown", "Settings.PhoneStickLength", "Settings.PhoneFovStart", "Settings.PhoneRightHand",
        "Plugin.duoState", "Plugin.DuoNames", "Plugin.DevOnlyDuo", "Plugin.IsDev", "Plugin.duoPeer", "Plugin.duoActor",
        "Plugin.rpsChoice", "Plugin.duoNote", "Plugin.PickPlay", "Plugin.NearDuo", "Plugin.DuoOffer", "Plugin.PreviewProblem",
        "Plugin.StartPreview", "Plugin.SameDuo", "Plugin.DuoElapsed", "Plugin.Outcome", "Plugin.WonThumbWar", "Plugin.ThumbPinAt",
        "Plugin.FightActive", "Plugin.actorsShown", "Plugin.ActorOfMine", "DuoState.Peer", "DuoState.Kind", "DuoState.Stage",
        "DuoState.Play", "DuoState.Preview", "ActorPreview.Actor", "ActorPreview.Reply", "RemotePlayer.Duo",
        // 0.1.1933
        "Plugin.RpWorn", "Plugin.RpSetUp", "PropScene.Fixture", "PropScene.BurnsDown", "PropScene.Gym", "PropScene.BagPoses",
        "TopHold.Of", "Prop.Worn", "Prop.Wakes", "Prop.ByStraw", "Prop.Lipping", "PropRig.Zones",
        "PropRig.Bits", "RpItem.Test", "RpStrength.Name", "RpKeptMix.Wakes", "RpCaffeine.Ways", "Plugin.CaffeineFeels",
        "Plugin.RpTumbles", "Plugin.RpPuffHeld", "Plugin.rpAims", "Plugin.RpAimToss", "Plugin.RpForThem", "Plugin.RpOnWrist",
        "Plugin.RpDyesOf", "Plugin.RpDye", "Plugin.RpDyeNames", "Plugin.RpDyeSets", "Plugin.RpPistolPoses", "Plugin.RpPistolPoseTips",
        "Plugin.RpPistolDyes", "Plugin.RpPistolSets", "Plugin.RpGlassWords", "Plugin.RpShelfWords", "Plugin.RpPlayWords", "Plugin.RpGymWords",
        "Plugin.RpTopNames_", "Plugin.RpTopTips", "Settings.RpLollyAt",
        "Plugin.myStatus", "Plugin.StatusFits", "StatusLine.All",
        "Plugin.TakeAutoChoices", "Plugin.LeaveRefusals", "Plugin.onceKept", "Plugin.autoPairSaid", "Plugin.hereAt", "Plugin.hereSentAt",
        "AutoPairPref.Own", "AutoPairPref.LewdOk", "SyncPair.LewdOk", "Settings.HonorificStats", "HonorificStat.On", "HonorificStat.Text",
        "Plugin.TitleStats", "TitleStat.Key", "TitleStat.Name", "TitleStat.Adult", "TitleStat.Message", "Plugin.titleTurns",
        "TitleTurns.Show", "Plugin.titleTypedAt", "StatTitle.Made", "StatTitle.GradientNames", "StatTitle.Motions",
    };

    private readonly SlappyBridge bridge;
    private readonly Func<nint> selfAddress;
    private readonly Func<IGameObject?> currentTarget;
    private readonly Func<string, bool> runCommand;
    private readonly Func<bool> inGpose;

    private object? inst;
    private Type? pluginType;
    private readonly Dictionary<string, MemberInfo?> cache = new();
    private readonly Dictionary<(Type, string), FieldInfo?> objectFields = new();
    private readonly HashSet<string> warned = new();
    private readonly HashSet<string> used = new();
    private long lastRefresh;

    public ReflectionSlappy(SlappyBridge bridge, Func<nint> selfAddress, Func<IGameObject?> currentTarget, Func<string, bool> runCommand,
        Func<bool> inGpose)
    {
        this.inGpose = inGpose;
        this.bridge = bridge;
        this.selfAddress = selfAddress;
        this.currentTarget = currentTarget;
        this.runCommand = runCommand;
    }

    /// <summary>slappy can be reloaded, so look again every 2 seconds</summary>
    public void Tick()
    {
        var now = Environment.TickCount64;
        if (now - lastRefresh >= 2000)
        {
            lastRefresh = now;
            bridge.Refresh();
        }
        if (!ReferenceEquals(bridge.Instance, inst))
        {
            inst = bridge.Instance;
            pluginType = inst?.GetType();
            cache.Clear();
            objectFields.Clear();
            warned.Clear();
            bodyCache.Clear();
            settingPaths.Clear();
            Ui.Words.SlappyHasStatusNotes = inst != null && HasSetting("HideLockNote");
            Ui.Words.SlappyDragsElbow = inst != null && HasSetting("GrabObjects");
            Ui.Words.SlappyClonesFight = inst != null && Has("Plugin.fightDummyWho");
            Ui.Words.SlappyMoreProps = inst != null && HasWornProps;
            clonesLeash = false;
            faceStyleIds = null;
            idleFaces = null;
            beforeSaved = null;
        }
    }

    public bool Available => inst != null;
    public string? Version => bridge.Version;

    /// <summary>everything used so far. the self test checks it's all in <see cref="Members"/></summary>
    public IReadOnlyCollection<string> Used => used;

    private Type? OwnerType(string owner)
    {
        if (pluginType == null) return null;
        return owner switch
        {
            "Plugin" => pluginType,
            "ZoneDef" or "Settings" or "DpsPreset" or "HolePreset" or "DpsHole" or "CarryData" or "SyncPair" or "PairAudioSettings" or "ToyLink" or "AutoPairPref"
                or "CageSetup" or "ToyRoute" or "IdleFacePreset" or "RpRecipes" or "RpTipsy" or "RpCaffeine" or "StatusLine" or "StatTitle" or "HonorificStat" or "TitleTurns" or "AnimRow" => pluginType.Assembly.GetType("GrabbySlappy." + owner),
            "Prop" or "PropRig" or "PropScene" or "GlassTops" or "TopHold" or "RpStrength" => pluginType.Assembly.GetType("SlappyProps." + owner),
            _ => pluginType.GetNestedType(owner, All),
        };
    }

    /// <summary>null if missing</summary>
    public MemberInfo? Resolve(string owner, string name, char kind, int args)
    {
        var key = $"{owner}.{name}";
        if (cache.TryGetValue(key, out var m)) return m;
        m = null;
        try
        {
            for (var t = OwnerType(owner); t != null && m == null; t = t.BaseType)
            {
                m = kind switch
                {
                    // a field can become a property, and a method can gain optional arguments. both still count
                    'f' => (MemberInfo?)t.GetField(name, All | BindingFlags.DeclaredOnly) ?? t.GetProperty(name, All | BindingFlags.DeclaredOnly),
                    'p' => t.GetProperty(name, All | BindingFlags.DeclaredOnly),
                    _ => t.GetMethods(All | BindingFlags.DeclaredOnly).FirstOrDefault(x => x.Name == name && x.GetParameters().Length == args)
                         ?? t.GetMethods(All | BindingFlags.DeclaredOnly).FirstOrDefault(x => x.Name == name && x.GetParameters().Length > args &&
                             x.GetParameters().Skip(args).All(q => q.IsOptional)),
                };
            }
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, $"Looking up Slappy member {key} failed");
        }
        cache[key] = m;
        return m;
    }

    /// <summary>what slappyhook uses but this slappy doesn't have. newer ones only miss something because slappy is older</summary>
    public (string[] Missing, string[] Newer) MissingMembers()
    {
        if (!Available) return (Array.Empty<string>(), Array.Empty<string>());
        var gone = Members.Where(m => Resolve(m.Owner, m.Name, m.Kind, m.Args) == null).Select(m => $"{m.Owner}.{m.Name}").ToLookup(Optional.Contains);
        return (gone[false].ToArray(), gone[true].ToArray());
    }

    private MemberInfo? Member(string key)
    {
        used.Add(key);
        if (cache.TryGetValue(key, out var cached)) return cached;
        var dot = key.IndexOf('.');
        var owner = key[..dot];
        var name = key[(dot + 1)..];
        var entry = Members.FirstOrDefault(x => x.Owner == owner && x.Name == name);
        var m = entry.Name == null ? null : Resolve(owner, name, entry.Kind, entry.Args);
        if (m == null) Warn(key, entry.Name == null ? "not in the member list" : "missing in this Slappy version");
        return m;
    }

    private void Warn(string key, string what)
    {
        if (!Available || Optional.Contains(key) || !warned.Add(key)) return;
        Plugin.Log.Warning($"Slappy member {key} {what}: the part of the window that needs it is turned off.");
    }

    private bool Has(string key) => Member(key) != null;

    /// <summary>a static one works too</summary>
    private object? Get(string key)
    {
        if (inst == null) return null;
        try
        {
            return Member(key) switch
            {
                FieldInfo f => f.GetValue(f.IsStatic ? null : inst),
                PropertyInfo p => p.GetValue(p.GetMethod?.IsStatic == true ? null : inst),
                _ => null,
            };
        }
        catch (Exception e)
        {
            Fail(key, e);
            return null;
        }
    }

    private T Get<T>(string key, T fallback = default!) => Get(key) is T v ? v : fallback;

    private void Set(string key, object? value)
    {
        if (inst == null) return;
        try
        {
            if (Member(key) is FieldInfo f) f.SetValue(f.IsStatic ? null : inst, value);
        }
        catch (Exception e)
        {
            Fail(key, e);
        }
    }

    private object? Call(string key, params object?[] args) => CallOn(inst, key, args);

    private object? CallOn(object? target, string key, object?[] args)
    {
        if (inst == null) return null;
        try
        {
            if (Member(key) is not MethodInfo m) return null;
            var ps = m.GetParameters();
            if (ps.Length > args.Length) args = args.Concat(ps.Skip(args.Length).Select(q => q.DefaultValue)).ToArray();
            return m.Invoke(m.IsStatic ? null : target, args);
        }
        catch (Exception e)
        {
            Fail(key, e);
            return null;
        }
    }

    /// <summary>how many members threw, for the self test</summary>
    public int Failures { get; private set; }

    private void Fail(string key, Exception e)
    {
        if (!warned.Add("fail:" + key)) return;
        Failures++;
        Plugin.Log.Warning(e, $"Slappy member {key} failed");
    }

    /// <summary>from one of slappy's own objects (a hand, a leash, a tuple)</summary>
    private object? Field(object? o, string key)
    {
        if (o == null) return null;
        try
        {
            var t = o.GetType();
            if (!objectFields.TryGetValue((t, key), out var f))
            {
                var name = key[(key.IndexOf('.') + 1)..];
                if (key.StartsWith("Tuple.", StringComparison.Ordinal))
                    f = t.GetField(name, All);
                else
                {
                    used.Add(key);
                    f = Member(key) as FieldInfo;
                    if (f != null && !f.DeclaringType!.IsAssignableFrom(t)) f = t.GetField(name, All);
                }
                objectFields[(t, key)] = f;
            }
            return f?.GetValue(o);
        }
        catch (Exception e)
        {
            Fail(key, e);
            return null;
        }
    }

    /// <summary>a property of one of slappy's record structs, by name (PairRow)</summary>
    private object? RowProp(object? o, string name)
    {
        if (o == null) return null;
        try { return o.GetType().GetProperty(name, All)?.GetValue(o); }
        catch (Exception e) { Fail("RowProp." + name, e); return null; }
    }

    private object? MainConfig => Get("Plugin.mainConfig");

    private object? ConfigValue(string key)
    {
        var cfg = MainConfig;
        if (cfg == null || Member(key) is not FieldInfo f) return null;
        try { return f.GetValue(cfg); }
        catch (Exception e) { Fail(key, e); return null; }
    }

    /// <summary>goes into mainConfig, never the gpose copy, then saves</summary>
    private void WriteSetting(string key, object value)
    {
        var cfg = MainConfig;
        if (cfg == null || Member(key) is not FieldInfo f) return;
        try
        {
            f.SetValue(cfg, value);
            Call("Plugin.Save");
        }
        catch (Exception e)
        {
            Fail(key, e);
        }
    }

    private static IEnumerable<object> Items(object? collection)
    {
        if (collection is not IEnumerable e) yield break;
        // a copy, slappy changes these lists on its own frames
        foreach (var x in e.Cast<object?>().ToArray())
            if (x != null) yield return x;
    }

    private string NameOf(nint actor) => Call("Plugin.NameOf", actor) as string ?? "Someone";

    private Person? PersonOf(nint actor) => actor == 0 ? null : new Person(actor, NameOf(actor));

    public Person? Self
    {
        get
        {
            var me = selfAddress();
            return me == 0 ? null : new Person(me, NameOf(me));
        }
    }

    public Person? Target
    {
        get
        {
            if (currentTarget() is not ICharacter c || c.Address == selfAddress()) return null;
            return new Person(c.Address, c.Name.TextValue);
        }
    }

    public Person? PlayerTarget =>
        currentTarget() is Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter c && c.Address != selfAddress()
            ? new Person(c.Address, c.Name.TextValue) : null;

    public bool TargetsSelf => currentTarget() is { } t && t.Address != 0 && t.Address == selfAddress();

    public bool SelfLalafell => Get<bool>("Plugin.SelfLalafell");

    public bool Enabled => ConfigValue("Settings.Enabled") as bool? ?? true;

    public void SetEnabled(bool on) => WriteSetting("Settings.Enabled", on);

    private void Command(string args)
    {
        if (!runCommand("/slappy " + args))
            Plugin.Log.Warning($"/slappy {args} was not handled (is Slappy loaded?)");
    }
}

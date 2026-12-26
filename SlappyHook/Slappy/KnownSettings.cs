using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>
/// slappy's settings as of the last update we looked at. anything not listed shows under "New from Slappy".
/// after a slappy update add the new ones here and give them a control, or put them in <see
/// cref="Ignored"/>
/// </summary>
public static class KnownSettings
{
    /// <summary>slappy has no control for these either</summary>
    public static readonly HashSet<string> Ignored = new()
    {
        "PenisBendMost", "PenisCollides",
        // folds and spots slappy keeps for its own window, nothing to set (0.1.1610)
        "TogetherCollapsed", "FunCollapsed", "DpsCollapsed", "PhoneRemote",
        // slappy's own window layout and settings browser, nothing to set here (0.1.1660)
        "SectionOrder", "SettingsPage", "HideSettingsOverview", "ClosedSettingsChapters", "FavoriteSettings", "CharacterCollapsed", "PairListRows", "SquirtSpot", "MilkSpot", "GrabTitsSpot", "GrabTitsSpotOff",
        // the phone's camera and arm tuning: only in slappy's dev window, or left over from before each camera had its own.
        // PhoneBarAt is where you dragged slappy's phone bar
        "PhoneBarAt",
        // where slappy keeps props, their poses and its own window's folds, and an old switch read once (0.1.1885)
        "Version", "RpEdits", "RpPoses", "RpTab", "RpSections", "RpBubbleAt", "RpHolds", "RpLipAt", "RpScreen", "CountsReset",
        // what slappy keeps for each prop, and what it has no control for itself (0.1.1933). HonorificLast: whose turn it is
        "RpDyes", "RpLollyAt", "RpTumble", "RpKick", "RpShards", "RpSleepFor", "RpIce", "RpSmoke", "RpLife", "HonorificLast",
        // slappy's own quick bar. ours is a separate one
        "QuickBar",
        // set by dragging on slappy's own handles or the shot, or old values read once (0.1.1775)
        "ToySizes", "ToyLengths", "ToyWidths", "ToyClears", "ToyColors", "ToyAccents", "ToyEdits", "FacePoseFolder", "PhoneSquare", "AutoPrefsHaveCodes",
        "PhoneTextAt", "PhoneTextTall", "PhoneCrowdWithin", "PhoneCrowdNpc", "PhoneCrowdPc",
        "PhoneAcross", "PhoneAlong", "PhoneArmDown", "PhoneArmForward", "PhoneArmSide", "PhoneArmStretch", "PhoneBack",
        "PhoneBackOut", "PhoneCamHeight", "PhoneCamRace", "PhoneCamSide", "PhoneCamToward", "PhoneCamUp", "PhoneChestShare",
        "PhoneDistance", "PhoneElbowBack", "PhoneElbowDown", "PhoneElbowOut", "PhoneEyes", "PhoneEyesAimSide", "PhoneEyesAimUp",
        "PhoneEyesByGame", "PhoneEyesForward", "PhoneEyesMost", "PhoneEyesUp", "PhoneFingerBend", "PhoneFingerOpen", "PhoneFlipCamera",
        "PhoneFovLeast", "PhoneFovMost", "PhoneFovStart", "PhoneGuideSquare", "PhoneGuideWide", "PhoneHandRoll", "PhoneHandTilt",
        "PhoneHideHand", "PhoneHideUi", "PhoneHoldForward", "PhoneHoldUp", "PhoneLook", "PhoneLookMost", "PhoneMe",
        "PhoneMeX", "PhoneMeY", "PhoneMeZ", "PhoneNeckShare", "PhonePalmOut", "PhonePitch", "PhoneReach",
        "PhoneRoll", "PhoneSeen", "PhoneSelfieDown", "PhoneSelfieLeft", "PhoneSelfieLowFar", "PhoneSelfieRight", "PhoneSelfieUp",
        "PhoneShoulderMost", "PhoneShoulderShare", "PhoneSitDown", "PhoneSize", "PhoneThumbAcross", "PhoneThumbBend", "PhoneWristBack",
        "PhoneYaw",
    };

    public static readonly HashSet<string> Fields = new()
    {
        "StatusNoteWays", "NotesLocked", "NoteX", "NoteY",
        "OverrideGameKeybinds",
        "IHavePenis", "IHavePussy",
        "ConsentNotifications", "SquirtSpotSet", "MilkSpotSet", "SquirtOnClimax", "LactateOnClimax", "MilkDrips", "PussyDrips", "MilkDripsDps",
        "MilkThickness", "SquirtThickness", "SquirtAim", "MilkAim", "SquirtAimSide", "MilkAimSide", "SquirtPower", "MilkPower", "OralLickGap",
        "OralRimGap", "GrabTitsSpotSet",
        "ArmClearance", "AutoAlign", "AutoDenyCarry", "AutoDenyDps", "AutoDenyHands", "AutoDenyKiss",
        "AutoDenyLeash", "AutoDenyUndress", "AutoPair", "AutoPairPrefs", "AvoidBody", "BallDroop",
        "BallDroopMost", "BallLower", "BallPhysics", "Balls", "BallsShrink", "Belly",
        "BellyDepthFrom", "BellyDepthTo", "BellyFills", "BjGagSound", "BjGagVolume", "BjGags",
        "BjSuckSound", "BjSucks", "BjVolume", "Bounce", "BreastTune", "Breasts",
        "Butt", "ButtTune", "ButtholeGapes", "ButtholeOpens", "ButtholeStrength", "CancelArmChanges",
        "CarryForeIn", "CarryForeUp", "CarryKey", "CarryNudges", "CarryPalmRoll", "CarryTurns",
        "CarryUpperForward", "CarryUpperOut", "CarryWristIn", "CarryWristUp", "CharacterSyncs", "ChatMuted",
        "ClickMoveTest", "ClickTime", "ClimaxKey", "ClimaxSound", "ClimaxUi", "CodePins",
        "CompactBottom", "CrouchKey", "CumAimKey", "MilkKey", "GrabTitsMode", "GrabTitsSpeed", "PovHead", "PovHeadSink", "PovHeadSize", "CumAmount", "CumColor", "CumDefaults",
        "CumDistance", "CumDistanceMax", "CumDistanceMin", "CumDroplets", "CumEyeClose", "CumGlow",
        "CumKey", "CumOn", "CumRopeThickMax", "CumRopeThickMin", "CumShowTip", "CumSplats",
        "CumSpread", "CumSurfaceOffset", "CumThickness", "CumTipAlong", "CumTipAlongF", "CumTipPitch",
        "CumTipPitchF", "CumTipSide", "CumTipSideF", "CumTipUp", "CumTipUpF", "CumTipYaw",
        "CumTipYawF", "DangleNoLeft", "DangleNoRight", "DangleNpcs", "DangleParts", "DangleStrength",
        "DangleStyle", "DebugLog", "DefCarryOk", "DefDpsOk", "DefHandsOk", "DefKissOk",
        "DefLeashOk", "DefTouchOk", "DefUndressOk", "DelayedFollowDrawn", "DelayedFollowSeconds", "DelayedFollowing",
        "DevKey", "DpsAutoOpen", "DpsDefaults3", "DpsDefaults4", "DpsHoles", "DpsOn",
        "DpsPresets", "DpsPropOffsets", "DpsSectionOpen", "DpsSettingsOpen", "DpsShowSpots", "DpsSpeed",
        "DpsStartNudge", "DpsToyHole", "DpsToySize", "DpsToySpeed", "DripSolid", "DripTipAlong",
        "DripTipSide", "DripTipUp", "EarRadius", "Ears", "ElbowBack", "ElbowDown",
        "ElbowDrop", "ElbowEase", "ElbowFlip", "ElbowOut", "ElbowTurn", "Enabled",
        "FaceAwayAngle", "FaceStrength", "FacesOn", "FightBarAt", "FingerCurl", "FlipBlend",
        "FlipHeightBreasts", "FlipHeightButt", "FlipPalm", "FollowWhenLed", "GposeAutoOpen",
        "GposePuppet", "GposeWindowOpens", "GrabApproach", "GrabCrouchOn", "GrabSqueeze", "GrabTwist",
        "GroupKey", "Hair", "HairOff", "HandDebug", "HandDistance", "HandLockKey",
        "HandSlaps", "HandStrokes", "HasPenis", "HeartAt", "HeartHideWithUi", "HeartOpacity",
        "HeartScale", "HideLockNote", "HideMirrorNote", "HoldHandsKey", "HoldHandsToggle", "HoldNudges",
        "HolePresets", "HolesFit", "HugKey", "InDuty", "InGpose", "IntroSeen",
        "JiggleOn", "JigglePartStyle", "JiggleStrength", "JiggleStyle", "KeepNpcsInView", "Key",
        "KeybindHuds", "KeybindJobs", "KeybindNoWeapon", "KissCrouch", "KissKey", "KissSounds",
        "KissToggle", "KnotAtCm", "KnotGiveCm", "KnotOn", "LastWindowZoom", "LeadByHand",
        "LeadDrag", "LeadSettle", "LeadStart", "LeadStrangersTest", "LeadTrail", "LeashBend",
        "LeashBendAlways", "LeashBendArmsHang", "LeashBendHead", "LeashBendMax", "LeashBendRange", "LeashBodyHeight",
        "LeashChainScale", "LeashClearance", "LeashClipBack", "LeashClipDown", "LeashClipForward", "LeashCrotchDown",
        "LeashCrotchOut", "LeashCuffBackOut", "LeashCuffBackUp", "LeashCuffFrontOut", "LeashCuffFrontUp", "LeashDistanceScale",
        "LeashFrontAngle", "LeashFrontArm", "LeashFrontDistance", "LeashFrontForearm", "LeashGlowCleared", "LeashGripAlong",
        "LeashGripCurl", "LeashGripOut", "LeashGripSide", "LeashHandleColor", "LeashHandleLength", "LeashHandleThick",
        "LeashHandleTwist", "LeashHandleV2", "LeashHandleWidth", "LeashKeepApart", "LeashKey", "LeashKneel",
        "LeashKneelBelow", "LeashMinionOut", "LeashMode", "LeashNippleDown", "LeashNippleOut", "LeashNippleSkinOut",
        "LeashPicker", "LeashPlaceNow", "LeashPlugBack", "LeashPlugDown", "LeashPlugTilt", "LeashPull",
        "LeashReach", "LeashReelSize", "LeashRetractMax", "LeashRingAlong", "LeashRingSize", "LeashRingSlides",
        "LeashScaleByBody", "LeashShowSpots", "LeashSize", "LeashSkin", "LeashSkinLooks", "LeashSpotAngle",
        "LeashSpotDistance", "LeashThickness", "LeashThumbCurl", "LeashType", "LeashVanillaTest", "LeashWindow",
        "LeashYank", "LeashYankAnim", "LeashYankAnimOn", "LeashYankArm", "LeashYankBend", "LeashYankOnClick",
        "LeashYankStep", "LeftHandKey", "LegacyWasOn", "LetGoKey", "LetGoPast", "LipKissKey",
        "LipKissToggle", "LipsOffset", "LipsOffsetSet", "MatchFacing", "MaxDistance", "MeshPick",
        "MoanFar", "MoanGender", "MoanOn", "MoanRate", "MoanVoice", "MoanVoiceMale",
        "MoanVolume", "MoreArmExamples", "MouthDefaults2", "MouthFar", "MouthJaw", "MouthOpens",
        "MoveCarriedBones", "NpcsThroughTeleports", "OralBob", "OralBobFrom", "OralBobSpeed", "OralBobTo",
        "OralLick", "OralLickLength", "OralLickSpeed", "OralLickVolume", "OralTongue", "Others",
        "PairCopies", "PalmTurn", "PartialUndress", "Penis", "PenisAdaptiveGrip", "PenisBendMost",
        "PenisCollides", "PenisDefaults", "PenisFit", "PenisGripTilt", "PenisHandDistance", "PenisPermaSoft",
        "PenisPhysicsOn", "PenisRadius", "PenisRests", "PenisSoftAfterCums", "PenisSoftOut", "PenisSoftUp",
        "PenisSoftens", "PenisStaysHard", "PenisSwingDown", "PenisSwingSides", "PenisSwingUp", "PenisTip",
        "PenisTipF", "PenisTipSet", "PenisTipSetF", "PerfLog", "PermaDangle",
        "PhoneAimKey", "PhoneCaseColor", "PhoneGrid", "PhoneLight", "PhoneLightBrightness", "PhoneLightColour",
        "PhoneLightOut", "PhoneLightRange", "PhoneNoticeOff", "PhonePortrait", "PhoneRightHand", "PhoneSelfie",
        "PhoneStick", "PhoneStickLength",
        "PickDistance", "PlapBoost", "PlapFar",
        "PlapOn", "PlapSound", "PullLimit", "PussyGapes", "PussyOpens", "PussyStrength",
        "ReachTo8", "ReactOn", "ReactStrength", "RealPairs", "RightHandKey", "RoomEcho",
        "RueBelly", "Self", "ServerInfoBar", "SfxAll", "SfxDamp", "SfxFarCutoff",
        "SfxFarReverb", "SfxMuffle", "SfxPan", "SfxPreDelayMs", "SfxReverb", "SfxRoom",
        "SfxWidth", "ShoulderHelp", "ShowCircles", "ShowHandPreview", "HandPreviewGpu", "HandPreviewColor", "HandPreviewFarColor", "SignFile", "SignPlaces", "SlideKey",
        "SnapToSkin", "SndFingerFar", "SndFingerOn", "SndFingerVolume", "SndHeartOn", "SndHeartVolume",
        "SndSquelchFar", "SndSquelchOn", "SndSquelchVolume", "SndStrokeFar", "SndStrokeOn", "SndStrokeVolume",
        "SndThrobFar", "SndThrobOn", "SndThrobVolume", "SndTitsFar", "SndTitsOn", "SndTitsVolume",
        "SoundDistance", "SoundDps", "SoundDpsOthers", "SoundKiss", "SoundLeash", "SoundSlaps", "PairAudio",
        "SoundVolume", "Sounds", "StatCame", "StatClimaxes", "StatDeaths", "StatFilled",
        "StatHandsHeld", "StatHugsGiven", "StatHugsTaken", "StatImpactsGiven", "StatImpactsTaken", "StatKills",
        "StatKissesGiven", "StatKissesTaken", "StatLeashesClipped", "StatSlapsGiven", "StatSlapsTaken", "StatStrokesGiven",
        "StatStrokesTaken", "StatSucksGiven", "StatSucksTaken", "StatTimesLeashed", "StatUndressed", "StatsOn",
        "SteadyElbows", "Strength", "SyncEnabled", "SyncKey", "SyncOwner", "SyncPairs",
        "SyncServer", "Tail", "TailRadius", "ThighJiggleBones", "Thighs", "ThroatDepthFrom",
        "ThroatDepthTo", "ThroatOn", "ThroatStrength", "ThumbBaseBend", "ThumbCurl", "ThumbHinge",
        "ThumbLift", "ThumbOpen", "ThumbSpread", "ThumbTipBend", "ThumbTwist", "TitsBob",
        "TitsCrouch", "TitsDepth", "TitsMirror", "TitsMove", "ToysDepthGiven",
        "ToysDepthStrength", "ToysDepthTaken", "ToysDevicesOff", "ToysMax", "ToysOn", "ToysPlapsGiven",
        "ToysPlapsStrength", "ToysPlapsTaken", "ToysSlapsGiven", "ToysSlapsStrength", "ToysSlapsTaken", "ToysStopKey",
        "ToysUrl", "UnderwearAs", "UnderwearOn", "UnderwearWith", "UndressAs", "UndressKey",
        "UndressWith", "UpDownMirrorKey", "UseHands", "VanillaFollow", "WalkWhenHolding", "WalkWithPair",
        "WindowZooms", "WorldGrabTest", "WrapFingers",
        // slappy 0.1.1610
        "CageSquirt", "CageSquirtStyle", "Cages", "FaceStyle", "FaceTongue", "FaceGiverStyle", "FaceGiverTongue", "FaceDrool", "FaceLipRest", "FaceTongueRest", "ToysRoutes", "ToysRemoteTaken", "ToysRemoteStrength", "RemoteToys", "RemoteToyPhone", "RemoteToyHands", "RemoteToyShake", "RemoteToyShakeStrength", "TailDragKey",
        // slappy 0.1.1660
        "ConsentSound", "SoundChainMoving", "SoundLeashVolume", "IdleFace", "IdleFaceCombine", "IdleFaceMouth", "IdleFaceFavorites", "IdleFaceStrength", "PreserveEmotion", "PreserveSign", "IdleFaceLinked", "IdleMouthStrength", "IdleCheekStrength", "IdleFaceTongueSide", "FaceTongueSide", "IdleFaceInEmotes", "IdleFaceTongue", "IdleFaceDrool", "IdleFaceTongueLift", "FaceTongueLift", "SignEdits",
        // slappy 0.1.1700
        "PairEmotes",
        // slappy 0.1.1775
        "ToyMotionKey", "ToyMotionToggle", "ToySpeed", "ToyDepth", "ToyDepthMin", "ToyVibe", "ToyFloppy", "ToyPattern", "ToyArch", "PhoneShake", "PhoneShape", "ToysDepthMouth", "ToysDepthTits", "ToysDepthHands", "ToysWandTaken", "ToysWandGiven", "ToysWandStrength",
        // slappy 0.1.1885
        "ShowPosePreview", "GrabObjects", "MeasuredSpots", "RpSounds", "RpBubble", "RpLoose", "RpBubbleScale", "RpBubbleOpacity", "AnimSync",
        "RpHead", "RpWears", "RpScreenDrunk", "RpScreenHigh", "RpScreenCalm", "RpTipsyBody", "RpTipsyWalk", "RpShare", "RpMixes",
        // slappy 0.1.1933
        "RpBreaks", "RpCatch", "RpPassOut", "RpScreenOut", "RpCaffeineBody", "RpScreenCaffeine", "RpCaffeineLooks", "RpEarsOn", "RpEarsAll", "RpEars", "RpFed", "RpLetIn",
        "RpBurnsFor", "RpTossStays", "RpTossSpent", "RpRealSmokes", "RpPuffs",
        "HonorificOn", "HonorificUnder", "HonorificColourOn", "HonorificSupporter", "HonorificStats", "HonorificAlways", "HonorificSeconds", "HonorificColour", "HonorificGlow", "HonorificGlow2",
        "HonorificGlowKind", "HonorificGradient", "HonorificMotion",
    };
}

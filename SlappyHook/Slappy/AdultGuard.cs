using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using GameCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace SlappyHook.Slappy;

/// <summary>
/// no 18+ for lalafells. checks the game itself, not only slappy: your race, the model being drawn
/// (glamourer or mods) and slappy's own answer. anything that can't be read counts as not allowed.
/// </summary>
public static class AdultGuard
{
    /// <summary>in the game's race list</summary>
    private const byte LalafellRace = 3;

    /// <summary>false until the first good reading</summary>
    public static bool Allowed { get; private set; }

    /// <summary>shown in the tooltips, null while allowed</summary>
    public static string? Why { get; private set; } = Ui.Words.AdultNoCharacter;

    public static void Tick(IObjectTable objects, ISlappy slappy) => (Allowed, Why) = Read(objects, slappy);

    /// <summary>reads it now instead of using this frame's answer. everything that starts 18+ asks this</summary>
    public static bool Check(IObjectTable objects, ISlappy slappy) => Read(objects, slappy).Allowed;

    private static unsafe (bool Allowed, string? Why) Read(IObjectTable objects, ISlappy slappy)
    {
        try
        {
            if (objects.LocalPlayer is not { } me || me.Address == 0) return (false, Ui.Words.AdultNoCharacter);
            if (me.Customize.Length <= (int)CustomizeIndex.Race || me.Customize[(int)CustomizeIndex.Race] == LalafellRace)
                return (false, Ui.Words.Lalafell);
            var character = (GameCharacter*)me.Address;
            var draw = character->GameObject.DrawObject;
            if (draw == null || draw->Object.GetObjectType() != ObjectType.CharacterBase) return (false, Ui.Words.AdultNoCharacter);
            var body = (CharacterBase*)draw;
            if (body->GetModelType() != CharacterBase.ModelType.Human) return (false, Ui.Words.AdultNoCharacter);
            var code = ((Human*)body)->RaceSexId;
            if (code / 100 is 11 or 12) return (false, Ui.Words.Lalafell);
            if (slappy.SelfLalafell) return (false, Ui.Words.Lalafell);
            return (true, null);
        }
        catch
        {
            return (false, Ui.Words.AdultNoCharacter);
        }
    }
}

using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>one of slappy's saved idle faces. eyes and mouth are the names of its faces, null for none</summary>
public sealed record SavedFace(string Name, string? Eyes, string? Mouth, bool Mixed, bool Tongue, bool Drool, bool Worn);

// picking idle faces, mixing two of them, and the saved ones (0.1.1697)
public partial interface ISlappy
{
    /// <summary>an idle face shows now, also when only the mouth of a mix has one</summary>
    bool FaceOn { get; }
    /// <summary>0 for none. in a mix it's the eyes' face</summary>
    void WearFace(int id);
    /// <summary>0 for none, only shows in a mix</summary>
    void WearFaceMouth(int id);
    void MixFaces(bool on);
    /// <summary>null when this slappy can't save faces</summary>
    IReadOnlyList<SavedFace>? SavedFaces();
    void WearSavedFace(int index);
    /// <summary>replaces the one with the same name</summary>
    void SaveFace(string name);
    void DeleteSavedFace(int index);
}

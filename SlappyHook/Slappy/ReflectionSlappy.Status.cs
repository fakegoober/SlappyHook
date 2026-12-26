using System;
using System.Collections.Generic;

namespace SlappyHook.Slappy;

// a status over your name (CharacterStatus.cs, 0.1.1933)
public sealed partial class ReflectionSlappy
{
    public bool HasNameStatus => Has("Plugin.myStatus") && Has("StatusLine.All");

    public IReadOnlyList<NameStatus> NameStatuses
    {
        get
        {
            var list = new List<NameStatus>();
            if (!HasNameStatus) return list;
            var me = SelfNow;
            var id = 0;
            foreach (var s in Items(Get("StatusLine.All")))
            {
                // the first one is none
                if (id > 0 && Field(s, "Tuple.Item1") is string { Length: > 0 } name)
                    list.Add(new NameStatus(id, name, Field(s, "Tuple.Item2") is true, me == 0 || Call("Plugin.StatusFits", me, id) is not false));
                id++;
            }
            return list;
        }
    }

    public int NameStatusOn => HasNameStatus ? Get<int>("Plugin.myStatus") : 0;

    public void SetNameStatus(int id)
    {
        if (HasNameStatus) Set("Plugin.myStatus", id);
    }

    private void AddNameStatus(List<NowRow> rows)
    {
        if (NameStatusOn is not 0 and var on && Get("StatusLine.All") is Array all && on < all.Length)
            rows.Add(new NowRow { Kind = NowKind.NameStatus, Text = Field(all.GetValue(on), "Tuple.Item1") as string ?? "" });
    }
}

using System;
using Overload.Core;
using UnityEngine;

namespace Overload.Presentation
{
    public static class ConfigLoader
    {
        static T Read<T>(string key)
        {
            var file = Resources.Load<TextAsset>("Data/" + key);
            if (!file) throw new InvalidOperationException("Missing Resources/Data/" + key);
            return JsonUtility.FromJson<T>(file.text);
        }

        public static GameDatabase Load() => new GameDatabase(Read<Constants>("constants"),
            Read<Table<Character>>("characters").items, Read<MetaConfig>("meta_upgrades"),
            Read<Table<Weapon>>("weapons").items,
            Read<EnemyTable>("enemies"),
            Read<Training>("training"), Read<Table<Synergy>>("synergies").items, Read<Table<Wave>>("waves").items,
            Read<Table<ModuleDef>>("modules").items, Read<Table<Protocol>>("events").items, Read<Table<ItemDef>>("items").items);
    }
}

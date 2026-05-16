using MonoMod.Cil;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;

namespace YouNeedTheseClientModInSever
{
    // Please read https://github.com/tModLoader/tModLoader/wiki/Basic-tModLoader-Modding-Guide#mod-skeleton-contents for more information about the various files in a mod.
    public class YouNeedTheseClientModInSever : Mod
    {
        public override void Load()
        {
            var methodInfo = typeof(ModNet).GetMethod("SyncMods", BindingFlags.Static | BindingFlags.NonPublic);
            MonoModHooks.Modify(methodInfo, ilContext =>
            {
                var cursor = new ILCursor(ilContext);
                for (int n = 0; n < 2; n++)
                    if (!cursor.TryGotoNext(i => i.MatchLdloc1()))
                        return;
                cursor.Index += 2;
                cursor.EmitDelegate<Func<int, int>>(count =>
                {
                    var path = Path.Combine(ModLoader.ModPath, "serverHandledClientEnabled.txt");
                    if (!System.IO.File.Exists(path))
                    {
                        var files = Directory.GetFiles(ModLoader.ModPath);
                        foreach (var f in files)
                            if (Path.GetFileNameWithoutExtension(f) == "serverHandledClientEnabled")
                            {
                                path = f;
                                goto label;
                            }
                        return count;

                    }
                label:
                    int extras = 0;
                    var names = System.IO.File.ReadAllLines(path).ToHashSet();
                    var locals = ModOrganizer.FindAllMods();
                    foreach (var mod in locals)
                    {
                        if (mod.properties.side != ModSide.Client)
                            continue;
                        if (mod.Name is not string name || !names.Contains(name))
                            continue;
                        names.Remove(name);
                        extras++;
                    }
                    return count + extras;
                });

                if (!cursor.TryGotoNext(i => i.MatchLdcI4(-1)))
                    return;
                cursor.EmitDelegate<Action<ModPacket, int>>((packet, index) =>
                {
                    var path = Path.Combine(ModLoader.ModPath, "serverHandledClientEnabled.txt");
                    if (!System.IO.File.Exists(path))
                    {
                        var files = Directory.GetFiles(ModLoader.ModPath);
                        foreach (var f in files)
                            if (Path.GetFileNameWithoutExtension(f) == "serverHandledClientEnabled")
                            {
                                path = f;
                                goto label;
                            }
                        return;
                    }
                label:
                    var names = System.IO.File.ReadAllLines(path).ToHashSet();
                    var locals = ModOrganizer.FindAllMods();
                    foreach (var mod in locals)
                    {
                        if (mod.properties.side != ModSide.Client)
                            continue;
                        if (mod.Name is not string name || !names.Contains(name))
                            continue;
                        names.Remove(name);

                        packet.Write(name);
                        packet.Write(mod.Version.ToString());
                        packet.Write(mod.modFile.Hash);
                        packet.Write(0);
                    }
                });
                cursor.EmitLdloc0();
                cursor.EmitLdarg0();
            });
            base.Load();

        }
    }
}

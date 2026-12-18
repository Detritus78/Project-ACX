using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Managers;
using ACE.Server.Network;

namespace ACE.Server.Command.Handlers
{
    /// <summary>
    /// Project ACX: /invasion and /acxinvasion (Managers/AcxInvasions.cs)
    /// </summary>
    public static class ACXInvasionCommands
    {
        [CommandHandler("invasion", AccessLevel.Player, CommandHandlerFlag.RequiresWorld, 0,
            "Shows the elite town invasion under way, if any.")]
        public static void HandleInvasion(Session session, params string[] parameters)
        {
            CommandHandlerHelper.WriteOutputInfo(session, AcxInvasions.Status(false));
        }

        [CommandHandler("acxinvasion", AccessLevel.Admin, CommandHandlerFlag.None, 0,
            "Elite town invasions: status, start one (a town or random; warning minutes, 0 = attack now), stop the current one, kill its invader (to test the corpse), set when the next is rolled, list the towns, or reload towns.json; horde [town] [warning minutes] / horde stop / horde kill / hordes for horde invasions.",
            "[start [town] [warning minutes] | stop | kill | next <minutes> | list | reload | horde [town] [minutes] | horde stop | horde kill | hordes]")]
        public static void HandleAcxInvasion(Session session, params string[] parameters)
        {
            // Project ACX: run on the world thread, which spawning needs (from the console, horde monsters were added to
            // their landblocks off it and never woke up to fight; JJ 2026-12-12: "they are just standing there")
            WorldManager.EnqueueAction(new ACE.Server.Entity.Actions.ActionEventDelegate(() => RunAcxInvasion(session, parameters)));
        }

        private static void RunAcxInvasion(Session session, string[] parameters)
        {
            string result;
            if (parameters.Length == 0)
                result = AcxInvasions.Status(true);
            else if (parameters[0] == "start")
            {
                // town names have spaces ("Fort Tethana"); a trailing number is the warning
                var words = parameters[1..];
                long? warning = null;
                if (words.Length > 0 && long.TryParse(words[^1], out var minutes))
                {
                    warning = minutes;
                    words = words[..^1];
                }
                result = AcxInvasions.AdminStart(string.Join(' ', words), warning);
            }
            else if (parameters[0] == "stop")
                result = AcxInvasions.AdminStop();
            else if (parameters[0] == "kill")
                result = AcxInvasions.AdminKill();
            else if (parameters[0] == "next" && parameters.Length > 1 && int.TryParse(parameters[1], out var next))
                result = AcxInvasions.AdminNext(next);
            else if (parameters[0] == "list")
                result = AcxInvasions.List();
            else if (parameters[0] == "hordes")
                result = AcxHordes.List();
            else if (parameters[0] == "horde")
            {
                // horde [town] [warning minutes] | horde stop | horde kill
                var words = parameters[1..];
                if (words.Length > 0 && words[0] == "stop")
                    result = AcxHordes.AdminStop();
                else if (words.Length > 0 && words[0] == "kill")
                    result = AcxHordes.AdminKill();
                else if (words.Length > 0 && words[0] == "debug")
                    result = AcxHordes.AdminDebug();
                else
                {
                    long? warning = null;
                    if (words.Length > 0 && long.TryParse(words[^1], out var minutes))
                    {
                        warning = minutes;
                        words = words[..^1];
                    }
                    result = AcxHordes.AdminStart(string.Join(' ', words), null, warning);
                }
            }
            else if (parameters[0] == "reload")
                AcxInvasions.Reload(out result);
            else
                result = "Usage: /acxinvasion [start [town] [warning minutes] | stop | kill | next <minutes> | list | reload | horde [town] [minutes] | horde stop | horde kill | hordes]";
            CommandHandlerHelper.WriteOutputInfo(session, result);
        }
            /// <summary>
        /// Project ACX test (2026-12-18, bombs missing Greenspire's Elite Black Rat on a hillside): a monster at an exact spot
        /// from the console, optionally made elite, never rotting. The spot as /loc prints it.
        /// </summary>
        [CommandHandler("acxspawnat", AccessLevel.Admin, CommandHandlerFlag.None, 5,
            "Spawns a monster at an exact spot (as /loc prints it), optionally made elite.",
            "<wcid> <cell> <x> <y> <z> [elite]   e.g. acxspawnat 218 0x2BB50033 [153.748 51.839 14.344] elite")]
        public static void HandleSpawnAt(Session session, params string[] parameters)
        {
            var p = string.Join(" ", parameters).Replace("[", " ").Replace("]", " ").Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var num = System.Globalization.NumberStyles.Float;
            if (p.Length < 5 || !uint.TryParse(p[0], out var wcid)
                || !uint.TryParse(p[1].Replace("0x", "").Replace("0X", ""), System.Globalization.NumberStyles.HexNumber, inv, out var cell)
                || !float.TryParse(p[2], num, inv, out var x) || !float.TryParse(p[3], num, inv, out var y) || !float.TryParse(p[4], num, inv, out var z))
            {
                CommandHandlerHelper.WriteOutputInfo(session, "Usage: acxspawnat <wcid> <cell> <x> <y> <z> [elite]");
                return;
            }
            if (ACE.Server.Factories.WorldObjectFactory.CreateNewWorldObject(wcid) is not ACE.Server.WorldObjects.Creature creature)
            {
                CommandHandlerHelper.WriteOutputInfo(session, $"{wcid} isn't a creature.");
                return;
            }
            creature.Location = new ACE.Entity.Position(cell, x, y, z, 0, 0, 0, 1);
            creature.SetPosition(ACE.Entity.Enum.Properties.PositionType.Home, new ACE.Entity.Position(creature.Location));
            if (p.Length > 5 && p[5].Equals("elite", System.StringComparison.OrdinalIgnoreCase))
                creature.AcxMakeElite();
            creature.TimeToRot = -1;
            if (!creature.EnterWorld())
            {
                CommandHandlerHelper.WriteOutputInfo(session, $"{creature.Name} couldn't enter the world there.");
                return;
            }
            CommandHandlerHelper.WriteOutputInfo(session, $"{creature.Name} 0x{creature.Guid.Full:X8} at {creature.Location.ToLOCString()}");
        }
            /// <summary>
        /// Project ACX diagnostic (2026-12-18, bombs stopping on a monster's body and counting as the environment): what the
        /// server holds for an object id: the landblock's object, its physics body and the weenie link behind it, the body the
        /// physics engine registers for the id, and every body with that id in its cell (objects and shadows).
        /// </summary>
        [CommandHandler("acxbody", AccessLevel.Admin, CommandHandlerFlag.None, 2,
            "Shows an object's landblock entry and physics bodies.", "<landblock hex, e.g. 2BB5> <object id hex>")]
        public static void HandleBody(Session session, params string[] parameters)
        {
            var hex = System.Globalization.NumberStyles.HexNumber;
            if (!uint.TryParse(parameters[0].Replace("0x", ""), hex, null, out var lbid) || !uint.TryParse(parameters[1].Replace("0x", ""), hex, null, out var id))
            {
                CommandHandlerHelper.WriteOutputInfo(session, "Usage: acxbody <landblock> <object id>");
                return;
            }
            var lb = LandblockManager.GetLandblock(new ACE.Entity.LandblockId((lbid & 0xFFFF) << 16 | 0xFFFF), false);
            var wo = lb?.GetObject(id);
            var body = wo?.PhysicsObj;
            var reg = ACE.Server.Physics.Managers.ServerObjectManager.GetObjectA(id);
            var lines = new System.Collections.Generic.List<string>
            {
                $"landblock object: {(wo == null ? "none" : $"{wo.Name} at {wo.Location?.ToLOCString()}")}",
                $"its body: {(body == null ? "none" : $"#{body.GetHashCode():X8} cell 0x{body.CurCell?.ID ?? 0:X8}, links back to it: {ReferenceEquals(body.WeenieObj?.WorldObject, wo)}, link target {body.WeenieObj?.WorldObject?.Name ?? "(gone)"}")}",
                $"registered body for the id: {(reg == null ? "none" : $"#{reg.GetHashCode():X8}{(ReferenceEquals(reg, body) ? " (the same)" : " (A DIFFERENT ONE)")} cell 0x{reg.CurCell?.ID ?? 0:X8}, link target {reg.WeenieObj?.WorldObject?.Name ?? "(gone)"}")}",
            };
            foreach (var cell in new[] { body?.CurCell, reg?.CurCell }.Where(c => c != null).Distinct())
            {
                var objs = cell.ObjectList?.Where(o => o != null && o.ID == id).Select(o => $"#{o.GetHashCode():X8}") ?? System.Linq.Enumerable.Empty<string>();
                var shadows = cell.ShadowObjectList?.Where(sh => sh?.PhysicsObj != null && sh.PhysicsObj.ID == id).Select(sh => $"#{sh.PhysicsObj.GetHashCode():X8}") ?? System.Linq.Enumerable.Empty<string>();
                lines.Add($"cell 0x{cell.ID:X8}: objects with the id [{string.Join(", ", objs)}], shadows [{string.Join(", ", shadows)}]");
            }
            foreach (var l in lines) CommandHandlerHelper.WriteOutputInfo(session, l);
        }
    }
}

using System.Collections.Generic;
using ConceptGames;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The lines of the debug panel for trying out what can be worn without looking for it.</summary>
    public static partial class CosmeticDebug
    {
        [AutoStaticsCleanup]
        private static int visited = -1;

        public static void Add(List<DebugCommand> list, SandboxGame game)
        {
            list.Add(new DebugCommand("Go to the next thing to wear", () => VisitNext(game)));
            list.Add(new DebugCommand("Own everything to wear", () => OwnAll(game)));
        }

        private static void VisitNext(SandboxGame game)
        {
            List<Transform> places = new List<Transform>();
            foreach (CosmeticPickup pickup in CosmeticPickup.Placed)
            {
                places.Add(pickup.transform);
            }
            foreach (CosmeticObjective objective in CosmeticObjective.Placed)
            {
                places.Add(objective.transform);
            }
            if (places.Count == 0)
            {
                return;
            }
            visited = (visited + 1) % places.Count;
            Transform place = places[visited];
            game.Ape.Teleport(place.position + place.forward * 2f + Vector3.up * 0.5f);
            game.Cam.Yaw = place.eulerAngles.y + 180f;
            game.Cam.Snap();
        }

        private static void OwnAll(SandboxGame game)
        {
            foreach (CosmeticDefinition item in game.Cosmetics.Catalog.Items)
            {
                game.Cosmetics.Earn(item, false);
            }
        }
    }
}

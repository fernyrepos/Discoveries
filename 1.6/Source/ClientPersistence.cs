using UnityEngine;
using Verse;
namespace Discoveries
{
    public static class ClientPersistence
    {
        private const float MinSecondsBetweenWrites = 2f;
        private static bool dirty;
        private static float lastWriteTime = -100f;
        public static void MarkDirty()
        {
            if (DiscoveriesMod.settings != null && DiscoveriesMod.settings.saveToClient)
            {
                dirty = true;
            }
        }
        public static void Flush()
        {
            if (!dirty) return;
            dirty = false;
            if (DiscoveriesMod.settings == null || !DiscoveriesMod.settings.saveToClient) return;
            lastWriteTime = Time.realtimeSinceStartup;
            DiscoveriesMod.settings.Write();
        }
        public static void FlushThrottled()
        {
            if (!dirty) return;
            if (Time.realtimeSinceStartup - lastWriteTime < MinSecondsBetweenWrites) return;
            Flush();
        }
    }

    public class GameComponent_ClientPersistence : GameComponent
    {
        public GameComponent_ClientPersistence(Game game)
        {
        }
        public override void GameComponentUpdate()
        {
            ClientPersistence.FlushThrottled();
        }
    }
}

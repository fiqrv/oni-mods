using System.Collections.Generic;

namespace BlueprintMod
{
    /// <summary>How much of a material a world has, in kg.</summary>
    public struct Supply
    {
        public float Stored;   // dug out: in storage or lying around
        public float InGround; // natural tiles in the uncovered part of the map

        public Supply(float stored, float inGround)
        {
            Stored = stored;
            InGround = inGround;
        }

        public float Total => Stored + InGround;
    }

    /// <summary>Chooses a material when pasting. No game types, so tests can run it on its own.</summary>
    public static class MaterialPick
    {
        /// <summary>
        /// Index of the material to use: the saved one if the world has enough of it, else the most plentiful one
        /// that is already stored in sufficient amount, else the one with the most counting what is still in the ground.
        /// </summary>
        /// <param name="saved">Index of the saved material, or -1 if it isn't valid here.</param>
        public static int Choose(IList<Supply> supplies, int saved, float needed)
        {
            if (supplies.Count == 0)
                return -1;
            if (saved >= 0 && supplies[saved].Stored >= needed)
                return saved;

            int stored = -1;
            for (int i = 0; i < supplies.Count; i++)
                if (supplies[i].Stored >= needed && supplies[i].Stored > 0f
                    && (stored < 0 || supplies[i].Stored > supplies[stored].Stored))
                    stored = i;
            if (stored >= 0)
                return stored;

            if (saved >= 0 && supplies[saved].Total >= needed)
                return saved;
            int best = saved >= 0 ? saved : 0;
            for (int i = 0; i < supplies.Count; i++)
                if (supplies[i].Total > supplies[best].Total)
                    best = i;
            return best;
        }

        /// <summary>Steps through a list in either direction, wrapping around.</summary>
        public static int Wrap(int index, int count) => count <= 0 ? -1 : ((index % count) + count) % count;
    }
}

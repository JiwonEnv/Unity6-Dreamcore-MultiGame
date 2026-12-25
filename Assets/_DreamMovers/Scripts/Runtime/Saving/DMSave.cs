using System;

namespace DreamMovers
{
    /// <summary>
    /// Anything kept in a file by <see cref="DMSafeFile"/>. New fields just get their default. When a field changes its
    /// meaning: raise <see cref="NewestVersion"/> and turn the old one into the new one in <see cref="UpgradeFrom"/>.
    /// </summary>
    [Serializable]
    public abstract class DMSave
    {
        public const int FirstVersion = 1;

        /// <summary>The version of the game's files it was written with.</summary>
        public int version;

        protected DMSave() => version = NewestVersion;

        public virtual int NewestVersion => FirstVersion;

        /// <summary>One step: from this version to the next one.</summary>
        protected virtual void UpgradeFrom(int old)
        {
        }

        /// <summary>Step by step up to what this game writes. False when it is from a newer game, or no save at all.</summary>
        public bool TryUpgrade()
        {
            if (version < FirstVersion || version > NewestVersion)
            {
                return false;
            }
            while (version < NewestVersion)
            {
                UpgradeFrom(version);
                version++;
            }
            return true;
        }
    }
}

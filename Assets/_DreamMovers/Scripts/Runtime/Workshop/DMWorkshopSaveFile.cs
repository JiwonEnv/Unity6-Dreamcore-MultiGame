using System.IO;

namespace DreamMovers
{
    /// <summary>
    /// The workshop's save beside the settings file (so -dmprofile and the tests, which move that one, never touch the
    /// player's progress). How it is read and written: <see cref="DMSafeFile"/>.
    /// </summary>
    public static class DMWorkshopSaveFile
    {
        const string What = "workshop save";

        public static string FilePath => Path.ChangeExtension(DMSettings.FilePath, null) + "_workshop.json";

        public static DMWorkshopSave Load()
        {
            DMWorkshopSave save = DMSafeFile.Load<DMWorkshopSave>(FilePath, What,
                read => read.version > 0 && read.version <= DMWorkshopSave.CurrentVersion ? null : $"version {read.version} is not known here");
            save.version = DMWorkshopSave.CurrentVersion;
            return save;
        }

        public static void Write(DMWorkshopSave save) => DMSafeFile.Write(FilePath, save, What);
    }
}

using System.IO;

namespace DreamMovers
{
    /// <summary>
    /// The workshop's save beside the settings file (so -dmprofile and the tests, which move that one, never touch the
    /// player's progress). How it is read and written: <see cref="DMSafeFile"/>.
    /// </summary>
    public static class DMWorkshopSaveFile
    {
        static readonly string What = DMText.Key("공방 저장");

        public static string FilePath => Path.ChangeExtension(DMSettings.FilePath, null) + "_workshop.json";

        public static DMWorkshopSave Load() => DMSafeFile.Load<DMWorkshopSave>(FilePath, What);

        public static void Write(DMWorkshopSave save) => DMSafeFile.Write(FilePath, save, What);
    }
}

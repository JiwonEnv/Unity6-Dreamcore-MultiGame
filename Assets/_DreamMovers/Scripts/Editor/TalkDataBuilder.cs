namespace DreamMovers.Editor
{
    /// <summary>The first eight things to say (Data/Talk). As with the other data, an asset that exists is never touched.</summary>
    public static class TalkDataBuilder
    {
        public static DMPhraseSet Set() => GameDataBuilder.Get<DMPhraseSet>(GameDataBuilder.Folder + "/Talk/DMPhraseSet_Default.asset", set =>
            set.phrases.AddRange(new[] { "도와줘!", "이쪽이야", "같이 들자", "기다려", "고마워!", "나가자", "조용히", "도망쳐!" }));
    }
}

namespace DreamMovers
{
    /// <summary>One packed piece of something a player said.</summary>
    public readonly struct DMVoicePiece
    {
        public readonly byte[] Packed;
        public readonly byte MicVolume;
        /// <summary>Seconds after the first piece.</summary>
        public readonly float At;

        public DMVoicePiece(byte[] packed, byte micVolume, float at)
        {
            Packed = packed;
            MicVolume = micVolume;
            At = at;
        }
    }
}

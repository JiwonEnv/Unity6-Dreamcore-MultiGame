using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One task's progress as every player sees it (synced in <see cref="DMGameState.Objectives"/>).</summary>
    public struct DMObjectiveProgress : INetworkSerializable, IEquatable<DMObjectiveProgress>
    {
        public DMObjectiveKind Kind;
        public int Current;
        /// <summary>0 = no target yet (the map is still being prepared): not complete.</summary>
        public int Target;

        public bool IsComplete => Target > 0 && Current >= Target;

        /// <summary>The HUD line for this task.</summary>
        public string Label => Kind switch
        {
            DMObjectiveKind.Clean => $"지운 얼룩 {Current} / {Target}",
            DMObjectiveKind.Carry => $"모은 금액 {Current:N0} / 목표 {Target:N0}",
            _ => $"{Kind} {Current:N0} / {Target:N0}"
        };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref Current);
            serializer.SerializeValue(ref Target);
        }

        public bool Equals(DMObjectiveProgress other) => Kind == other.Kind && Current == other.Current && Target == other.Target;

        public override bool Equals(object obj) => obj is DMObjectiveProgress other && Equals(other);

        public override int GetHashCode() => HashCode.Combine((int)Kind, Current, Target);
    }
}

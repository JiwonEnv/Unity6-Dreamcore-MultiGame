using System;
using Unity.Collections;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One task's progress as every player sees it (synced in <see cref="DMGameState.Objectives"/>).</summary>
    public struct DMObjectiveProgress : INetworkSerializable, IEquatable<DMObjectiveProgress>
    {
        public DMObjectiveKind Kind;
        /// <summary>The antique to carry; empty for the other kinds.</summary>
        public FixedString64Bytes Name;
        public int Current;
        /// <summary>0 = no target yet (the map is still being prepared): not complete.</summary>
        public int Target;

        public bool IsComplete => Target > 0 && Current >= Target;

        /// <summary>The HUD line for this task.</summary>
        public string Label => Kind switch
        {
            DMObjectiveKind.Clean => $"얼룩 지우기 {Current} / {Target}",
            DMObjectiveKind.Defeat => $"몬스터 퇴치 {Current} / {Target}",
            DMObjectiveKind.Purify => $"겁먹은 물건 정화 {Current} / {Target}",
            DMObjectiveKind.Carry => $"{Name} {Current} / {Target}",
            _ => $"{Kind} {Current:N0} / {Target:N0}"
        };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref Current);
            serializer.SerializeValue(ref Target);
        }

        public bool Equals(DMObjectiveProgress other) => Kind == other.Kind && Name.Equals(other.Name) && Current == other.Current && Target == other.Target;

        public override bool Equals(object obj) => obj is DMObjectiveProgress other && Equals(other);

        public override int GetHashCode() => HashCode.Combine((int)Kind, Name, Current, Target);
    }
}

using System.Linq;
using NUnit.Framework;

namespace DreamMovers.Tests
{
    /// <summary>Playing with friends, the parts that need no second player: the voice buffer, saved volumes, who may come back.</summary>
    public class DMFriendsTests
    {
        static float[] Piece(float value, int count = 100) => Enumerable.Repeat(value, count).ToArray();

        static float[] Read(DMVoiceJitterBuffer buffer)
        {
            var output = new float[100];
            buffer.Read(output, 0, 100);
            return output;
        }

        [Test]
        public void VoiceBufferEvensOutTheNetwork()
        {
            var buffer = new DMVoiceJitterBuffer(200, 600);
            buffer.Push(1, Piece(0.5f), 100);
            Assert.IsTrue(Read(buffer).All(s => s == 0f), "waits until enough is stored");
            buffer.Push(2, Piece(0.6f), 100);
            Assert.IsTrue(Read(buffer).All(s => s == 0.5f), "then plays in order");
            Assert.IsFalse(buffer.Push(2, Piece(1f), 100), "repeated piece dropped");
            Assert.IsFalse(buffer.Push(1, Piece(1f), 100), "late piece dropped");
            buffer.Push(4, Piece(0.7f), 100);
            Assert.IsTrue(Read(buffer).All(s => s == 0.6f));
            Assert.IsTrue(Read(buffer).All(s => s == 0f), "the lost piece is silence of the same length");
            Assert.IsTrue(Read(buffer).All(s => s == 0.7f));
            for (ushort i = 5; i < 30; i++)
            {
                buffer.Push(i, Piece(i), 100);
            }
            Assert.LessOrEqual(buffer.Stored, 600, "a backlog is cut");
        }

        [Test]
        public void VoiceBufferSurvivesTheNumberWrap()
        {
            var buffer = new DMVoiceJitterBuffer(100, 600);
            Assert.IsTrue(buffer.Push(65535, Piece(0.1f), 100));
            Assert.IsTrue(buffer.Push(0, Piece(0.2f), 100));
            Assert.IsFalse(buffer.Push(65535, Piece(1f), 100));
        }

        [Test]
        public void EachFriendHasTheirOwnVolume()
        {
            var settings = new DMSettings();
            Assert.AreEqual(1f, settings.VolumeOf("77"), "as sent until changed");
            settings.PersonFor("77").volume = 0.4f;
            Assert.AreEqual(0.4f, settings.VolumeOf("77"));
            Assert.AreEqual(1f, settings.VolumeOf("78"), "others stay");
            settings.PersonFor("77").muted = true;
            Assert.AreEqual(0f, settings.VolumeOf("77"));
            Assert.AreEqual(0.4f, settings.SavedVolumeOf("77"), "kept for when they are unmuted");
            settings.ResetOptions();
            Assert.IsTrue(settings.IsMuted("77"), "resetting the options forgets nobody");
        }

        [Test]
        public void RoomRemembersWhoDroppedOut()
        {
            var memory = new DMRoomMemory();
            string friend = DMRoomMemory.KeyFor(77, "토끼");
            Assert.AreEqual(friend, DMRoomMemory.KeyFor(77, "다른 이름"), "the account counts, not the nickname");
            memory.Remember(friend, new DMPlayerEntry { Character = 3, Outfit = 2, Ready = true }, true);
            Assert.IsTrue(memory.MustWait(friend), "not back into the same dream");
            memory.RoundEnded();
            Assert.IsFalse(memory.MustWait(friend), "but into the next");
            Assert.IsTrue(memory.TryRecall(friend, out DMPlayerEntry entry));
            Assert.AreEqual(3, entry.Character);
            Assert.AreEqual(2, entry.Outfit);
            Assert.IsFalse(memory.TryRecall(friend, out _), "once");

            memory.Remember(friend, new DMPlayerEntry { Character = 1 }, false);
            Assert.IsFalse(memory.TryRecall(friend, out _), "had not chosen yet");
            memory.Kick(friend);
            Assert.IsTrue(memory.IsKicked(friend));
            memory.Clear();
            Assert.IsFalse(memory.IsKicked(friend), "a new room starts fresh");
        }

        [Test]
        public void JoinRequestCarriesTheSteamAccount()
        {
            Assert.AreEqual(76561190000000001ul, DMSession.ReadPayload(DMSession.Payload("0.1", "곰", 76561190000000001ul)).SteamId);
            Assert.AreEqual(0ul, DMSession.ReadPayload(DMSession.Payload("0.1", "곰")).SteamId);
        }
    }
}

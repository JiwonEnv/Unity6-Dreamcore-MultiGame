using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The picture for a kind of task, the same on the quest board, while loading and in the dream. Which picture: the class
    /// "dm-task-icon--" and the kind's name in small letters (UI_Common.uss). A new kind only needs a line there.
    /// </summary>
    public class DMTaskIcon : VisualElement
    {
        DMObjectiveKind? kind;

        public DMTaskIcon()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("dm-task-icon");
        }

        public DMTaskIcon(DMObjectiveKind kind) : this() => Set(kind);

        public void Set(DMObjectiveKind now)
        {
            if (kind == now)
            {
                return;
            }
            if (kind.HasValue)
            {
                RemoveFromClassList(ClassOf(kind.Value));
            }
            kind = now;
            AddToClassList(ClassOf(now));
        }

        static string ClassOf(DMObjectiveKind kind) => "dm-task-icon--" + kind.ToString().ToLowerInvariant();
    }
}

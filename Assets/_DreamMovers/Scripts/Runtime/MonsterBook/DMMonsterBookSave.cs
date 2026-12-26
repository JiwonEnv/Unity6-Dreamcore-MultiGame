using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>One player's monster notebook as it lies in the file.</summary>
    [Serializable]
    public class DMMonsterBookSave : DMSave
    {
        public List<DMMonsterRecord> records = new List<DMMonsterRecord>();
    }
}

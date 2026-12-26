using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A cosmetic lying in a dream, wrapped so nobody knows what it is. It fits in a pocket and does not break. On the music
    /// box, or carried by someone when the dream is won, everyone in the room gets it for their collection.
    /// </summary>
    public class DMCosmeticPickup : DMValuable
    {
        static readonly Color Paper = new Color(0.98f, 0.62f, 0.72f);
        static readonly Color Ribbon = new Color(1f, 0.93f, 0.6f);

        /// <summary>Server only: the others learn what it is when it is unwrapped.</summary>
        DMCosmetic cosmetic;

        public override string DisplayName => DMText.Key("수상한 꾸러미");
        public override bool CanExtract => !IsExtracted;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;

        protected override void Awake()
        {
            shape = DMShape.Cube;
            size = Vector3.one * 0.24f;
            massKg = 0.4f;
            tint = Paper;
            roughness = 0.9f;
            base.Awake();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            // On the paper cube, so in parts of its size.
            DMShapes.AddPart(ShapeRoot, "RibbonAcross", DMShape.Cube, Vector3.zero, new Vector3(1.03f, 1.03f, 0.2f), Ribbon);
            DMShapes.AddPart(ShapeRoot, "RibbonAlong", DMShape.Cube, Vector3.zero, new Vector3(0.2f, 1.03f, 1.03f), Ribbon);
            DMShapes.AddPart(ShapeRoot, "BowLeft", DMShape.Sphere, new Vector3(-0.2f, 0.6f, 0f), new Vector3(0.42f, 0.24f, 0.24f), Ribbon, euler: new Vector3(0f, 0f, -20f));
            DMShapes.AddPart(ShapeRoot, "BowRight", DMShape.Sphere, new Vector3(0.2f, 0.6f, 0f), new Vector3(0.42f, 0.24f, 0.24f), Ribbon, euler: new Vector3(0f, 0f, 20f));
        }

        /// <summary>Server, before Spawn.</summary>
        public void Wrap(DMCosmetic inside) => cosmetic = inside;

        /// <summary>Server: it lies on the music box. It is no antique, so nothing is banked.</summary>
        public override void Extract()
        {
            if (IsServer && !IsExtracted)
            {
                ServerUnwrap();
                NetworkObject.Despawn(true);
            }
        }

        /// <summary>Server: into everyone's collection. It stays where it is: the dream is over, or it is taken away right after.</summary>
        public void ServerUnwrap()
        {
            if (IsExtracted)
            {
                return;
            }
            MarkExtracted();
            if (DMCosmeticExchange.Instance != null)
            {
                DMCosmeticExchange.Instance.ServerGive(cosmetic, DMCosmeticWay.Dream);
            }
        }
    }
}

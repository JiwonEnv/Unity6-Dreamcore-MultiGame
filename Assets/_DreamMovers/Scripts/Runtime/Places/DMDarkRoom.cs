using ProcLevelGen;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Roofs over a room and hangs candles on its walls. Every machine builds its own. The roof is solid, so the butler's
    /// eyes find a doll there as hard to see as the player's do (<see cref="DMBrightness"/>). Placeholder shapes.
    /// Numbers: <see cref="DMDarkRoomSettings"/>.
    /// </summary>
    public class DMDarkRoom : MonoBehaviour
    {
        const float RoofThickness = 0.2f;

        static readonly Color Wax = new Color(0.95f, 0.9f, 0.78f);

        /// <summary>The one in this dream, or null.</summary>
        public static DMDarkRoom Current { get; private set; }

        /// <summary>How many candles found a wall.</summary>
        public int Candles { get; private set; }

        /// <summary>Once this machine's map stands. Nothing without settings or that room.</summary>
        public static void PutIn(PLGGenerator map, DMDarkRoomSettings settings)
        {
            if (Current != null)
            {
                Destroy(Current.gameObject);
                Current = null;
            }
            if (settings == null || !DMPlaces.TryFindRoom(map, settings.room, out Pose room, out Vector3 size))
            {
                return;
            }
            // Beside the map, not in it: the monsters' navmesh reads everything under the generator.
            var made = new GameObject("DarkRoom");
            SceneManager.MoveGameObjectToScene(made, map.gameObject.scene);
            made.transform.SetPositionAndRotation(room.position, room.rotation);
            Current = made.AddComponent<DMDarkRoom>();
            Current.Build(settings, size);
        }

        void Build(DMDarkRoomSettings settings, Vector3 size)
        {
            Vector3 above = Vector3.up * (settings.roofHeight + RoofThickness * 0.5f);
            // A little over the walls: no line of sun along the edge.
            var over = new Vector3(size.x + 0.3f, RoofThickness, size.z + 0.3f);
            MeshRenderer roof = DMShapes.AddPart(transform, "Roof", DMShape.Cube, above, over, settings.roofColor);
            roof.gameObject.AddComponent<BoxCollider>();
            foreach (Pose spot in DMWallSpots.Find(new Pose(transform.position, transform.rotation), size, settings.candlesPerWall, settings.candleHeight))
            {
                Hang(settings, spot);
            }
        }

        void Hang(DMDarkRoomSettings settings, Pose spot)
        {
            var candle = new GameObject("Candle").transform;
            candle.SetParent(transform, false);
            candle.SetPositionAndRotation(spot.position + spot.rotation * Vector3.forward * 0.12f, spot.rotation);
            DMShapes.AddPart(candle, "Holder", DMShape.Cube, new Vector3(0f, -0.12f, -0.04f), new Vector3(0.14f, 0.04f, 0.16f), new Color(0.4f, 0.32f, 0.2f), 0.4f, 0.7f);
            DMShapes.AddPart(candle, "Wax", DMShape.Cylinder, Vector3.zero, new Vector3(0.06f, 0.2f, 0.06f), Wax);
            MeshRenderer flame = DMShapes.AddPart(candle, "Flame", DMShape.Sphere, Vector3.up * 0.16f, new Vector3(0.07f, 0.13f, 0.07f), settings.light);
            flame.sharedMaterial = DMShapes.GlowingMaterial;
            flame.shadowCastingMode = ShadowCastingMode.Off;
            // Into the room and down, so that it does not shine through the wall into the next one.
            var shine = new GameObject("Light").AddComponent<Light>();
            shine.transform.SetParent(candle, false);
            shine.transform.localPosition = new Vector3(0f, 0.2f, 0.1f);
            shine.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            shine.type = LightType.Spot;
            shine.spotAngle = 165f;
            shine.innerSpotAngle = 80f;
            shine.color = settings.light;
            shine.intensity = settings.intensity;
            shine.range = settings.range;
            Candles++;
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}

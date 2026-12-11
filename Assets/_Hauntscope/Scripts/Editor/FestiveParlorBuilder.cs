using System.Collections.Generic;
using Hauntscope.VirtualRoom;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hauntscope.Editor
{
    // Builds «The festive parlor» of Holiday Nights (GDD 5.45): the winter living room of an old villa standing where the
    // studio stands. The tree is the main accent (north-west), the fireplace faces it from the east wall with the rocking
    // chair beside it, the frosted window looks out on a snowman under the moon. Phones get baked light: one realtime
    // light (the fire), everything else is lightmaps, emission and a light post stack (Docs/PERFORMANCE).
    public static class FestiveParlorBuilder
    {
        internal const string PrefabPath = HolidayAssetBuilder.PropFolder + "/FestiveParlor.prefab";
        private const string VolumePath = HolidayAssetBuilder.PropFolder + "/FestiveParlorVolume.asset";
        private const string Tex = HolidayAssetBuilder.ModelFolder + "/Textures/";
        private const string KenneyFolder = "Assets/_Hauntscope/Art/Models/VirtualRoom/KenneyFurnitureKit/";
        private const float KenneyScale = 1f;

        private const float HalfWidth = 3.6f;
        private const float HalfDepth = 3.2f;
        private const float Height = 2.9f;
        private const float Wall = 0.2f;
        private const float WainscotHeight = 1.0f;
        private const float WindowX = 0.6f;
        private const float WindowWidth = 1.37f;
        private const float WindowSill = 0.7f;
        private const float WindowHeight = 1.75f;
        private const float DoorX = -2.2f;

        private static readonly Vector3 TreePosition = new Vector3(-2.35f, 0f, 1.95f);
        private static readonly Vector3 FireplacePosition = new Vector3(HalfWidth - 0.43f, 0f, 0.45f);
        private static readonly Vector3 CameraStart = new Vector3(0.5f, 1.55f, -2.5f);

        private static readonly Color Warm = new Color(1f, 0.72f, 0.42f);
        private static readonly Color Fire = new Color(1f, 0.52f, 0.22f);
        private static readonly Color Moon = new Color(0.55f, 0.7f, 1f);

        private static readonly Dictionary<string, Color> KenneyColors = new Dictionary<string, Color>
        {
            { "wood", new Color(0.42f, 0.25f, 0.13f) }, { "woodDark", new Color(0.24f, 0.13f, 0.07f) },
            { "carpet", new Color(0.45f, 0.08f, 0.09f) }, { "carpetDarker", new Color(0.3f, 0.05f, 0.06f) },
            { "carpetWhite", new Color(0.75f, 0.7f, 0.62f) }, { "metal", new Color(0.55f, 0.5f, 0.42f) },
            { "metalLight", new Color(0.7f, 0.66f, 0.58f) }, { "metalMedium", new Color(0.4f, 0.37f, 0.33f) },
            { "metalDark", new Color(0.18f, 0.17f, 0.16f) }, { "glass", new Color(0.4f, 0.5f, 0.55f) },
            { "plant", new Color(0.12f, 0.28f, 0.12f) }, { "lamp", new Color(1f, 0.85f, 0.6f) }, { "_defaultMat", new Color(0.6f, 0.55f, 0.48f) }
        };

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        [MenuItem("Hauntscope/Build Festive Parlor")]
        public static void Build()
        {
            Cache.Clear();
            var root = new GameObject("FestiveParlor");
            var shell = Group(root.transform, "Shell");
            var floor = BuildShell(shell);
            BuildOutside(Group(root.transform, "Outside"));
            var props = Group(root.transform, "Props");
            BuildProps(props);
            var lights = Group(root.transform, "Lights");
            BuildLights(lights, props);
            BuildDecor(Group(root.transform, "Decor"), props);
            BuildHideSpots(Group(root.transform, "HideSpots"));
            BuildProbes(root.transform);
            BuildVolume(root.transform);
            var start = new GameObject("CameraStart").transform;
            start.SetParent(root.transform, false);
            start.SetPositionAndRotation(CameraStart, Quaternion.Euler(7f, -20f, 0f));
            floor.name = "FloorCollider";

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Hauntscope: built the festive parlor.");
        }

        // ---- shell ----

        private static Collider BuildShell(Transform parent)
        {
            var floorMat = Lit("parlor_floor", new Color(1f, 0.82f, 0.66f), Tex + "room_floor_albedo.png", 0.3f, new Vector2(2.4f, 2.1f));
            var paper = Lit("parlor_wallpaper", Color.white, Tex + "room_wallpaper_albedo.png", 0.12f, new Vector2(5f, 1.4f));
            var panel = Lit("parlor_wainscot", Color.white, Tex + "room_wainscot_albedo.png", 0.3f, new Vector2(7f, 1f));
            var plaster = Lit("parlor_plaster", new Color(0.34f, 0.29f, 0.26f), Tex + "room_plaster_albedo.png", 0.05f, new Vector2(3f, 3f));
            var beam = Lit("parlor_beam", new Color(0.55f, 0.5f, 0.45f), Tex + "room_wainscot_albedo.png", 0.2f, Vector2.one);
            var trim = Lit("parlor_trim", new Color(0.2f, 0.11f, 0.06f), null, 0.35f, Vector2.one);

            var floor = Slab(parent, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(HalfWidth * 2f, 0.2f, HalfDepth * 2f), floorMat, true);
            Slab(parent, "Ceiling", new Vector3(0f, Height + 0.1f, 0f), new Vector3(HalfWidth * 2f, 0.2f, HalfDepth * 2f), plaster, false);
            for (var x = -2.7f; x <= 2.8f; x += 1.8f)
                Slab(parent, "Beam", new Vector3(x, Height - 0.09f, 0f), new Vector3(0.22f, 0.18f, HalfDepth * 2f), beam, false);

            // West, east and south walls: wallpaper above a panelled wainscot, a dark rail between, a skirting board.
            WallRun(parent, "West", new Vector3(-HalfWidth, 0f, 0f), Vector3.forward, HalfDepth * 2f, paper, panel, trim);
            WallRun(parent, "East", new Vector3(HalfWidth, 0f, 0f), Vector3.back, HalfDepth * 2f, paper, panel, trim);
            WallRun(parent, "South", new Vector3(0f, 0f, -HalfDepth), Vector3.left, HalfWidth * 2f, paper, panel, trim);

            // North wall with the window hole.
            var left = WindowX - WindowWidth * 0.5f;
            var right = WindowX + WindowWidth * 0.5f;
            var top = WindowSill + WindowHeight;
            NorthPiece(parent, -HalfWidth, left, 0f, Height, paper, panel, trim);
            NorthPiece(parent, right, HalfWidth, 0f, Height, paper, panel, trim);
            NorthPiece(parent, left, right, 0f, WindowSill, paper, panel, trim);
            NorthPiece(parent, left, right, top, Height, paper, panel, trim);

            // The door with its wreath on the south wall.
            var door = Lit("parlor_door", new Color(0.8f, 0.7f, 0.62f), Tex + "room_wainscot_albedo.png", 0.3f, new Vector2(1f, 2f));
            Slab(parent, "Door", new Vector3(DoorX, 1.05f, -HalfDepth + 0.04f), new Vector3(1.0f, 2.1f, 0.06f), door, false);
            Slab(parent, "DoorFrame", new Vector3(DoorX, 2.15f, -HalfDepth + 0.05f), new Vector3(1.2f, 0.1f, 0.08f), trim, false);
            Slab(parent, "DoorFrameL", new Vector3(DoorX - 0.55f, 1.05f, -HalfDepth + 0.05f), new Vector3(0.1f, 2.1f, 0.08f), trim, false);
            Slab(parent, "DoorFrameR", new Vector3(DoorX + 0.55f, 1.05f, -HalfDepth + 0.05f), new Vector3(0.1f, 2.1f, 0.08f), trim, false);
            var knob = Lit("parlor_brass", new Color(0.8f, 0.58f, 0.25f), null, 0.7f, Vector2.one, 0.9f);
            Primitive(parent, PrimitiveType.Sphere, "Knob", new Vector3(DoorX + 0.36f, 1.0f, -HalfDepth + 0.09f), Vector3.one * 0.06f, knob, true);

            // The rug under the middle of the room.
            var rug = Lit("parlor_rug", Color.white, Tex + "room_rug_albedo.png", 0.02f, Vector2.one);
            var rugGo = Primitive(parent, PrimitiveType.Quad, "Rug", new Vector3(-0.35f, 0.006f, 0.35f), new Vector3(3.4f, 2.35f, 1f), rug, true);
            rugGo.transform.rotation = Quaternion.Euler(90f, 3f, 0f);
            return floor.GetComponent<Collider>();
        }

        private static void WallRun(Transform parent, string name, Vector3 center, Vector3 along, float length, Material paper, Material panel, Material trim)
        {
            var inward = Vector3.Cross(Vector3.up, along).normalized;
            var size = Abs(along * length) + Abs(inward * Wall);
            // Shifted outward so the inner face sits on the room edge.
            var wallCenter = center - inward * Wall * 0.5f;
            Slab(parent, name + "Paper", wallCenter + Vector3.up * (WainscotHeight + (Height - WainscotHeight) * 0.5f),
                size + Vector3.up * (Height - WainscotHeight), paper, true);
            Slab(parent, name + "Panel", wallCenter + Vector3.up * (WainscotHeight * 0.5f), size + Vector3.up * WainscotHeight, panel, true);
            Slab(parent, name + "Rail", center + inward * 0.02f + Vector3.up * WainscotHeight, Abs(along * length) + Abs(inward * 0.05f) + Vector3.up * 0.06f, trim, false);
            Slab(parent, name + "Skirting", center + inward * 0.015f + Vector3.up * 0.07f, Abs(along * length) + Abs(inward * 0.04f) + Vector3.up * 0.14f, trim, false);
            Slab(parent, name + "Cornice", center + inward * 0.04f + Vector3.up * (Height - 0.06f), Abs(along * length) + Abs(inward * 0.09f) + Vector3.up * 0.12f, trim, false);
        }

        private static void NorthPiece(Transform parent, float x0, float x1, float y0, float y1, Material paper, Material panel, Material trim)
        {
            var width = x1 - x0;
            var cx = (x0 + x1) * 0.5f;
            var z = HalfDepth + Wall * 0.5f;
            var paperBottom = Mathf.Max(y0, WainscotHeight);
            if (y1 > paperBottom)
                Slab(parent, "NorthPaper", new Vector3(cx, (paperBottom + y1) * 0.5f, z), new Vector3(width, y1 - paperBottom, Wall), paper, true);
            var panelTop = Mathf.Min(y1, WainscotHeight);
            if (panelTop > y0)
                Slab(parent, "NorthPanel", new Vector3(cx, (y0 + panelTop) * 0.5f, z), new Vector3(width, panelTop - y0, Wall), panel, true);
            if (y0 <= 0f)
            {
                Slab(parent, "NorthSkirting", new Vector3(cx, 0.07f, HalfDepth - 0.015f), new Vector3(width, 0.14f, 0.04f), trim, false);
                if (y1 >= WainscotHeight)
                    Slab(parent, "NorthRail", new Vector3(cx, WainscotHeight, HalfDepth - 0.02f), new Vector3(width, 0.06f, 0.05f), trim, false);
            }

            if (y1 >= Height)
                Slab(parent, "NorthCornice", new Vector3(cx, Height - 0.06f, HalfDepth - 0.04f), new Vector3(width, 0.12f, 0.09f), trim, false);
        }

        // ---- outside the window ----

        private static void BuildOutside(Transform parent)
        {
            var sky = Unlit("parlor_sky", Tex + "room_night_sky.png");
            var backdrop = Primitive(parent, PrimitiveType.Quad, "Sky", new Vector3(WindowX + 0.4f, 2.6f, 11f), new Vector3(22f, 11f, 1f), sky, false);
            backdrop.transform.rotation = Quaternion.identity;
            var snow = Lit("parlor_snow", Color.white, Tex + "room_snow_albedo.png", 0.25f, new Vector2(4f, 4f));
            var ground = Primitive(parent, PrimitiveType.Quad, "Snow", new Vector3(WindowX, 0f, 7.3f), new Vector3(24f, 8f, 1f), snow, true);
            ground.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            // Far from the camera and only seen through glass: a coarse lightmap is plenty.
            var lightmap = new SerializedObject(ground.GetComponent<Renderer>());
            lightmap.FindProperty("m_ScaleInLightmap").floatValue = 0.08f;
            lightmap.ApplyModifiedPropertiesWithoutUndo();
            Place(parent, "snowman", new Vector3(WindowX + 0.25f, 0f, 7.4f), 192f, true);
            Place(parent, "lantern", new Vector3(WindowX - 1.1f, 0f, 5.2f), 0f, true).transform.localScale = Vector3.one * 1.8f;
            BuildSnowfall(parent);
        }

        private static void BuildSnowfall(Transform parent)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(WindowX, 4.2f, 6.2f);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new Color(0.9f, 0.95f, 1f, 0.9f);
            main.maxParticles = 260;
            main.gravityModifier = 0.045f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 26f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8f, 0.1f, 5.2f);
            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.35f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Particle("parlor_snowflake", Tex + "room_soft_dot.png");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ---- furniture ----

        private static void BuildProps(Transform parent)
        {
            var tree = Place(parent, "tree", TreePosition, 152f, true);
            tree.name = "Tree";
            // Gifts and the chair move when a ghost plays with them: lightmapped, but never static-batched.
            Movable(Place(parent, "gifts", TreePosition + new Vector3(0.62f, 0f, -0.55f), 200f, false)).name = "Gifts";
            Movable(Place(parent, "gifts", TreePosition + new Vector3(-0.35f, 0f, -0.75f), 125f, false)).name = "GiftsBack";
            Movable(Place(parent, "ghost_gift_box", TreePosition + new Vector3(0.1f, 0f, -0.95f), 165f, false)).name = "GhostGift";
            Place(parent, "sled", new Vector3(-3.2f, 0f, -0.55f), 72f, true).name = "Sled";
            var fireplace = Place(parent, "fireplace", FireplacePosition, -90f, true);
            fireplace.name = "Fireplace";
            Place(parent, "candles", new Vector3(FireplacePosition.x - 0.12f, 1.22f, FireplacePosition.z - 0.58f), -90f, true).name = "CandlesLeft";
            Place(parent, "candles", new Vector3(FireplacePosition.x - 0.12f, 1.22f, FireplacePosition.z + 0.6f), -90f, true).name = "CandlesRight";
            Movable(Place(parent, "rocking_chair", new Vector3(2.15f, 0f, -0.95f), 38f, false)).name = "RockingChair";
            var window = Place(parent, "frost_window", new Vector3(WindowX, WindowSill - 0.02f, HalfDepth + 0.02f), 180f, false);
            window.name = "FrostWindow";
            SetStatic(window, StaticEditorFlags.BatchingStatic);
            Place(parent, "lantern", new Vector3(WindowX - 1.05f, 0f, HalfDepth - 0.3f), 20f, true).name = "LanternWindow";
            Place(parent, "lantern", new Vector3(DoorX + 0.95f, 0f, -HalfDepth + 0.3f), -10f, true).name = "LanternDoor";

            Kenney(parent, "bookcaseOpen", new Vector3(-HalfWidth + 0.25f, 0f, -1.75f), -90f);
            Kenney(parent, "sideTable", new Vector3(2.95f, 0f, -1.75f), -90f);
            Place(parent, "lantern", new Vector3(2.95f, 0.53f, -1.75f), 40f, true).name = "LanternTable";
            Kenney(parent, "loungeChair", new Vector3(-1.75f, 0f, -2.55f), 150f);
            Kenney(parent, "pottedPlant", new Vector3(WindowX + 1.3f, 0f, HalfDepth - 0.3f), 0f);
            Kenney(parent, "lampSquareFloor", new Vector3(HalfWidth - 0.35f, 0f, 2.35f), 0f);
            Kenney(parent, "bookcaseClosedDoors", new Vector3(2.75f, 0f, HalfDepth - 0.25f), 0f);
            Painting(parent, "PaintingWest", new Vector3(-HalfWidth + 0.03f, 1.78f, -0.55f), -90f, new Vector2(1.05f, 0.62f), new Vector2(0.62f, 0.62f), new Vector2(0.3f, 0.12f));
            Painting(parent, "PaintingNorth", new Vector3(-1.45f, 1.85f, HalfDepth - 0.03f), 0f, new Vector2(0.62f, 0.8f), new Vector2(0.3f, 0.7f), new Vector2(0.53f, 0.08f));
            Kenney(parent, "books", new Vector3(-HalfWidth + 0.28f, 0.95f, -1.75f), -90f, false);
        }

        private static GameObject Movable(GameObject go)
        {
            SetStatic(go, StaticEditorFlags.ContributeGI);
            return go;
        }

        // A framed winter landscape: the same night as outside, so the room keeps one palette.
        private static void Painting(Transform parent, string name, Vector3 position, float yaw, Vector2 size, Vector2 tiling, Vector2 offset)
        {
            var frame = Lit("parlor_frame", new Color(0.55f, 0.38f, 0.16f), null, 0.6f, Vector2.one, 0.7f);
            // A crop around the moon and the pines, in the frame's own proportions.
            var canvas = Lit("parlor_" + name.ToLowerInvariant(), new Color(1.1f, 1.05f, 1f), Tex + "room_night_sky.png", 0.2f, tiling);
            canvas.SetTextureOffset("_BaseMap", offset);
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Frame";
            back.transform.SetParent(root, false);
            back.transform.localScale = new Vector3(size.x + 0.1f, size.y + 0.1f, 0.04f);
            back.GetComponent<Renderer>().sharedMaterial = frame;
            Object.DestroyImmediate(back.GetComponent<Collider>());
            var picture = GameObject.CreatePrimitive(PrimitiveType.Quad);
            picture.name = "Canvas";
            picture.transform.SetParent(root, false);
            picture.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            picture.transform.localScale = new Vector3(size.x, size.y, 1f);
            picture.GetComponent<Renderer>().sharedMaterial = canvas;
            Object.DestroyImmediate(picture.GetComponent<Collider>());
            SetStatic(root.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        private static GameObject Place(Transform parent, string id, Vector3 position, float yaw, bool isStatic)
        {
            var prefab = HolidayAssetBuilder.Prop(id);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (position.z < HalfDepth)
                AddBoxCollider(go);
            if (isStatic)
                SetStatic(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        private static void Kenney(Transform parent, string model, Vector3 position, float yaw, bool collider = true)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFolder + model + ".fbx");
            if (source == null)
            {
                Debug.LogWarning($"Hauntscope: Kenney model {model} missing");
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            go.name = model;
            go.transform.localScale = Vector3.one * KenneyScale;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // Kenney models import at 0.2 already (their importer); pivots sit at a corner: centre the footprint on the requested spot.
            var bounds = HolidayAssetBuilder.Bounds(go);
            go.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var name = materials[i] != null ? materials[i].name : "_defaultMat";
                    var color = KenneyColors.TryGetValue(name, out var found) ? found : KenneyColors["_defaultMat"];
                    materials[i] = name == "lamp"
                        ? Emissive("kenney_lamp_glow", new Color(1.1f, 0.7f, 0.32f))
                        : Lit("kenney_" + name, color, null, name.StartsWith("metal") ? 0.55f : 0.25f, Vector2.one, name.StartsWith("metal") ? 0.6f : 0f);
                }

                renderer.sharedMaterials = materials;
            }

            if (collider)
                AddBoxCollider(go);
            SetStatic(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        // ---- lights ----

        private static void BuildLights(Transform parent, Transform props)
        {
            // The fire: the one realtime light on phones (Mixed: its bounce is baked, its flicker is live).
            var fire = PointLight(parent, "FireLight", FireplacePosition + new Vector3(-0.62f, 0.38f, 0f), Fire, 1.25f, 5.5f, LightmapBakeType.Mixed);
            var flicker = fire.gameObject.AddComponent<FestiveFlicker>();
            Set(flicker, "_light", fire);
            Set(flicker, "_depth", 0.22f);
            Set(flicker, "_speed", 1.6f);
            var hearth = Primitive(parent, PrimitiveType.Quad, "HearthGlow", FireplacePosition + new Vector3(-0.2f, 0.32f, 0f), new Vector3(0.7f, 0.42f, 1f),
                Additive("parlor_hearth_glow", Tex + "room_soft_dot.png", new Color(1f, 0.45f, 0.12f, 0.8f)), false);
            hearth.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var glowFlicker = hearth.AddComponent<FestiveFlicker>();
            Set(glowFlicker, "_glows", new Object[] { hearth.GetComponent<Renderer>() });
            Set(glowFlicker, "_glowColor", new Color(1f, 0.45f, 0.12f, 0.8f));
            Set(glowFlicker, "_depth", 0.35f);
            Set(glowFlicker, "_speed", 2.1f);
            Set(glowFlicker, "_seed", 3.3f);
            BuildEmbers(parent);

            PointLight(parent, "TreeLight", TreePosition + new Vector3(0.45f, 1.15f, -0.45f), Warm, 2.2f, 4.2f, LightmapBakeType.Baked);
            PointLight(parent, "TreeLightLow", TreePosition + new Vector3(0.5f, 0.35f, -0.6f), new Color(1f, 0.6f, 0.35f), 0.5f, 2.0f, LightmapBakeType.Baked);
            PointLight(parent, "FloorLampLight", new Vector3(HalfWidth - 0.35f, 1.45f, 2.35f), Warm, 1.1f, 3.2f, LightmapBakeType.Baked);
            PointLight(parent, "CandleLeft", new Vector3(FireplacePosition.x - 0.2f, 1.5f, FireplacePosition.z - 0.58f), new Color(1f, 0.6f, 0.28f), 0.7f, 2.2f, LightmapBakeType.Baked);
            PointLight(parent, "CandleRight", new Vector3(FireplacePosition.x - 0.2f, 1.5f, FireplacePosition.z + 0.6f), new Color(1f, 0.6f, 0.28f), 0.7f, 2.2f, LightmapBakeType.Baked);
            foreach (var lantern in new[] { "LanternWindow", "LanternDoor", "LanternTable" })
            {
                var at = props.Find(lantern).position + Vector3.up * 0.25f;
                PointLight(parent, lantern + "Light", at, new Color(1f, 0.66f, 0.32f), 0.8f, 2.4f, LightmapBakeType.Baked);
            }

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(parent, false);
            moon.transform.position = new Vector3(WindowX + 1.6f, 4.3f, 7.5f);
            moon.transform.LookAt(new Vector3(WindowX - 0.4f, 0f, 1.2f));
            moon.type = LightType.Spot;
            moon.color = Moon;
            moon.intensity = 9f;
            moon.range = 14f;
            moon.spotAngle = 32f;
            moon.innerSpotAngle = 18f;
            moon.lightmapBakeType = LightmapBakeType.Baked;
            moon.shadows = LightShadows.Soft;
            moon.shadowRadius = 0.08f;
        }

        private static Light PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range, LightmapBakeType bake)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.lightmapBakeType = bake;
            // Soft baked shadows; the realtime fire casts none on phones.
            light.shadows = bake == LightmapBakeType.Baked ? LightShadows.Soft : LightShadows.None;
            light.shadowRadius = 0.25f;
            return light;
        }

        private static void BuildEmbers(Transform parent)
        {
            var go = new GameObject("Embers");
            go.transform.SetParent(parent, false);
            go.transform.position = FireplacePosition + new Vector3(-0.15f, 0.22f, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f);
            main.startColor = new Color(1f, 0.6f, 0.2f);
            main.maxParticles = 30;
            main.gravityModifier = -0.05f;
            var emission = particles.emission;
            emission.rateOverTime = 9f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.1f, 0.05f, 0.45f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Additive("parlor_ember", Tex + "room_soft_dot.png", new Color(1f, 0.55f, 0.2f, 1f));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- decor: tree bulbs, garlands, wreath ----

        private static void BuildDecor(Transform parent, Transform props)
        {
            var bulbs = new[]
            {
                ("BulbsWarm", new Color(3.2f, 2.2f, 1.1f)), ("BulbsRed", new Color(3.2f, 0.45f, 0.3f)),
                ("BulbsBlue", new Color(0.7f, 1.2f, 3.6f)), ("BulbsGreen", new Color(0.7f, 2.8f, 0.9f))
            };
            var random = new System.Random(1225);
            var treeGroups = new List<Renderer>();
            for (var c = 0; c < bulbs.Length; c++)
            {
                var points = new List<Vector3>();
                for (var i = 0; i < 26; i++)
                {
                    var t = (float)random.NextDouble();
                    var angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    var y = 0.5f + t * 1.45f;
                    var radius = Mathf.Lerp(0.66f, 0.08f, t) * Mathf.Lerp(0.9f, 1.02f, (float)random.NextDouble());
                    points.Add(TreePosition + new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
                }

                var group = Bulbs(parent, "Tree" + bulbs[c].Item1, points, 0.024f, bulbs[c].Item2);
                treeGroups.Add(group);
                var flicker = group.gameObject.AddComponent<FestiveFlicker>();
                Set(flicker, "_glows", new Object[] { group });
                Set(flicker, "_glowColor", bulbs[c].Item2);
                Set(flicker, "_depth", 0.45f);
                Set(flicker, "_speed", 0.7f + c * 0.23f);
                Set(flicker, "_seed", c * 5.1f);
            }

            // Warm string lights sagging along the west and north walls and over the window.
            var garland = new List<Vector3>();
            Sag(garland, new Vector3(-HalfWidth + 0.06f, 2.62f, -2.6f), new Vector3(-HalfWidth + 0.06f, 2.62f, HalfDepth - 0.3f), 0.28f, 28);
            Sag(garland, new Vector3(-HalfWidth + 0.3f, 2.62f, HalfDepth - 0.06f), new Vector3(WindowX - 0.8f, 2.62f, HalfDepth - 0.06f), 0.22f, 16);
            Sag(garland, new Vector3(WindowX - 0.75f, 2.6f, HalfDepth - 0.08f), new Vector3(WindowX + 0.75f, 2.6f, HalfDepth - 0.08f), 0.16f, 12);
            Sag(garland, new Vector3(DoorX - 0.6f, 2.35f, -HalfDepth + 0.08f), new Vector3(DoorX + 0.6f, 2.35f, -HalfDepth + 0.08f), 0.14f, 10);
            var string1 = Bulbs(parent, "WallGarland", garland, 0.02f, new Color(3f, 2.1f, 1.1f));
            var wallFlicker = string1.gameObject.AddComponent<FestiveFlicker>();
            Set(wallFlicker, "_glows", new Object[] { string1 });
            Set(wallFlicker, "_glowColor", new Color(3f, 2.1f, 1.1f));
            Set(wallFlicker, "_depth", 0.2f);
            Set(wallFlicker, "_speed", 0.5f);

            // Fir garland along the mantel and around the door, with red berries.
            var fir = Lit("parlor_fir", new Color(0.05f, 0.2f, 0.09f), null, 0.15f, Vector2.one);
            var berry = Lit("parlor_berry", new Color(0.6f, 0.03f, 0.04f), null, 0.6f, Vector2.one);
            var mantel = new List<Vector3>();
            Sag(mantel, new Vector3(FireplacePosition.x - 0.45f, 1.18f, FireplacePosition.z - 0.82f), new Vector3(FireplacePosition.x - 0.45f, 1.18f, FireplacePosition.z + 0.82f), 0.12f, 22);
            Clumps(parent, "MantelGarland", mantel, fir, berry, 0.05f, random);
            var wreath = new List<Vector3>();
            var wreathCenter = new Vector3(DoorX, 1.62f, -HalfDepth + 0.12f);
            for (var i = 0; i < 26; i++)
            {
                var a = i / 26f * Mathf.PI * 2f;
                wreath.Add(wreathCenter + new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0f));
            }

            Clumps(parent, "Wreath", wreath, fir, berry, 0.07f, random);
            var bow = Lit("parlor_ribbon", new Color(0.62f, 0.04f, 0.06f), null, 0.5f, Vector2.one);
            Primitive(parent, PrimitiveType.Cube, "WreathBowL", wreathCenter + new Vector3(-0.07f, -0.22f, 0.03f), new Vector3(0.12f, 0.07f, 0.02f), bow, true)
                .transform.rotation = Quaternion.Euler(0f, 0f, 25f);
            Primitive(parent, PrimitiveType.Cube, "WreathBowR", wreathCenter + new Vector3(0.07f, -0.22f, 0.03f), new Vector3(0.12f, 0.07f, 0.02f), bow, true)
                .transform.rotation = Quaternion.Euler(0f, 0f, -25f);

            // The haunt anchors ghosts are drawn to (GDD 5.45): the tree (its bulbs shiver), the fireplace (the fire
            // gutters), the gifts (they rattle) and the rocking chair (it rocks by itself).
            Anchor(props.Find("Tree"), "TreeAnchor", new Vector3(0.55f, 1.1f, -0.55f), treeGroups.ConvertAll(r => r.transform).ToArray(), null, 2.5f, 9f);
            Anchor(props.Find("Fireplace"), "HearthAnchor", new Vector3(0f, 0.7f, 0.75f), new Transform[0],
                parent.parent.Find("Lights/FireLight").GetComponent<Light>(), 0f, 6f);
            Anchor(props.Find("Gifts"), "GiftAnchor", new Vector3(0f, 0.5f, 0.3f), new[] { props.Find("Gifts/Body"), props.Find("GhostGift/Body") }, null, 10f, 11f);
            Anchor(props.Find("RockingChair"), "ChairAnchor", new Vector3(0f, 0.9f, 0.4f), new[] { props.Find("RockingChair/Body") }, null, 9f, 2.2f);
        }

        private static void Anchor(Transform target, string name, Vector3 localOffset, Transform[] swinging, Light light, float angle, float frequency)
        {
            var go = new GameObject(name);
            go.transform.SetParent(target, false);
            go.transform.localPosition = localOffset;
            var anchor = go.AddComponent<VirtualHauntAnchor>();
            Set(anchor, "_swinging", swinging);
            Set(anchor, "_light", light);
            Set(anchor, "_swayAngle", angle);
            Set(anchor, "_swayFrequency", frequency);
        }

        private static void Sag(List<Vector3> points, Vector3 from, Vector3 to, float sag, int count)
        {
            for (var i = 0; i <= count; i++)
            {
                var t = i / (float)count;
                points.Add(Vector3.Lerp(from, to, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag));
            }
        }

        private static Renderer Bulbs(Transform parent, string name, List<Vector3> points, float radius, Color emission)
        {
            var sphere = LowSphere();
            var combine = new CombineInstance[points.Count];
            for (var i = 0; i < points.Count; i++)
                combine[i] = new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(points[i], Quaternion.identity, Vector3.one * radius * 2f) };
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(combine, true, true);
            var material = Emissive("parlor_" + name.ToLowerInvariant(), emission);
            return MeshObject(parent, name, mesh, material, false);
        }

        private static void Clumps(Transform parent, string name, List<Vector3> points, Material fir, Material berry, float size, System.Random random)
        {
            var sphere = LowSphere();
            var leaves = new List<CombineInstance>();
            var berries = new List<CombineInstance>();
            foreach (var p in points)
            {
                for (var k = 0; k < 3; k++)
                {
                    var jitter = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * size;
                    var scale = new Vector3(1.6f, 0.9f, 1.2f) * size * (0.8f + (float)random.NextDouble() * 0.5f);
                    leaves.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(p + jitter, Quaternion.Euler(random.Next(360), random.Next(360), 0), scale) });
                }

                if (random.NextDouble() < 0.45)
                    berries.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(p + Vector3.up * size * 0.4f, Quaternion.identity, Vector3.one * size * 0.35f) });
            }

            var leafMesh = new Mesh { name = name + "Leaves", indexFormat = IndexFormat.UInt32 };
            leafMesh.CombineMeshes(leaves.ToArray(), true, true);
            MeshObject(parent, name + "Leaves", leafMesh, fir, true);
            var berryMesh = new Mesh { name = name + "Berries" };
            berryMesh.CombineMeshes(berries.ToArray(), true, true);
            MeshObject(parent, name + "Berries", berryMesh, berry, true);
        }

        // A 10x6 sphere (~70 vertices): bulbs and fir clumps are tiny, the builtin 515-vertex sphere would cost phones dearly.
        private static Mesh LowSphere()
        {
            const int Slices = 10;
            const int Stacks = 6;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (var j = 0; j <= Stacks; j++)
            {
                var v = j / (float)Stacks;
                var phi = v * Mathf.PI;
                for (var i = 0; i <= Slices; i++)
                {
                    var u = i / (float)Slices;
                    var theta = u * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    vertices.Add(n * 0.5f);
                    normals.Add(n);
                    uvs.Add(new Vector2(u, v));
                }
            }

            var triangles = new List<int>();
            for (var j = 0; j < Stacks; j++)
            for (var i = 0; i < Slices; i++)
            {
                var a = j * (Slices + 1) + i;
                var b = a + Slices + 1;
                triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static Renderer MeshObject(Transform parent, string name, Mesh mesh, Material material, bool isStatic)
        {
            if (isStatic)
                Unwrapping.GenerateSecondaryUVSet(mesh);
            var path = $"{HolidayAssetBuilder.PropFolder}/Meshes/{name}.asset";
            HolidayAssetBuilder.EnsureFolder(HolidayAssetBuilder.PropFolder, "Meshes");
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = isStatic ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isStatic)
                SetStatic(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
            return renderer;
        }

        // ---- hide spots, probes, post ----

        private static void BuildHideSpots(Transform parent)
        {
            var spots = new[]
            {
                ("BehindTree", new Vector3(-3.05f, 0f, 2.7f)), ("BesideFireplace", new Vector3(3.2f, 0f, -0.75f)),
                ("BehindChair", new Vector3(2.75f, 0f, -1.35f)), ("ByTheDoor", new Vector3(-2.85f, 0f, -2.7f)),
                ("UnderWindow", new Vector3(1.75f, 0f, 2.8f))
            };
            foreach (var (name, position) in spots)
            {
                var marker = new GameObject(name, typeof(VirtualHideSpot));
                marker.transform.SetParent(parent, false);
                marker.transform.localPosition = position;
            }
        }

        private static void BuildProbes(Transform root)
        {
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(root, false);
            var positions = new List<Vector3>();
            for (var x = -3.2f; x <= 3.3f; x += 1.3f)
            for (var z = -2.8f; z <= 2.9f; z += 1.4f)
            for (var y = 0.3f; y <= 2.5f; y += 1.1f)
                positions.Add(new Vector3(x, y, z));
            probes.probePositions = positions.ToArray();

            var reflection = new GameObject("Reflection").AddComponent<ReflectionProbe>();
            reflection.transform.SetParent(root, false);
            reflection.transform.position = new Vector3(0f, 1.3f, 0f);
            reflection.mode = ReflectionProbeMode.Baked;
            reflection.size = new Vector3(HalfWidth * 2f, Height, HalfDepth * 2f);
            reflection.boxProjection = true;
            reflection.resolution = 128;
            reflection.intensity = 0.8f;
        }

        private static void BuildVolume(Transform root)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }

            foreach (var component in profile.components.ToArray())
                Object.DestroyImmediate(component, true);
            profile.components.Clear();
            // Phones render LDR: a low threshold lets the bulbs, candles and fire still bloom; a soft vignette and a
            // warm white balance give the «cozy winter night» grade without a LUT.
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.72f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.7f));
            bloom.highQualityFiltering.Override(false);
            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.25f);
            color.contrast.Override(14f);
            color.saturation.Override(10f);
            var balance = Add<WhiteBalance>(profile);
            balance.temperature.Override(8f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.04f, 0.03f, 0.06f));
            var lift = Add<LiftGammaGain>(profile);
            lift.lift.Override(new Vector4(0.96f, 0.98f, 1.06f, 0f));
            lift.gain.Override(new Vector4(1.04f, 1.0f, 0.95f, 0f));
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            root.gameObject.AddComponent<Hauntscope.Infrastructure.Rendering.CameraPostSwitch>();
            var go = new GameObject("PostVolume");
            go.transform.SetParent(root, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.sharedProfile = profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        // ---- primitives and materials ----

        private static GameObject Slab(Transform parent, string name, Vector3 center, Vector3 size, Material material, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            SetStatic(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        private static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, bool isStatic)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            if (isStatic)
                SetStatic(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            else
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void AddBoxCollider(GameObject go)
        {
            var bounds = HolidayAssetBuilder.Bounds(go);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(bounds.center);
            var scale = go.transform.lossyScale;
            var local = Quaternion.Inverse(go.transform.rotation) * bounds.size;
            box.size = new Vector3(Mathf.Abs(local.x) / scale.x, Mathf.Abs(local.y) / scale.y, Mathf.Abs(local.z) / scale.z) * 0.85f;
        }

        private static void SetStatic(GameObject go, StaticEditorFlags flags)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }

        private static Material Lit(string name, Color color, string texture, float smoothness, Vector2 tiling, float metallic = 0f)
        {
            var material = Material(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            var map = texture != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texture) : null;
            material.SetTexture("_BaseMap", map);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.DisableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            return Save(material);
        }

        private static Material Emissive(string name, Color emission)
        {
            var material = Material(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", emission.gamma * 0.3f);
            material.SetTexture("_BaseMap", null);
            material.SetFloat("_Smoothness", 0.8f);
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return Save(material);
        }

        private static Material Unlit(string name, string texture)
        {
            var material = Material(name, "Universal Render Pipeline/Unlit");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            material.SetColor("_BaseColor", Color.white);
            return Save(material);
        }

        private static Material Particle(string name, string texture)
        {
            var material = Material(name, "Universal Render Pipeline/Particles/Unlit");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return Save(material);
        }

        private static Material Additive(string name, string texture, Color color)
        {
            var material = Particle(name, texture);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetColor("_BaseColor", color);
            return Save(material);
        }

        private static Material Material(string name, string shader)
        {
            if (Cache.TryGetValue(name, out var cached))
                return cached;

            var path = $"{HolidayAssetBuilder.MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(shader);
            material.enableInstancing = true;
            Cache[name] = material;
            return material;
        }

        private static Material Save(Material material)
        {
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Set(Object target, string property, object value)
        {
            var serialized = new SerializedObject(target);
            var p = serialized.FindProperty(property);
            switch (value)
            {
                case float f:
                    p.floatValue = f;
                    break;
                case Color c:
                    p.colorValue = c;
                    break;
                case Object[] array:
                    p.arraySize = array.Length;
                    for (var i = 0; i < array.Length; i++)
                        p.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                    break;
                case Object o:
                    p.objectReferenceValue = o;
                    break;
                case null:
                    p.objectReferenceValue = null;
                    break;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Vector3 Abs(Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }
    }
}

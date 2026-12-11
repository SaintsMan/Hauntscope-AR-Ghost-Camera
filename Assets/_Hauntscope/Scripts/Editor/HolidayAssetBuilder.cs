using System.Collections.Generic;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Iap;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hauntscope.Editor
{
    // Everything «Holiday Nights» keeps on disk besides its ghosts (GDD 5.45): the festive models (Tripo and Blender,
    // converted by Tools/Blender/xmas_convert.py) with their URP materials and prop prefabs, the four AR lures, the free
    // camera filters and the paid HUD skins, the 31 windows of the advent calendar and the «Holiday bundle» product.
    public static class HolidayAssetBuilder
    {
        internal const string ModelFolder = "Assets/_Hauntscope/Art/Models/Holiday";
        internal const string MaterialFolder = "Assets/_Hauntscope/Art/Materials/Holiday";
        internal const string PropFolder = "Assets/_Hauntscope/Prefabs/Holiday";
        internal const string SpriteFolder = "Assets/_Hauntscope/Art/Sprites/UI/Holiday";
        private const string LureFolder = PropFolder + "/Lures";
        private const string BundlePath = "Assets/_Hauntscope/Data/Iap/Iap_holiday_bundle.asset";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const int TextureSize = 1024;

        // Real heights (meters) the props are scaled to; the models come at whatever size the generator chose.
        private static readonly Dictionary<string, float> Heights = new Dictionary<string, float>
        {
            { "tree", 2.25f }, { "gifts", 0.42f }, { "fireplace", 1.22f }, { "candles", 0.36f }, { "sled", 0.42f },
            { "rocking_chair", 1.1f }, { "snowman", 1.5f }, { "lantern", 0.42f }, { "frost_window", 1.75f }, { "ghost_gift_box", 0.4f }
        };

        // Linear colours as authored in Blender: base, emission, metallic, smoothness, alpha.
        private static readonly Dictionary<string, Surface> Surfaces = new Dictionary<string, Surface>
        {
            { "fireplace_back", new Surface(new Color(0.22f, 0.07f, 0.04f), Color.black, 0f, 0.15f) },
            { "candles_gold", new Surface(new Color(0.81f, 0.46f, 0.04f), Color.black, 0.85f, 0.62f) },
            { "candles_wax", new Surface(new Color(0.87f, 0.77f, 0.59f), new Color(0.05f, 0.03f, 0.01f), 0f, 0.35f) },
            { "candles_cfl", new Surface(new Color(1f, 0.45f, 0.08f), new Color(4f, 1.5f, 0.25f), 0f, 0.5f) },
            { "lantern_metal", new Surface(new Color(0.04f, 0.046f, 0.056f), Color.black, 0.8f, 0.45f) },
            { "lantern_lglass", new Surface(new Color(1f, 0.65f, 0.07f), new Color(3.2f, 1.6f, 0.3f), 0f, 0.8f) },
            { "frost_window_frame", new Surface(new Color(0.62f, 0.6f, 0.55f), Color.black, 0f, 0.3f) },
            { "frost_window_snow", new Surface(new Color(0.9f, 0.94f, 1f), new Color(0.04f, 0.05f, 0.08f), 0f, 0.1f) },
            { "frost_window_frost", new Surface(new Color(0.85f, 0.92f, 1f), new Color(0.12f, 0.16f, 0.24f), 0f, 0.6f, 0.55f) },
            { "frost_window_glass", new Surface(new Color(0.3f, 0.45f, 0.62f), new Color(0.02f, 0.035f, 0.06f), 0f, 0.92f, 0.16f) },
            { "ghost_gift_box_wood", new Surface(new Color(0.26f, 0.1f, 0.03f), Color.black, 0f, 0.25f) },
            { "ghost_gift_box_wood2", new Surface(new Color(0.4f, 0.17f, 0.05f), Color.black, 0f, 0.25f) },
            { "ghost_gift_box_metal", new Surface(new Color(0.04f, 0.046f, 0.056f), Color.black, 0.8f, 0.45f) },
            { "ghost_gift_box_ribbon", new Surface(new Color(0.25f, 0.08f, 0.55f), new Color(0.05f, 0.01f, 0.12f), 0f, 0.55f) },
            { "ghost_gift_box_glow", new Surface(new Color(0.08f, 0.92f, 0.8f), new Color(0.25f, 3f, 2.6f), 0f, 0.6f) }
        };

        private static readonly string[] Sprites =
        {
            "AdventIcon", "FilterFrame", "FilterFrost", "FilterSnow", "FrostCorner", "GarlandStrip", "HolidayBanner", "HolidayEmblem",
            "LureCandle", "LureGift", "LureSled", "LureTree", "SkinFrosty", "SkinGarland", "SnowFlakes", "TrophyHost", "FrostStrip"
        };

        [MenuItem("Hauntscope/Build Holiday")]
        public static void Build()
        {
            EnsureFolder("Assets/_Hauntscope/Art/Materials", "Holiday");
            EnsureFolder("Assets/_Hauntscope/Prefabs", "Holiday");
            EnsureFolder(PropFolder, "Lures");
            ImportSprites();
            ConfigureTextures();
            ConfigureModels();
            BuildProps();
            var lures = BuildLures();
            var bundle = BuildBundle();
            BuildConfig(lures, bundle);
            AssetDatabase.SaveAssets();
            Debug.Log("Hauntscope: built the Holiday Nights assets.");
        }

        internal static Sprite Sprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
        }

        internal static GameObject Prop(string id)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/{id}.prefab");
        }

        // ---- sprites and textures ----

        private static void ImportSprites()
        {
            foreach (var name in Sprites)
            {
                var importer = AssetImporter.GetAtPath($"{SpriteFolder}/{name}.png") as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError($"Hauntscope: missing holiday sprite {name}; run Tools/Art/holiday_sprites.py");
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                // Snow drifts across the viewfinder by scrolling the UV of a tiled texture.
                importer.wrapMode = name == "SnowFlakes" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ModelFolder + "/Textures" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = TextureSize;
                importer.anisoLevel = 2;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = TextureSize;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }

        // ---- models ----

        private static void ConfigureModels()
        {
            foreach (var id in Heights.Keys)
            {
                var path = $"{ModelFolder}/{id}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogError($"Hauntscope: missing holiday model {path}");
                    continue;
                }

                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importBlendShapes = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.isReadable = false;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                // Lightmap UVs: the parlor is baked for phones (Docs/PERFORMANCE: one realtime light).
                importer.generateSecondaryUV = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.SaveAndReimport();

                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Material embedded)
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), BuildMaterial(id, embedded.name));
                }

                importer.SaveAndReimport();
            }
        }

        private static Material BuildMaterial(string model, string source)
        {
            // Tripo models carry one textured material; Blender ones carry named flat ones (Surfaces).
            var textured = source.StartsWith("tripo_material");
            var key = textured ? model : $"{model}_{source}";
            var path = $"{MaterialFolder}/{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(LitShader));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(LitShader);
            if (textured)
            {
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ModelFolder}/Textures/{model}_albedo.png"));
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", model == "tree" ? 0.32f : 0.22f);
                SetEmission(material, Color.black);
                SetOpaque(material);
            }
            else
            {
                var surface = Surfaces.TryGetValue(key, out var found) ? found : new Surface(new Color(0.5f, 0.5f, 0.5f), Color.black, 0f, 0.3f);
                var color = surface.Base.gamma;
                color.a = surface.Alpha;
                material.SetTexture("_BaseMap", null);
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Metallic", surface.Metallic);
                material.SetFloat("_Smoothness", surface.Smoothness);
                SetEmission(material, surface.Emission);
                if (surface.Alpha < 1f)
                    SetTransparent(material);
                else
                    SetOpaque(material);
            }

            material.SetFloat("_SpecularHighlights", 1f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetEmission(Material material, Color linear)
        {
            var on = linear.maxColorComponent > 0f;
            material.SetColor("_EmissionColor", linear);
            if (on)
                material.EnableKeyword("_EMISSION");
            else
                material.DisableKeyword("_EMISSION");
            material.globalIlluminationFlags = on ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        private static void SetOpaque(Material material)
        {
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = -1;
            material.SetOverrideTag("RenderType", "Opaque");
        }

        private static void SetTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
        }

        // A prop prefab: the model scaled to its real height, standing on its origin.
        private static void BuildProps()
        {
            foreach (var pair in Heights)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{pair.Key}.fbx");
                if (model == null)
                    continue;

                var root = new GameObject(pair.Key);
                var body = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                body.name = "Body";
                var bounds = Bounds(body);
                var scale = bounds.size.y > 0.001f ? pair.Value / bounds.size.y : 1f;
                body.transform.localScale = Vector3.one * scale;
                PrefabUtility.SaveAsPrefabAsset(root, $"{PropFolder}/{pair.Key}.prefab");
                Object.DestroyImmediate(root);
            }
        }

        // ---- lures ----

        private static LureView[] BuildLures()
        {
            var specs = new[]
            {
                ("lure_tree", "tree", 0.85f, new Color(1f, 0.78f, 0.45f)),
                ("lure_gift", "ghost_gift_box", 0.36f, new Color(0.3f, 1f, 0.9f)),
                ("lure_candle", "candles", 0.36f, new Color(1f, 0.62f, 0.3f)),
                ("lure_sled", "sled", 0.36f, new Color(1f, 0.75f, 0.5f))
            };
            var burst = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Hauntscope/Prefabs/VFX/PickupBurst.prefab");
            var result = new LureView[specs.Length];
            for (var i = 0; i < specs.Length; i++)
            {
                var (id, model, height, glow) = specs[i];
                var root = new GameObject(id);
                var body = new GameObject("Body").transform;
                body.SetParent(root.transform, false);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{model}.fbx");
                var mesh = (GameObject)PrefabUtility.InstantiatePrefab(source, body);
                mesh.name = "Model";
                var bounds = Bounds(mesh);
                mesh.transform.localScale = Vector3.one * (height / Mathf.Max(0.001f, bounds.size.y));
                foreach (var renderer in mesh.GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                }

                // A small warm light so a lure on a real floor reads as lit, not pasted on. No shadows on phones.
                var light = new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = new Vector3(0f, height * 0.7f, 0f);
                light.type = LightType.Point;
                light.color = glow;
                light.intensity = 0.6f;
                light.range = 1.2f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForceVertex;

                if (burst != null)
                {
                    var sparkles = (GameObject)PrefabUtility.InstantiatePrefab(burst, root.transform);
                    sparkles.name = "Sparkles";
                    sparkles.transform.localPosition = new Vector3(0f, height * 0.6f, 0f);
                    var particles = sparkles.GetComponent<ParticleSystem>();
                    var main = particles.main;
                    main.playOnAwake = false;
                    main.startColor = glow;
                }

                var view = root.AddComponent<LureView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("_body").objectReferenceValue = body;
                serialized.FindProperty("_glow").objectReferenceValue = light;
                serialized.FindProperty("_sparkles").objectReferenceValue = root.GetComponentInChildren<ParticleSystem>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{LureFolder}/{id}.prefab");
                Object.DestroyImmediate(root);
                result[i] = prefab.GetComponent<LureView>();
            }

            return result;
        }

        // ---- the paid bundle ----

        private static HolidayBundleData BuildBundle()
        {
            var bundle = AssetDatabase.LoadAssetAtPath<HolidayBundleData>(BundlePath);
            if (bundle == null)
            {
                bundle = ScriptableObject.CreateInstance<HolidayBundleData>();
                AssetDatabase.CreateAsset(bundle, BundlePath);
            }

            var serialized = new SerializedObject(bundle);
            serialized.FindProperty("_productId").stringValue = IapAssetBuilder.HolidayBundleId;
            serialized.FindProperty("_nameKey").stringValue = "iap.holiday_bundle.name";
            serialized.FindProperty("_descriptionKey").stringValue = "iap.holiday_bundle.description";
            serialized.FindProperty("_icon").objectReferenceValue = Sprite("HolidayEmblem");
            serialized.FindProperty("_accent").colorValue = new Color(1f, 0.82f, 0.4f);
            serialized.FindProperty("_referencePriceUsd").floatValue = 2.99f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bundle);
            return bundle;
        }

        // ---- GameConfig ----

        private static void BuildConfig(LureView[] lures, HolidayBundleData bundle)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(HauntscopeAssetBuilder.GameConfigPath);
            var serialized = new SerializedObject(config);
            SetLures(serialized.FindProperty("_holiday._lures"), lures);
            SetSkins(serialized.FindProperty("_holiday._skins"));
            SetAdvent(serialized.FindProperty("_holiday._advent"));
            serialized.FindProperty("_iap._holidayBundle").objectReferenceValue = bundle;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static void SetLures(SerializedProperty list, LureView[] prefabs)
        {
            var lures = new[]
            {
                ("lure_gift", "holiday.lure.gift", 70, true, "LureGift"),
                ("lure_tree", "holiday.lure.tree", 60, false, "LureTree"),
                ("lure_candle", "holiday.lure.candle", 40, false, "LureCandle"),
                ("lure_sled", "holiday.lure.sled", 50, false, "LureSled")
            };
            list.arraySize = lures.Length;
            for (var i = 0; i < lures.Length; i++)
            {
                var (id, nameKey, price, gift, icon) = lures[i];
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_id").stringValue = id;
                element.FindPropertyRelative("_nameKey").stringValue = nameKey;
                element.FindPropertyRelative("_price").intValue = price;
                element.FindPropertyRelative("_isGift").boolValue = gift;
                element.FindPropertyRelative("_prefab").objectReferenceValue = System.Array.Find(prefabs, p => p != null && p.name == id);
                element.FindPropertyRelative("_icon").objectReferenceValue = Sprite(icon);
            }
        }

        private static void SetSkins(SerializedProperty list)
        {
            var skins = new[]
            {
                ("filter_frost", "holiday.skin.frost", HolidaySkinSlot.Filter, 0, new Color(0.75f, 0.92f, 1f), "FilterFrost", "FrostCorner", HolidayFilterLook.Frost),
                ("filter_snow", "holiday.skin.snow", HolidaySkinSlot.Filter, 0, Color.white, "FilterSnow", "SnowFlakes", HolidayFilterLook.Snow),
                ("filter_frame", "holiday.skin.frame", HolidaySkinSlot.Filter, 0, new Color(1f, 0.82f, 0.4f), "FilterFrame", "GarlandStrip", HolidayFilterLook.Frame),
                ("hud_frosty", "holiday.skin.frosty", HolidaySkinSlot.Hud, 300, new Color(0.62f, 0.88f, 1f), "SkinFrosty", "FrostStrip", HolidayFilterLook.None),
                ("hud_garland", "holiday.skin.garland", HolidaySkinSlot.Hud, 300, new Color(1f, 0.76f, 0.36f), "SkinGarland", "GarlandStrip", HolidayFilterLook.None)
            };
            list.arraySize = skins.Length;
            for (var i = 0; i < skins.Length; i++)
            {
                var (id, nameKey, slot, price, tint, icon, overlay, look) = skins[i];
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_id").stringValue = id;
                element.FindPropertyRelative("_nameKey").stringValue = nameKey;
                element.FindPropertyRelative("_slot").enumValueIndex = (int)slot;
                element.FindPropertyRelative("_price").intValue = price;
                element.FindPropertyRelative("_tint").colorValue = tint;
                element.FindPropertyRelative("_icon").objectReferenceValue = Sprite(icon);
                element.FindPropertyRelative("_overlay").objectReferenceValue = Sprite(overlay);
                element.FindPropertyRelative("_look").enumValueIndex = (int)look;
            }
        }

        // 31 windows, 15.12–14.01: a winter visitor every few days, lures and gear between them, a HUD skin at the
        // midpoint and the biggest window on the New Year.
        private static void SetAdvent(SerializedProperty list)
        {
            var battery = Gear("Gear_spare_battery");
            var amp = Gear("Booster_emf_amp");
            var lens = Gear("Booster_focus_lens");
            var salt = Gear("Booster_salt_line");
            var days = new List<Window>
            {
                Window.Ghost("xmas_snow_wisp", 20), Window.Lure("lure_gift", 1), Window.Ecto(40), Window.Kit(battery),
                Window.Ghost("xmas_candle", 20), Window.Lure("lure_tree", 1), Window.Kit(amp), Window.Ecto(60),
                Window.Ghost("xmas_frost_poltergeist", 25), Window.Lure("lure_candle", 2), Window.Kit(lens), Window.Ecto(60),
                Window.Ghost("xmas_blizzard", 25), Window.Lure("lure_sled", 1), Window.Skin("hud_frosty"), Window.Kit(salt),
                Window.Ecto(80), Window.Lure("lure_gift", 2), Window.Ghost("xmas_snow_wisp", 30), Window.Kit(battery),
                Window.Ecto(80), Window.Lure("lure_tree", 1), Window.Ghost("xmas_candle", 30), Window.Kit(amp),
                Window.Ecto(100), Window.Lure("lure_gift", 2), Window.Ghost("xmas_frost_poltergeist", 30), Window.Kit(lens),
                Window.Ghost("xmas_blizzard", 40), Window.Lure("lure_sled", 2), Window.Ecto(150)
            };
            list.arraySize = days.Count;
            for (var i = 0; i < days.Count; i++)
            {
                var day = days[i];
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_ectoplasm").intValue = day.Ectoplasm;
                element.FindPropertyRelative("_lureId").stringValue = day.LureId;
                element.FindPropertyRelative("_lureCount").intValue = day.LureCount;
                element.FindPropertyRelative("_skinId").stringValue = day.SkinId;
                element.FindPropertyRelative("_ghostId").stringValue = day.GhostId;
                var gear = element.FindPropertyRelative("_gear");
                gear.arraySize = day.Gear != null ? 1 : 0;
                if (day.Gear != null)
                {
                    gear.GetArrayElementAtIndex(0).FindPropertyRelative("_gear").objectReferenceValue = day.Gear;
                    gear.GetArrayElementAtIndex(0).FindPropertyRelative("_count").intValue = 1;
                }
            }
        }

        private static Object Gear(string name)
        {
            var gear = AssetDatabase.LoadAssetAtPath<Object>($"Assets/_Hauntscope/Data/Store/{name}.asset");
            if (gear == null)
                Debug.LogError($"Hauntscope: missing gear {name}");
            return gear;
        }

        // ---- helpers ----

        internal static Bounds Bounds(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(instance.transform.position, Vector3.zero);

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        internal static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }

        private readonly struct Surface
        {
            public Surface(Color baseColor, Color emission, float metallic, float smoothness, float alpha = 1f)
            {
                Base = baseColor;
                Emission = emission;
                Metallic = metallic;
                Smoothness = smoothness;
                Alpha = alpha;
            }

            public Color Base { get; }

            public Color Emission { get; }

            public float Metallic { get; }

            public float Smoothness { get; }

            public float Alpha { get; }
        }

        private sealed class Window
        {
            public int Ectoplasm;
            public string LureId = string.Empty;
            public int LureCount;
            public string SkinId = string.Empty;
            public string GhostId = string.Empty;
            public Object Gear;

            public static Window Ecto(int amount) => new Window { Ectoplasm = amount };

            public static Window Lure(string id, int count) => new Window { LureId = id, LureCount = count };

            public static Window Skin(string id) => new Window { SkinId = id };

            public static Window Ghost(string id, int ectoplasm) => new Window { GhostId = id, Ectoplasm = ectoplasm };

            public static Window Kit(Object gear) => new Window { Gear = gear };
        }
    }
}

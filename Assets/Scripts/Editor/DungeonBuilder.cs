using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DungeonOfDarkness.Editor
{
    public static partial class DungeonBuilder
    {
        private const string Source = "Assets/Tai_Nguyen";
        private const string Art = "Assets/DungeonGame";
        private const string AtlasFolder = Art + "/Sprites";
        private const string AnimFolder = Art + "/Animations";
        private const string Prefabs = Art + "/Prefabs";
        private const string Tiles = Art + "/Tilemaps";
        private const string Environment = Source + "/Environment/DungeonTileset";
        private const string AudioFolder = Source + "/Audio/KenneyRpgSounds/OggAudio";
        private static int wallLayer, playerLayer, enemyLayer;
        private static Material ringMaterial;
        private static ItemPickup gold, key, potion, stone;
        private static PlayerController player;
        private static EnemyAI slime, orc, general;
        private static Sprite crest;
        private static Sprite[] doorFrames, chestFrames, spikes, torches;
        private static Tile[] groundTiles, wallTiles;
        private static Tile floorOrnament;

        [MenuItem("Dungeon of Darkness/Build Game Scenes")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before rebuilding the scenes.");
            var original = SceneManager.GetActiveScene();
            var staging = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(staging);
            try { BuildAssets(); }
            finally
            {
                if (original.IsValid()) SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(staging, true);
            }
            var scenePaths = new List<string> { BuildScene(null) };
            scenePaths.AddRange(Maps().Select(BuildScene));
            EditorBuildSettings.scenes = scenePaths.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            AssetDatabase.SaveAssets();
            return "Created MainMenu, Dungeon01, Dungeon02, Dungeon03 and registered them in build settings.";
        }

        private static void BuildAssets()
        {
            foreach (var path in new[] { Art, AtlasFolder, AnimFolder, Prefabs, Tiles })
                if (!AssetDatabase.IsValidFolder(path))
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));

            wallLayer = EnsureLayer("DungeonWall");
            playerLayer = EnsureLayer("DungeonPlayer");
            enemyLayer = EnsureLayer("DungeonEnemy");
            BuildEnvironmentArt();
            BuildItems();
            ringMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "/BossWarning.mat");
            if (!ringMaterial)
            {
                ringMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(ringMaterial, Art + "/BossWarning.mat");
            }

            player = BuildActor("Swordsman", "Level1", "Swordsman_lvl1", true, false, 100, 20, 4, 0).GetComponent<PlayerController>();
            slime = BuildActor("Slime", "Variant1", "Slime1", false, false, 40, 10, 2, 10).GetComponent<EnemyAI>();
            orc = BuildActor("Orc", "Variant1", "orc1", false, false, 80, 15, 2.5f, 25).GetComponent<EnemyAI>();
            general = BuildActor("Orc", "Variant3", "orc3", false, true, 250, 25, 2.8f, 100).GetComponent<EnemyAI>();
            BuildWorldPrefabs();

        }

        private static void BuildEnvironmentArt()
        {
            var stoneSheet = Environment + "/Tiled/walls_floor.png";
            var floorCoordinates = new[] { new Vector2Int(7, 13), new(8, 13), new(7, 14), new(8, 14), new(9, 13), new(10, 14) };
            var wallCoordinates = new[] { new Vector2Int(2, 4), new(1, 4), new(3, 4), new(13, 1), new(14, 1), new(2, 5) };
            var tileset = Slice(stoneSheet, "DungeonStone", 16, 16,
                floorCoordinates.Concat(wallCoordinates).Select(p => new SliceRect(p.x, p.y, 1, 1)), new Vector2(.5f, .5f));
            groundTiles = floorCoordinates.Select((p, i) => MakeTile("Floor" + i, tileset[new SliceRect(p.x, p.y, 1, 1)], false)).ToArray();
            wallTiles = wallCoordinates.Select((p, i) => MakeTile("Wall" + i, tileset[new SliceRect(p.x, p.y, 1, 1)], true)).ToArray();
            var crack = new SliceRect(2, 1, 1, 1);
            floorOrnament = MakeTile("FloorCrack", Slice(Environment + "/Sprites/decorative_cracks_floor.png", "FloorCracks", 16, 16,
                new[] { crack }, new Vector2(.5f, .5f))[crack], false);

            var doors = Enumerable.Range(0, 5).Select(i => new SliceRect(i * 2, 2, 2, 2)).ToArray();
            var chests = Enumerable.Range(0, 5).Select(i => new SliceRect(i * 2, 8, 2, 2)).ToArray();
            var fixtures = Slice(Environment + "/Sprites/doors_lever_chest_animation.png", "DungeonFixtures", 16, 16,
                doors.Concat(chests), new Vector2(.5f, .35f));
            doorFrames = doors.Select(rect => fixtures[rect]).ToArray();
            chestFrames = chests.Select(rect => fixtures[rect]).ToArray();

            var spines = new[] { new SliceRect(1, 1, 1, 1), new(1, 6, 1, 1), new(1, 16, 1, 1) };
            var trapArt = Slice(Environment + "/Sprites/trap_animation.png", "Spikes", 16, 16, spines, new Vector2(.5f, .5f));
            spikes = spines.Select(rect => trapArt[rect]).ToArray();

            var flames = Enumerable.Range(0, 6).Select(i => new SliceRect(0, i * 3, 2, 3)).ToArray();
            var fire = Slice(Environment + "/Sprites/fire_animation.png", "Torch", 16, 16, flames, new Vector2(.53f, .30f));
            torches = flames.Select(rect => fire[rect]).ToArray();
        }

        private static void BuildItems()
        {
            var coin = new SliceRect(14, 0, 1, 1);
            var brassKey = new SliceRect(3, 0, 1, 1);
            var objects = Slice(Environment + "/Sprites/Objects.png", "DungeonObjects", 16, 16,
                new[] { coin, brassKey }, new Vector2(.5f, .5f));
            var potionIcon = new SliceRect(10, 1, 1, 1);
            var stoneIcon = new SliceRect(18, 8, 1, 1);
            var swordIcon = new SliceRect(10, 3, 1, 1);
            var icons = Slice(Source + "/UI/RpgItemIcons/Sprites/Gui_icons2.png", "RpgIcons", 24, 24,
                new[] { potionIcon, stoneIcon, swordIcon }, new Vector2(.5f, .5f));
            crest = icons[swordIcon];
            gold = BuildItem(ItemPickup.Kind.Gold, objects[coin], 5, "handleCoins.ogg");
            key = BuildItem(ItemPickup.Kind.Key, objects[brassKey], 1, "metalClick.ogg");
            potion = BuildItem(ItemPickup.Kind.Potion, icons[potionIcon], 35, "bookPlace2.ogg");
            stone = BuildItem(ItemPickup.Kind.Stone, icons[stoneIcon], 1, "metalPot2.ogg");
        }

        private static ItemPickup BuildItem(ItemPickup.Kind kind, Sprite sprite, int value, string clip)
        {
            var item = new GameObject("PF_" + kind);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 12;
            var collider = item.AddComponent<CircleCollider2D>();
            collider.radius = .4f;
            collider.isTrigger = true;
            var pickup = item.AddComponent<ItemPickup>();
            Configure(pickup, ("kind", kind), ("value", value), ("collected", Audio(clip)));
            return SavePrefab(item).GetComponent<ItemPickup>();
        }

        private static GameObject BuildActor(string type, string variant, string prefix, bool hero, bool boss,
            int hp, int damage, float speed, int xp)
        {
            string name = hero ? "Player" : boss ? "OrcGeneral" : type;
            var controller = BuildAnimator(type, variant, prefix, name);
            var actor = new GameObject("PF_" + name) { layer = hero ? playerLayer : enemyLayer };
            if (hero) actor.tag = "Player";
            var renderer = actor.AddComponent<SpriteRenderer>();
            var idle = (AnimationClip)controller.layers[0].stateMachine.defaultState.motion;
            var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            renderer.sprite = (Sprite)AnimationUtility.GetObjectReferenceCurve(idle, spriteBinding)[0].value;
            renderer.sortingOrder = 100;
            if (boss) actor.transform.localScale = Vector3.one * 1.32f;
            var animator = actor.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.mass = 1f;
            var collider = actor.AddComponent<CircleCollider2D>();
            collider.radius = boss ? .39f : .29f;
            var source = actor.AddComponent<AudioSource>();
            source.playOnAwake = false;
            var health = actor.AddComponent<Health>();
            Configure(health, ("maxHp", hp));
            actor.AddComponent<ActorAnimation>();
            var combat = actor.AddComponent<Combat>();
            Configure(combat, ("targets", 1 << (hero ? enemyLayer : playerLayer)), ("walls", 1 << wallLayer),
                ("swing", Audio(hero ? "knifeSlice.ogg" : "drawKnife2.ogg")), ("hit", Audio("chop.ogg")));
            if (hero) actor.AddComponent<PlayerController>();
            else
            {
                var enemy = actor.AddComponent<EnemyAI>();
                LineRenderer ring = null;
                if (boss)
                {
                    var warning = new GameObject("Shockwave warning");
                    warning.transform.SetParent(actor.transform, false);
                    ring = warning.AddComponent<LineRenderer>();
                    ring.positionCount = 64;
                    ring.useWorldSpace = true;
                    ring.loop = true;
                    ring.startWidth = ring.endWidth = .075f;
                    ring.startColor = ring.endColor = new Color(1f, .39f, .25f, .9f);
                    ring.sharedMaterial = ringMaterial;
                    ring.sortingOrder = 220;
                    ring.enabled = false;
                }
                Configure(enemy, ("boss", boss), ("speed", speed), ("sight", boss ? 9f : 4f), ("loseSight", boss ? 14f : 6f),
                    ("reach", boss ? 1.6f : type == "Slime" ? .9f : 1.15f), ("damage", damage), ("xp", xp),
                    ("drop", boss ? stone : gold), ("warning", ring));
            }
            return SavePrefab(actor);
        }

        private static AnimatorController BuildAnimator(string pack, string variant, string prefix, string name)
        {
            string path = AnimFolder + "/" + name + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
                ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var oldState in machine.states) machine.RemoveState(oldState.state);
            var entries = new[] { "Idle", "Run", "Attack", "Hurt", "Death" };
            for (int i = 0; i < entries.Length; i++)
            {
                string action = entries[i];
                var folder = Source + $"/Characters/{pack}/Sprites/{variant}/WithShadow";
                string fullPath = Directory.GetFiles(folder, "*.png").Single(file =>
                    Path.GetFileName(file).Equals($"{prefix}_{action}_with_shadow.png", StringComparison.OrdinalIgnoreCase))
                    .Replace('\\', '/');
                var rects = ReadActorFrames(fullPath, action);
                var sprites = Slice(fullPath, name + action, 64, 24, rects, new Vector2(.5f, .32f));
                for (int direction = 0; direction < 4; direction++)
                {
                    var frames = rects.Where(frame => frame.Y == direction).Select(frame => sprites[frame]).ToArray();
                    string stateName = action + direction;
                    var clip = MakeClip(name + "_" + stateName, action, frames);
                    var state = machine.AddState(stateName, new Vector3(280 + direction * 210, 45 + i * 90, 0));
                    state.motion = clip;
                    if (i == 0 && direction == 0) machine.defaultState = state;
                }
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static List<SliceRect> ReadActorFrames(string path, string action)
        {
            var image = new Texture2D(2, 2);
            if (!image.LoadImage(File.ReadAllBytes(path)))
                throw new InvalidOperationException("Could not read sprite sheet " + path);
            var result = new List<SliceRect>();
            var pixels = image.GetPixels32();
            for (int y = 0; y < 4; y++)
            {
                int max = action == "Idle" ? Mathf.Min(4, image.width / 64) : image.width / 64;
                for (int x = 0; x < max; x++)
                {
                    bool visible = false;
                    for (int dy = 0; dy < 64 && !visible; dy++)
                    for (int dx = 0; dx < 64 && !visible; dx++)
                        visible = pixels[(image.height - (y + 1) * 64 + dy) * image.width + x * 64 + dx].a > 16;
                    if (visible) result.Add(new SliceRect(x, y, 1, 1));
                }
                if (!result.Any(frame => frame.Y == y))
                    throw new InvalidOperationException($"No frames in direction {y} in {path}");
            }
            UnityEngine.Object.DestroyImmediate(image);
            return result;
        }

        private static AnimationClip MakeClip(string name, string action, Sprite[] sprites)
        {
            string path = AnimFolder + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = 24;
            bool attack = action == "Attack";
            float length = attack ? .48f : action == "Hurt" ? .23f : action == "Idle" ? .60f : action == "Run" ? .64f : .8f;
            var frames = new ObjectReferenceKeyframe[sprites.Length + 1];
            for (int i = 0; i < sprites.Length; i++)
                frames[i] = new ObjectReferenceKeyframe { time = i * length / sprites.Length, value = sprites[i] };
            frames[^1] = new ObjectReferenceKeyframe { time = length, value = sprites[^1] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), frames);
            AnimationUtility.SetAnimationEvents(clip, attack
                ? new[] { new AnimationEvent { functionName = nameof(Combat.ApplyHit), time = .25f } }
                : Array.Empty<AnimationEvent>());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = action is "Idle" or "Run";
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private readonly struct SliceRect
        {
            public readonly int X, Y, W, H;

            public SliceRect(int x, int y, int width, int height)
            {
                X = x;
                Y = y;
                W = width;
                H = height;
            }

            public string Name => $"Slice_{X}_{Y}_{W}_{H}";
        }

        private static Dictionary<SliceRect, Sprite> Slice(string path, string name, int cell, int ppu,
            IEnumerable<SliceRect> cells, Vector2 pivot)
        {
            string destination = AtlasFolder + "/" + name + ".png";
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(destination) && !AssetDatabase.CopyAsset(path, destination))
                throw new InvalidOperationException("Cannot copy " + path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.GetSourceTextureWidthAndHeight(out _, out int height);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existing = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect.spriteID);
            var plan = cells.Distinct().ToArray();
            var slices = plan.Select(p => new SpriteRect
            {
                name = p.Name,
                rect = new Rect(p.X * cell, height - (p.Y + p.H) * cell, p.W * cell, p.H * cell),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = existing.TryGetValue(p.Name, out var guid) ? guid : GUID.Generate()
            }).ToArray();
            provider.SetSpriteRects(slices);
            var fileNames = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            fileNames.SetNameFileIdPairs(slices.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(destination).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            return plan.ToDictionary(rect => rect, rect => sprites[rect.Name]);
        }

        private static Tile MakeTile(string name, Sprite sprite, bool wall)
        {
            var path = Tiles + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (!tile)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            tile.colliderType = wall ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var slot = layers.GetArrayElementAtIndex(i);
                if (slot.stringValue.Length != 0) continue;
                slot.stringValue = name;
                settings.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
            throw new InvalidOperationException("No free physics layer for " + name);
        }

        private static AudioClip Audio(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/" + filename)
                ?? throw new InvalidOperationException("Missing audio clip: " + filename);
        }

        private static GameObject SavePrefab(GameObject item)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(item, Prefabs + "/" + item.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(item);
            return prefab ? prefab : throw new InvalidOperationException("Prefab could not be saved.");
        }

        private static void Configure(UnityEngine.Object obj, params (string key, object value)[] values)
        {
            var serialized = new SerializedObject(obj);
            foreach (var pair in values)
            {
                var property = serialized.FindProperty(pair.key)
                    ?? throw new InvalidOperationException($"Unknown field {pair.key} in {obj.GetType().Name}");
                switch (pair.value)
                {
                    case int i: property.intValue = i; break;
                    case float f: property.floatValue = f; break;
                    case bool b: property.boolValue = b; break;
                    case string s: property.stringValue = s; break;
                    case Vector2 v: property.vector2Value = v; break;
                    case Rect r: property.rectValue = r; break;
                    case Enum value: property.enumValueIndex = Convert.ToInt32(value); break;
                    case Sprite[] sprites:
                        property.arraySize = sprites.Length;
                        for (int i = 0; i < sprites.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
                        break;
                    case UnityEngine.Object reference: property.objectReferenceValue = reference; break;
                    case null: property.objectReferenceValue = null; break;
                    default: throw new InvalidOperationException("Unsupported field " + pair.key);
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DungeonOfDarkness.Editor
{
    public static partial class DungeonBuilder
    {
        private static Interactable chest, exit, gate;
        private static Trap trap;
        private static Material stoneMaterial;

        private sealed class Layout
        {
            public string Name, Title;
            public RectInt[] Rooms;
            public Vector2Int Spawn, Key, Door;
            public Vector2Int[] Slimes, Orcs, Traps, Chests, Torches, Coins;
            public Vector2Int? Boss;
            public Rect Arena;
            public Color Toning;
        }

        private static Layout[] Maps() => new[]
        {
            new Layout
            {
                Name = "Dungeon01", Title = "01   Hầm ngục bị lãng quên",
                Rooms = new RectInt[] { new(2, 3, 8, 7), new(8, 5, 7, 3), new(13, 2, 9, 9),
                    new(18, 9, 3, 6), new(10, 13, 12, 7), new(21, 16, 5, 3), new(25, 13, 6, 7) },
                Spawn = new(4, 5), Key = new(11, 17), Door = new(29, 18),
                Slimes = Points(9,7, 15,5, 19,3, 16,9, 16,16, 27,17), Orcs = Points(),
                Chests = Points(20,8), Traps = Points(), Coins = Points(11,6, 17,6, 15,18),
                Torches = Points(2,8, 13,9, 20,8, 10,18, 20,18, 26,19, 30,16),
                Toning = new(.73f, .78f, .90f)
            },
            new Layout
            {
                Name = "Dungeon02", Title = "02   Mê cung tử thần",
                Rooms = new RectInt[] { new(2, 2, 7, 7), new(8, 4, 7, 2), new(13, 2, 8, 7), new(17, 8, 2, 8),
                    new(12, 14, 12, 7), new(5, 16, 8, 2), new(3, 13, 5, 8), new(23, 15, 6, 2),
                    new(27, 11, 6, 11) },
                Spawn = new(4, 4), Key = new(4, 18), Door = new(30, 20),
                Slimes = Points(13,5, 19,5, 29,12), Orcs = Points(17,4, 18,15, 6,16, 30,17),
                Chests = Points(5,15, 22,19), Traps = Points(10,4, 11,5, 17,10, 18,12, 10,16, 25,15, 27,16),
                Coins = Points(20,6, 14,19, 31,14),
                Torches = Points(2,7, 14,7, 20,6, 3,18, 12,19, 23,18, 27,20, 32,13),
                Toning = new(.68f, .81f, .76f)
            },
            new Layout
            {
                Name = "Dungeon03", Title = "03   Lãnh địa chúa tể Orc",
                Rooms = new RectInt[] { new(2, 3, 8, 8), new(9, 6, 6, 2),
                    new(13, 2, 9, 7), new(15, 8, 2, 6), new(9, 13, 19, 12) },
                Spawn = new(4, 6), Key = new(20, 5), Door = new(15, 12), Boss = new(19, 21),
                Arena = new Rect(9, 13, 19, 12), Slimes = Points(), Orcs = Points(11,7, 18,6),
                Chests = Points(7,8, 21,7), Traps = Points(15,4, 19,4),
                Coins = Points(17,6, 12,19, 25,19),
                Torches = Points(2,9, 13,7, 21,7, 9,15, 9,21, 27,15, 27,21, 13,24, 23,24),
                Toning = new(.88f, .71f, .76f)
            }
        };

        private static Vector2Int[] Points(params int[] pairs)
        {
            var result = new Vector2Int[pairs.Length / 2];
            for (int i = 0; i < result.Length; i++) result[i] = new Vector2Int(pairs[i * 2], pairs[i * 2 + 1]);
            return result;
        }

        private static HashSet<Vector2Int> Cells(IEnumerable<RectInt> rooms)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var room in rooms)
            foreach (var point in room.allPositionsWithin)
                cells.Add(point);
            return cells;
        }

        private static void BuildWorldPrefabs()
        {
            stoneMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "/DungeonLighting.mat");
            if (!stoneMaterial)
            {
                stoneMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
                AssetDatabase.CreateAsset(stoneMaterial, Art + "/DungeonLighting.mat");
            }
            chest = BuildInteractable(Interactable.Kind.Chest, chestFrames);
            exit = BuildInteractable(Interactable.Kind.Exit, doorFrames);
            gate = BuildInteractable(Interactable.Kind.ArenaGate, doorFrames);

            var item = new GameObject("PF_SpikeTrap");
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = spikes[0];
            renderer.sortingOrder = 7;
            var trigger = item.AddComponent<BoxCollider2D>();
            trigger.size = Vector2.one * .8f;
            trigger.isTrigger = true;
            Configure(item.AddComponent<Trap>(), ("phases", spikes));
            trap = SavePrefab(item).GetComponent<Trap>();
        }

        private static Interactable BuildInteractable(Interactable.Kind kind, Sprite[] frames)
        {
            bool isChest = kind == Interactable.Kind.Chest;
            var item = new GameObject("PF_" + kind);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = 24;
            var blocker = item.AddComponent<BoxCollider2D>();
            if (isChest)
                blocker.size = new Vector2(.88f, .52f);
            else
            {
                item.layer = wallLayer;
                blocker.size = new Vector2(1.99f, .66f);
            }
            var interaction = item.AddComponent<Interactable>();
            Configure(interaction, ("kind", kind), ("openFrames", frames), ("opened", frames[^1]),
                ("reward", isChest ? potion : null), ("sound", Audio(isChest ? "creak2.ogg" : "doorOpen_1.ogg")));
            return SavePrefab(item).GetComponent<Interactable>();
        }

        private static string BuildScene(Layout layout)
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try { return BuildSceneContent(layout, scene); }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static string BuildSceneContent(Layout layout, Scene scene)
        {
            bool menu = layout == null;
            string name = menu ? "MainMenu" : layout.Name;

            var system = new GameObject("GameManager");
            system.AddComponent<GameManager>();
            var ambience = system.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.volume = .42f;
            system.AddComponent<AudioManager>();

            var rooms = menu
                ? new RectInt[] { new(0, 1, 31, 18), new(5, 0, 5, 2), new(23, 18, 6, 3) } : layout.Rooms;
            var floor = Cells(rooms);
            if (!menu) ValidateRoutes(layout, floor);
            var torchesAt = menu ? Points(3,6, 8,15, 22,14, 27,5, 14,17, 18,3) : layout.Torches;
            PaintMap(floor, menu ? new Color(.63f, .71f, .83f) : layout.Toning, torchesAt);

            var ui = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(UIManager));
            Configure(ui.GetComponent<UIManager>(), ("area", menu ? "" : layout.Title), ("crest", crest),
                ("goldIcon", gold.GetComponent<SpriteRenderer>().sprite), ("keyIcon", key.GetComponent<SpriteRenderer>().sprite),
                ("bossArena", menu ? default(Rect) : layout.Arena));

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var view = camera.GetComponent<Camera>();
            view.orthographic = true;
            view.orthographicSize = menu ? 9.7f : 6.35f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.026f, .030f, .056f);
            Vector2 center = menu ? new Vector2(15.5f, 10) : Center(layout.Spawn);
            camera.transform.position = new Vector3(center.x, center.y, -10);
            if (!menu)
            {
                Configure(camera.AddComponent<DungeonCamera>(),
                    ("minimum", new Vector2(floor.Min(pos => pos.x) - 2, floor.Min(pos => pos.y) - 2)),
                    ("maximum", new Vector2(floor.Max(pos => pos.x) + 3, floor.Max(pos => pos.y) + 3)));
                Populate(layout);
            }

            string path = "Assets/Scenes/" + name + ".unity";
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException("Could not save scene " + path);
            return path;
        }

        private static void PaintMap(HashSet<Vector2Int> floor, Color tone, Vector2Int[] torchesAt)
        {
            var map = new GameObject("Dungeon Grid", typeof(Grid));
            var ground = MapLayer(map.transform, "Ground", 0);
            var detail = MapLayer(map.transform, "Decoration", 1);
            var walls = MapLayer(map.transform, "Walls", 2);
            walls.gameObject.layer = wallLayer;
            var wallCells = new HashSet<Vector2Int>();
            foreach (var point in floor.OrderBy(p => p.y).ThenBy(p => p.x))
            {
                int variation = (point.x * 87 + point.y * 23 + point.x * point.y * 9) & 15;
                var tile = new Vector3Int(point.x, point.y);
                ground.SetTile(tile, groundTiles[variation < 3 ? variation + 1 : variation == 11 ? 4 : variation == 15 ? 5 : 0]);
                ground.SetColor(tile, Color.Lerp(tone, Color.white, variation * .008f));
                if (variation == 3 || variation == 13)
                {
                    detail.SetTile(tile, floorOrnament);
                    detail.SetColor(tile, new Color(.48f, .44f, .50f, .48f));
                }
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var next = point + new Vector2Int(dx, dy);
                    if (!floor.Contains(next)) wallCells.Add(next);
                }
            }
            foreach (var point in wallCells.OrderBy(p => p.y).ThenBy(p => p.x))
            {
                int style = floor.Contains(point + Vector2Int.down) ? (point.x & 1) * 3
                    : floor.Contains(point + Vector2Int.up) ? 5 : floor.Contains(point + Vector2Int.left) ? 2 : 1;
                var tile = new Vector3Int(point.x, point.y);
                walls.SetTile(tile, wallTiles[style]);
                walls.SetColor(tile, Color.Lerp(tone, new Color(.38f, .38f, .53f), .31f));
            }
            var staticBody = walls.gameObject.AddComponent<Rigidbody2D>();
            staticBody.bodyType = RigidbodyType2D.Static;
            walls.gameObject.AddComponent<CompositeCollider2D>();
            walls.gameObject.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;

            var ambient = new GameObject("Ambient light", typeof(Light2D)).GetComponent<Light2D>();
            // URP loads build scenes together while collecting shader features.
            // A broad fill light keeps the same brightness without colliding with other scenes.
            ambient.lightType = Light2D.LightType.Point;
            ambient.pointLightInnerRadius = 52f;
            ambient.pointLightOuterRadius = 58f;
            ambient.shadowsEnabled = false;
            ambient.intensity = .83f;
            ambient.color = new Color(.92f, .94f, 1f);
            foreach (var at in torchesAt)
            {
                var light = new GameObject("Torch");
                light.transform.SetParent(map.transform);
                light.transform.position = Center(at) + Vector2.up * .34f;
                var renderer = light.AddComponent<SpriteRenderer>();
                renderer.sprite = torches[0];
                renderer.sortingOrder = 15;
                var flame = light.AddComponent<Light2D>();
                flame.lightType = Light2D.LightType.Point;
                flame.color = new Color(1f, .59f, .31f);
                flame.pointLightOuterRadius = 4.15f;
                flame.pointLightInnerRadius = .60f;
                flame.intensity = 1.0f;
                Configure(light.AddComponent<TorchFlame>(), ("frames", torches));
            }
        }

        private static Tilemap MapLayer(Transform parent, string name, int sortingOrder)
        {
            var layer = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            layer.transform.SetParent(parent, false);
            var renderer = layer.GetComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            renderer.sharedMaterial = stoneMaterial;
            return layer.GetComponent<Tilemap>();
        }

        private static void Populate(Layout layout)
        {
            Spawn(player, layout.Spawn, "Swordsman");
            Spawn(key, layout.Key, "Dungeon key");
            Spawn(layout.Boss.HasValue ? gate : exit, layout.Door, "Locked door", Vector2.right * .5f);
            int index = 0;
            foreach (var pos in layout.Slimes) Spawn(slime, pos, $"Slime {++index}");
            index = 0;
            foreach (var pos in layout.Orcs) Spawn(orc, pos, $"Orc {++index}");
            index = 0;
            foreach (var pos in layout.Traps)
            {
                var placed = Spawn(trap, pos, $"Spike trap {++index}");
                Configure(placed.GetComponent<Trap>(), ("phaseOffset", (index * .36f) % 2.8f));
            }
            index = 0;
            foreach (var pos in layout.Chests) Spawn(chest, pos, $"Healing chest {++index}");
            index = 0;
            foreach (var pos in layout.Coins) Spawn(gold, pos, $"Gold {++index}");
            if (layout.Boss.HasValue) Spawn(general, layout.Boss.Value, "Orc General");
        }

        private static Vector2 Center(Vector2Int cell) => (Vector2)cell + Vector2.one * .5f;

        private static GameObject Spawn(Component prefab, Vector2Int cell, string name, Vector2 offset = default)
        {
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            placed.transform.position = Center(cell) + offset;
            placed.name = name;
            return placed;
        }

        private static void ValidateRoutes(Layout layout, HashSet<Vector2Int> floor)
        {
            var required = layout.Slimes.Concat(layout.Orcs).Concat(layout.Coins).Concat(layout.Chests)
                .Concat(layout.Traps).Append(layout.Key).Append(layout.Door).Append(layout.Boss ?? layout.Spawn);
            if (!floor.Contains(layout.Spawn) || required.Any(point => !floor.Contains(point)))
                throw new InvalidOperationException("Objects outside the floor in " + layout.Name);
            var visited = Flood(floor, layout.Spawn, false, layout.Door);
            if (required.Any(point => !visited.Contains(point)))
                throw new InvalidOperationException("Disconnected objective in " + layout.Name);
            if (layout.Boss.HasValue && !Flood(floor, layout.Spawn, true, layout.Door).Contains(layout.Key))
                throw new InvalidOperationException("The arena gate blocks access to its own key.");
        }

        private static HashSet<Vector2Int> Flood(HashSet<Vector2Int> floor, Vector2Int start, bool locked, Vector2Int gateCell)
        {
            var visited = new HashSet<Vector2Int> { start };
            var frontier = new Queue<Vector2Int>();
            frontier.Enqueue(start);
            var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            while (frontier.Count > 0)
            {
                var point = frontier.Dequeue();
                foreach (var offset in directions)
                {
                    var next = point + offset;
                    if (locked && (next == gateCell || next == gateCell + Vector2Int.right)) continue;
                    if (floor.Contains(next) && visited.Add(next)) frontier.Enqueue(next);
                }
            }
            return visited;
        }
    }
}

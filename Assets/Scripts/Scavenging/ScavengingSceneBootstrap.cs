using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace CatchUp
{
    [DisallowMultipleComponent]
    public sealed class ScavengingSceneBootstrap : MonoBehaviour
    {
        private const float WallThickness = 0.24f;
        private static readonly Color WallTint = new Color32(71, 62, 65, 255);
        private static readonly Color FurnitureTint = new Color32(119, 98, 88, 255);

        [SerializeField] private Camera sceneCamera = null;
        [SerializeField, Tooltip("Optional UGUI font containing Traditional Chinese glyphs.")]
        private Font roomNameFont = null;
        [SerializeField, Tooltip("Player offset in 1920 × 1080 reference pixels. Zero centers the player in the playable viewport.")]
        private Vector2 viewportOffsetPixels = Vector2.zero;

        private Transform house;
        private Sprite blockSprite;
        private Material blockMaterial;
        private readonly List<(SpriteRenderer Sprite, Vector2 Origin)> weatherMarks = new();
        private Weather weather;
        private float weatherTime;
        internal PlayerController Player { get; private set; }
        internal ScavengingInteractionController Interactions { get; private set; }
        private Text roomName;
        private RoomZone currentRoom;
        private float roomNameElapsed = 1f;

        internal void Begin(Font font)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.State != GameState.Scavenging || game.Session == null)
                return;

            End();
            weather = game.Session.Weather;
            weatherTime = 0f;
            house = new GameObject("Scavenging Whitebox").transform;
            house.SetParent(transform, true);
            Texture2D white = Texture2D.whiteTexture;
            blockSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                new Vector2(0.5f, 0.5f), ScavengingRules.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                ?? Shader.Find("Sprites/Default");
            if (unlit != null)
                blockMaterial = new Material(unlit);

            BuildRoomName(font);
            foreach (var room in HouseLayoutData.Rooms)
            {
                GameObject floor = Block(room.Name, room.Area, room.Tint, 0);
                floor.AddComponent<RoomZone>().Initialize(room.Area, ShowRoom);
            }

            BuildWalls();
            foreach (var furniture in HouseLayoutData.Furniture)
                SolidBlock(furniture.Name, furniture.Area, FurnitureTint);

            Block("玄關大門出口", HouseLayoutData.ExitArea, new Color32(32, 159, 108, 125), 2);
            BuildWeather();
            Vector2 start = HouseLayoutData.Anchors[ScavengingRules.PlayerStartPointId];
            GameObject player = Block("Scavenging Player", CenteredRect(start, Vector2.one * 0.62f),
                new Color32(62, 47, 115, 255), 4);
            Player = player.AddComponent<PlayerController>();
            Camera view = SetUpCamera(player.transform);
            var inventoryObject = new GameObject("Scavenging HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            inventoryObject.transform.SetParent(house, false);
            InventoryUI inventory = inventoryObject.AddComponent<InventoryUI>();
            inventory.Initialize(roomName.font);

            ItemSpawnManager spawns = house.gameObject.AddComponent<ItemSpawnManager>();
            spawns.Initialize(blockSprite, blockMaterial);
            spawns.Reroll();
            Interactions = house.gameObject.AddComponent<ScavengingInteractionController>();
            Interactions.Initialize(game, Player, view, inventory, spawns);
        }

        private void BuildWalls()
        {
            Rect bounds = HouseLayoutData.Bounds;
            float southWall = bounds.yMin + WallThickness * 0.5f;
            AddWall(true, southWall, bounds.xMin, HouseLayoutData.ExitArea.xMin);
            AddWall(true, southWall, HouseLayoutData.ExitArea.xMax, bounds.xMax);
            // Keep the threshold solid while the player uses E to depart.
            SolidBlock("Exit boundary", new Rect(HouseLayoutData.ExitArea.xMin, bounds.yMin,
                HouseLayoutData.ExitArea.width, WallThickness), Color.clear);
            AddWall(true, bounds.yMax - WallThickness * 0.5f, bounds.xMin, bounds.xMax);
            AddWall(false, bounds.xMin + WallThickness * 0.5f, bounds.yMin, bounds.yMax);
            AddWall(false, bounds.xMax - WallThickness * 0.5f, bounds.yMin, bounds.yMax);

            foreach (var wall in HouseLayoutData.Walls)
            {
                float start = wall.From;
                foreach (float door in wall.Doors)
                {
                    AddWall(wall.Horizontal, wall.Axis, start, door - HouseLayoutData.DoorWidth * 0.5f);
                    start = door + HouseLayoutData.DoorWidth * 0.5f;
                }

                AddWall(wall.Horizontal, wall.Axis, start, wall.To);
            }
        }

        private void AddWall(bool horizontal, float axis, float start, float end)
        {
            Rect area = horizontal
                ? new Rect(start, axis - WallThickness * 0.5f, end - start, WallThickness)
                : new Rect(axis - WallThickness * 0.5f, start, WallThickness, end - start);
            SolidBlock("Wall", area, WallTint);
        }

        private void SolidBlock(string label, Rect area, Color tint)
        {
            BoxCollider2D collider = Block(label, area, tint, 1).AddComponent<BoxCollider2D>();
            collider.offset = Vector2.zero;
            collider.size = area.size;
        }

        private GameObject Block(string label, Rect area, Color tint, int order)
        {
            GameObject block = new GameObject(label);
            block.transform.SetParent(house, false);
            block.transform.localPosition = area.center;
            SpriteRenderer sprite = block.AddComponent<SpriteRenderer>();
            sprite.sprite = blockSprite;
            if (blockMaterial != null)
                sprite.sharedMaterial = blockMaterial;
            sprite.drawMode = SpriteDrawMode.Sliced;
            sprite.size = area.size;
            sprite.color = tint;
            sprite.sortingOrder = order;
            return block;
        }

        private Camera SetUpCamera(Transform player)
        {
            Camera view = sceneCamera != null ? sceneCamera : Camera.main;
            if (view == null)
            {
                GameObject cameraObject = new GameObject("Scavenging Camera");
                cameraObject.transform.SetParent(house, false);
                view = cameraObject.AddComponent<Camera>();
            }

            if (!view.TryGetComponent(out CameraController controller))
                controller = view.gameObject.AddComponent<CameraController>();
            controller.Follow(player, viewportOffsetPixels);
            return view;
        }

        private void BuildRoomName(Font font)
        {
            GameObject overlay = new GameObject("Room Name Overlay", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler));
            overlay.transform.SetParent(house, false);
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            GameObject label = new GameObject("Room Name", typeof(RectTransform), typeof(Text), typeof(Outline));
            label.transform.SetParent(overlay.transform, false);
            roomName = label.GetComponent<Text>();
            roomName.font = roomNameFont != null ? roomNameFont : font;
            roomName.fontSize = 44;
            roomName.alignment = TextAnchor.MiddleCenter;
            roomName.raycastTarget = false;
            RectTransform rect = roomName.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0, 432);
            rect.sizeDelta = new Vector2(1920, 70);
        }

        private void BuildWeather()
        {
            // Window strips in the north rooms and swatches on both balconies.
            var patches = new[]
            {
                new Rect(2.5f, 24.15f, 2.55f, 0.45f), new Rect(12.6f, 24.15f, 2.55f, 0.45f),
                new Rect(33f, 24.15f, 2.55f, 0.45f), new Rect(0.43f, 4.7f, 2.83f, 2.1f),
                new Rect(35.25f, 2.35f, 2.75f, 2f)
            };
            Color tint = weather switch
            {
                Weather.Rain => new Color32(109, 160, 210, 125),
                Weather.ColdWave => new Color32(219, 245, 255, 180),
                _ => new Color32(255, 220, 128, 150)
            };
            foreach (Rect patch in patches)
            {
                Block("Weather light", patch, tint, 2);
                for (int i = 0; i < 7; i++)
                {
                    Vector2 origin = new Vector2(patch.xMin + patch.width * (i + 1) / 8f,
                        patch.yMin + patch.height * ((i * 3 % 7) + 1) / 8f);
                    Vector2 size = weather switch
                    {
                        Weather.Rain => new Vector2(0.035f, 0.23f),
                        Weather.ColdWave => Vector2.one * 0.11f,
                        _ => new Vector2(0.19f, 0.085f)
                    };
                    SpriteRenderer mark = Block("Weather detail", CenteredRect(origin, size), tint, 3)
                        .GetComponent<SpriteRenderer>();
                    mark.transform.localEulerAngles = new Vector3(0, 0, weather == Weather.Rain ? -19f : 45f);
                    weatherMarks.Add((mark, origin));
                }
            }
        }
        private void ShowRoom(RoomZone zone)
        {
            if (currentRoom != null && currentRoom.name == zone.name)
                return;

            currentRoom = zone;
            roomNameElapsed = 0f;
            roomName.text = zone.name;
            roomName.color = new Color(1, 1, 1, 0);
        }

        private void Update()
        {
            if (house == null)
                return;

            weatherTime += Time.deltaTime;
            if (weather == Weather.Rain)
            {
                for (int i = 0; i < weatherMarks.Count; i++)
                {
                    var mark = weatherMarks[i];
                    float fall = Mathf.Repeat(weatherTime * 0.9f + i * 0.12f, 0.45f);
                    mark.Sprite.transform.localPosition = mark.Origin - new Vector2(fall * 0.2f, fall);
                }
            }

            if (roomNameElapsed >= 1f)
                return;

            roomNameElapsed += Time.deltaTime;
            // Fade in for 0.2 seconds, then fade out before the one-second cue ends.
            float opacity = Mathf.Min(Mathf.Clamp01(roomNameElapsed / 0.2f),
                Mathf.Clamp01((1f - roomNameElapsed) / 0.25f));
            roomName.color = new Color(1, 1, 1, opacity);
        }

        internal void End()
        {
            if (house != null)
            {
                house.gameObject.SetActive(false);
                Destroy(house.gameObject);
            }
            if (blockSprite != null)
                Destroy(blockSprite);
            if (blockMaterial != null)
                Destroy(blockMaterial);

            house = null;
            blockSprite = null;
            blockMaterial = null;
            Player = null;
            Interactions = null;
            currentRoom = null;
            roomNameElapsed = 1f;
            weatherMarks.Clear();
        }

        private void OnDestroy() => End();
        private static Rect CenteredRect(Vector2 center, Vector2 size) => new Rect(center - size * 0.5f, size);
    }
}

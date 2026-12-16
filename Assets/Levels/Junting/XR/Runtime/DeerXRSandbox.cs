using System;
using TMPro;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace XunJiYiDa.Levels.Junting.XR
{
    /// <summary>依本次棋盤產生桌上沙盤：地形、石頭、柵欄、排隊的鹿，以及柵欄會放在哪一格的藍色底影。</summary>
    public sealed class DeerXRSandbox : MonoBehaviour
    {
        private const float CellSize = 0.06f;
        private const float BoardDepthOffset = 0.015f;
        private const float SurfaceY = 0.021f;
        private const float RackZ = -0.215f;
        private const float RackLeft = -0.164f;
        private const float TurnDegreesPerSecond = 540f;
        private readonly XRGrabbable[] fences = new XRGrabbable[DeerBoard.Limit];
        private readonly Transform[] fenceVisuals = new Transform[DeerBoard.Limit];
        private readonly bool[] fenceTurned = new bool[DeerBoard.Limit];
        private DeerBoard board;
        private DeerXRFences placement;
        private TMP_FontAsset font;
        private GameObject ghost;
        private Transform[] deer;
        private Vector3[] previous;
        private Quaternion[] previousTurn;
        private Material grass;
        private Material field;
        private Material marsh;
        private Material trim;
        private Material path;
        private Material rock;
        private Material amber;
        private Material shadow;

        public bool IsFenceHeld => Array.Exists(fences, fence => fence.IsHeld);
        /// <summary>藍色底影目前標示的格子；沒有顯示時為 null。</summary>
        public int? GhostCell { get; private set; }

        public void Build(DeerBoard rules, DeerXRFences fencePlacement, TMP_FontAsset labelFont, Action<int, XRGrabbable> onFenceReleased)
        {
            board = rules;
            placement = fencePlacement;
            font = labelFont;
            grass = Tint("#95A562");
            field = Tint("#798F53");
            marsh = Tint("#267A72");
            trim = Tint("#3B342D");
            path = Tint("#A88A5C");
            rock = Tint("#6C7374");
            amber = Tint("#DCA145");
            shadow = Tint("#2F62FF");

            BuildTerrain();
            BuildFences(onFenceReleased);
            BuildDeer();
        }

        private void BuildTerrain()
        {
            Box("沙盤", new Vector3(0f, 0.008f, BoardDepthOffset), new Vector3(0.75f, 0.016f, 0.325f), trim);
            var stoneModel = Resources.Load<GameObject>("Art3D/RiverStone");
            for (var y = 0; y < DeerBoard.Height; y++)
            for (var x = 0; x < DeerBoard.Width; x++)
            {
                var position = CellPosition(x, y);
                var isStart = x == 0 && y == board.map.startRow;
                var tile = board.Target(x, y) ? marsh : isStart ? path : (x + y) % 2 == 0 ? grass : field;
                Box($"地形_{x}_{y}", position - Vector3.up * 0.002f, new Vector3(0.058f, 0.004f, 0.058f), tile);
                if (!board.Rock(x, y))
                    continue;
                var stone = new GameObject("溪石").transform;
                stone.SetParent(transform, false);
                stone.localPosition = position;
                stone.localRotation = Quaternion.Euler(0f, 37f * x + 17f * y, 0f);
                AddModel(stoneModel, stone, new Vector3(.033f, .022f, .031f), rock, 0f);
            }

            // 鹿在沙盤左側的小路排隊，看得出從哪裡進來、總共幾隻。
            var queue = (CellPosition(-1, board.map.startRow) + CellPosition(-2, board.map.startRow)) * 0.5f;
            Box("排隊小路底座", new Vector3(queue.x - 0.002f, 0.008f, queue.z), new Vector3(0.126f, 0.016f, 0.064f), trim);
            for (var x = -2; x < 0; x++)
                Box("排隊小路", CellPosition(x, board.map.startRow) - Vector3.up * 0.002f, new Vector3(0.058f, 0.004f, 0.058f), path);

            var target = (CellPosition(board.map.targetMin, board.map.targetRow) + CellPosition(board.map.targetMax, board.map.targetRow)) * 0.5f;
            Label("草澤", target + new Vector3(0f, 0.0012f, -0.015f), 0.26f, new Vector2(0.12f, 0.03f), new Color32(226, 255, 244, 255));
        }

        private void BuildFences(Action<int, XRGrabbable> onFenceReleased)
        {
            Box("柵欄架", new Vector3(0f, 0.006f, RackZ), new Vector3(0.43f, 0.012f, 0.081f), trim);
            Label("拿著柵欄按扳機鍵，可以轉向", new Vector3(0f, 0.0132f, RackZ - 0.028f), 0.2f, new Vector2(0.42f, 0.024f), new Color32(240, 224, 190, 255));
            var fenceModel = Resources.Load<GameObject>("Art3D/Fence");
            for (var i = 0; i < fences.Length; i++)
            {
                var index = i;
                var fence = new GameObject($"柵欄 {i + 1}");
                fence.transform.SetParent(transform, false);
                fence.transform.localPosition = RackPosition(i);
                // 轉向只轉外觀，抓取點和碰撞範圍不變。
                fenceVisuals[i] = new GameObject("外觀").transform;
                fenceVisuals[i].SetParent(fence.transform, false);
                AddModel(fenceModel, fenceVisuals[i], new Vector3(0.043f, 0.031f, 0.012f), amber, 0f);
                var collider = fence.AddComponent<BoxCollider>();
                collider.center = Vector3.up * 0.02f;
                collider.size = new Vector3(0.05f, 0.044f, 0.05f);
                var body = fence.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                var grab = fence.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                grab.throwOnDetach = false;
                // 用射線拿也貼在手上，手移到哪一格就放哪一格。
                grab.useDynamicAttach = false;
                grab.farAttachMode = InteractableFarAttachMode.Near;
                var item = fence.AddComponent<XRGrabbable>();
                item.ItemId = $"fence-{i + 1}";
                item.Released += released => onFenceReleased(index, released);
                grab.activated.AddListener(_ => TurnFence(index));
                fences[i] = item;
            }

            ghost = new GameObject("柵欄底影");
            ghost.transform.SetParent(transform, false);
            AddModel(fenceModel, ghost.transform, new Vector3(0.043f, 0.031f, 0.012f), shadow, 0f);
            foreach (var part in ghost.GetComponentsInChildren<Renderer>())
            {
                var materials = new Material[part.sharedMaterials.Length];
                Array.Fill(materials, shadow);
                part.sharedMaterials = materials;
            }
            ghost.SetActive(false);
        }

        private void BuildDeer()
        {
            var deerModel = Resources.Load<GameObject>("Art3D/Deer");
            deer = new Transform[board.deer.Length];
            previous = new Vector3[deer.Length];
            previousTurn = new Quaternion[deer.Length];
            for (var i = 0; i < deer.Length; i++)
            {
                deer[i] = new GameObject($"鹿 {i + 1}").transform;
                deer[i].SetParent(transform, false);
                // 模型的頭朝 -X，轉半圈才會面向前進方向。
                AddModel(deerModel, deer[i], new Vector3(0.046f, 0.048f, 0.023f), amber, 180f);
            }
            CapturePositions();
            DrawDeer(1f);
        }

        /// <summary>把柵欄轉 90 度。只影響外觀，鹿碰到哪個方向的柵欄都一樣向右轉。</summary>
        public void TurnFence(int fence)
        {
            fenceTurned[fence] = !fenceTurned[fence];
            Haptics.Play(fences[fence].LastHolder, HapticPreset.Tick);
        }

        private Quaternion FenceTurn(int fence) => Quaternion.Euler(0f, fenceTurned[fence] ? 90f : 0f, 0f);

        private void LateUpdate()
        {
            if (ghost == null)
                return;
            for (var i = 0; i < fenceVisuals.Length; i++)
                fenceVisuals[i].localRotation = Quaternion.RotateTowards(fenceVisuals[i].localRotation, FenceTurn(i),
                    TurnDegreesPerSecond * Time.unscaledDeltaTime);
            GhostCell = null;
            var held = Array.FindIndex(fences, fence => fence.IsHeld);
            if (held >= 0 && TryFindDestination(fences[held].transform.position, out var cell) && placement.CanMove(held, cell))
            {
                GhostCell = cell;
                ghost.transform.localPosition = cell == DeerXRFences.Rack ? RackPosition(held) : CellPosition(cell);
                ghost.transform.localRotation = FenceTurn(held);
            }
            ghost.SetActive(GhostCell.HasValue);
        }

        public void SetControls(bool enabled)
        {
            foreach (var fence in fences)
                fence.SetGrabEnabled(enabled);
        }

        public bool TryFindDestination(Vector3 world, out int cell)
        {
            cell = DeerXRFences.Rack;
            var point = transform.InverseTransformPoint(world);
            if (point.y < -0.02f || point.y > 0.14f)
                return false;
            if (Mathf.Abs(point.z - RackZ) < 0.045f && Mathf.Abs(point.x) <= 0.22f)
                return true;
            var x = Mathf.RoundToInt(point.x / CellSize + (DeerBoard.Width - 1) * 0.5f);
            var y = Mathf.RoundToInt((BoardDepthOffset - point.z) / CellSize + (DeerBoard.Height - 1) * 0.5f);
            if (x < 0 || x >= DeerBoard.Width || y < 0 || y >= DeerBoard.Height)
                return false;
            cell = y * DeerBoard.Width + x;
            return true;
        }

        public void SnapFence(int fence, int cell)
        {
            var item = fences[fence].transform;
            item.localPosition = cell == DeerXRFences.Rack ? RackPosition(fence) : CellPosition(cell);
            item.localRotation = Quaternion.identity;
        }

        public void CapturePositions()
        {
            for (var i = 0; i < deer.Length; i++)
            {
                previous[i] = AnimalPosition(i);
                previousTurn[i] = AnimalTurn(i);
            }
        }

        public void DrawDeer(float fraction)
        {
            for (var i = 0; i < deer.Length; i++)
            {
                var position = Vector3.Lerp(previous[i], AnimalPosition(i), fraction);
                // 走路時輕輕跳一下，原地轉彎時不跳。
                var distance = Vector3.Distance(previous[i], AnimalPosition(i));
                position.y += Mathf.Sin(fraction * Mathf.PI) * Mathf.Min(distance, CellSize) * 0.13f;
                deer[i].localPosition = position;
                deer[i].localRotation = Quaternion.Slerp(previousTurn[i], AnimalTurn(i), Mathf.SmoothStep(0f, 1f, fraction));
            }
        }

        private Vector3 AnimalPosition(int index)
        {
            var animal = board.deer[index];
            if (animal.arrived)
            {
                // 到了草澤就排成一列，三隻都看得到。
                var left = CellPosition(board.map.targetMin, animal.y).x - CellSize * 0.5f;
                var width = (board.map.targetMax - board.map.targetMin + 1) * CellSize;
                return new Vector3(left + width * (index + 0.5f) / deer.Length, SurfaceY, CellPosition(animal.x, animal.y).z + 0.008f);
            }
            if (animal.spawned)
                return CellPosition(animal.x, animal.y);
            // 還沒出發的鹿依序排在前一隻後面。
            var waiting = 0;
            for (var i = 0; i < index; i++)
                if (!board.deer[i].spawned)
                    waiting++;
            return CellPosition((board.deer[0].spawned ? -1 : 0) - waiting, board.map.startRow);
        }

        private Quaternion AnimalTurn(int index)
        {
            var animal = board.deer[index];
            return Quaternion.Euler(0f, animal.arrived ? 90f : animal.dir * 90f, 0f);
        }

        private static Vector3 CellPosition(int cell) => CellPosition(cell % DeerBoard.Width, cell / DeerBoard.Width);

        private static Vector3 CellPosition(int x, int y) => new Vector3(
            (x - (DeerBoard.Width - 1) * 0.5f) * CellSize, SurfaceY,
            BoardDepthOffset + ((DeerBoard.Height - 1) * 0.5f - y) * CellSize);

        private static Vector3 RackPosition(int index) => new Vector3(RackLeft + index * 0.082f, 0.012f, RackZ + 0.008f);

        private GameObject Box(string label, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(transform, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            var shape = box.GetComponent<Collider>();
            shape.enabled = false;
            Destroy(shape);
            return box;
        }

        private void Label(string text, Vector3 position, float size, Vector2 area, Color color)
        {
            if (font == null)
                return;
            var label = new GameObject("標示_" + text).AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = area;
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            label.transform.localPosition = position;
        }

        private void AddModel(GameObject model, Transform parent, Vector3 fallbackSize, Material fallbackTint, float yaw)
        {
            if (model != null)
            {
                var visual = Instantiate(model, parent);
                // FBX 用根物件的旋轉把模型立起來，不能歸零，否則會躺平。
                visual.transform.SetLocalPositionAndRotation(Vector3.zero,
                    Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation);
                return;
            }
            var fallback = Box("灰盒", Vector3.zero, fallbackSize, fallbackTint);
            fallback.transform.SetParent(parent, false);
            fallback.transform.localPosition = Vector3.up * (fallbackSize.y * 0.5f);
        }

        private static Material Tint(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            var found = Shader.Find("Universal Render Pipeline/Simple Lit");
            return new Material(found != null ? found : Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        }

        private void OnDestroy()
        {
            foreach (var material in new[] { grass, field, marsh, trim, path, rock, amber, shadow })
                Destroy(material);
        }
    }
}

using System;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace XunJiYiDa.Levels.Junting.XR
{
    public sealed class DeerXRSandbox : MonoBehaviour
    {
        private const float CellSize = 0.06f;
        private const float BoardDepthOffset = 0.015f;
        private const float SurfaceY = 0.021f;
        private const float RackZ = -0.215f;
        private readonly XRGrabbable[] fences = new XRGrabbable[DeerBoard.Limit];
        private DeerBoard board;
        private XRPokeTarget release;
        private Transform[] deer;
        private Vector3[] previous;
        private Material grass;
        private Material field;
        private Material marsh;
        private Material trim;
        private Material rock;
        private Material amber;

        public bool IsFenceHeld => Array.Exists(fences, fence => fence.IsHeld);

        public void Build(DeerBoard rules, Action<int, XRGrabbable> onFenceReleased, Action onRelease)
        {
            board = rules;
            grass = Tint("#95A562");
            field = Tint("#798F53");
            marsh = Tint("#267A72");
            trim = Tint("#3B342D");
            rock = Tint("#6C7374");
            amber = Tint("#DCA145");

            Box("沙盤", new Vector3(0f, 0.008f, BoardDepthOffset), new Vector3(0.75f, 0.016f, 0.325f), trim);
            var stoneModel = Resources.Load<GameObject>("Art3D/RiverStone");
            for (var y = 0; y < DeerBoard.Height; y++)
            for (var x = 0; x < DeerBoard.Width; x++)
            {
                var position = CellPosition(x, y);
                var isMarsh = board.Target(x, y);
                var tile = isMarsh ? marsh : (x + y) % 2 == 0 ? grass : field;
                Box($"地形_{x}_{y}", position - Vector3.up * 0.002f, new Vector3(0.058f, 0.004f, 0.058f), tile);
                if (board.Rock(x, y))
                {
                    var stone = new GameObject("溪石").transform;
                    stone.SetParent(transform, false);
                    stone.localPosition = position;
                    stone.localRotation = Quaternion.Euler(0f, 37f * x + 17f * y, 0f);
                    AddModel(stoneModel, stone, new Vector3(.033f, .022f, .031f), rock);
                }
                if (x == 0 && y == board.map.startRow)
                    Box("鹿群入口", position + Vector3.up * 0.001f, new Vector3(0.044f, 0.002f, 0.024f), amber);
            }

            Box("柵欄架", new Vector3(-0.085f, 0.006f, RackZ), new Vector3(0.43f, 0.012f, 0.081f), trim);
            var fenceModel = Resources.Load<GameObject>("Art3D/Fence");
            for (var i = 0; i < fences.Length; i++)
            {
                var index = i;
                var fence = new GameObject($"柵欄 {i + 1}");
                fence.transform.SetParent(transform, false);
                fence.transform.localPosition = RackPosition(i);
                AddModel(fenceModel, fence.transform, new Vector3(0.043f, 0.031f, 0.012f), amber);
                var collider = fence.AddComponent<BoxCollider>();
                collider.center = Vector3.up * 0.018f;
                collider.size = new Vector3(0.049f, 0.038f, 0.026f);
                var body = fence.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                var grab = fence.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                grab.useDynamicAttach = true;
                grab.throwOnDetach = false;
                var item = fence.AddComponent<XRGrabbable>();
                item.ItemId = $"fence-{i + 1}";
                item.Released += released => onFenceReleased(index, released);
                fences[i] = item;
            }

            var button = Box("放行", new Vector3(0.288f, 0.023f, RackZ), new Vector3(0.102f, 0.046f, 0.075f), amber, true);
            release = button.AddComponent<XRPokeTarget>();
            release.Poked += (_, _) => onRelease();

            var deerModel = Resources.Load<GameObject>("Art3D/Deer");
            deer = new Transform[board.deer.Length];
            previous = new Vector3[deer.Length];
            for (var i = 0; i < deer.Length; i++)
            {
                deer[i] = new GameObject($"鹿 {i + 1}").transform;
                deer[i].SetParent(transform, false);
                AddModel(deerModel, deer[i], new Vector3(0.046f, 0.048f, 0.023f), amber);
                deer[i].localPosition = CellPosition(-1, board.map.startRow);
                deer[i].gameObject.SetActive(false);
            }
            CapturePositions();
        }

        public void SetControls(bool enabled)
        {
            release.SetInteractable(enabled);
            foreach (var fence in fences)
                fence.SetGrabEnabled(enabled);
        }

        public bool TryFindDestination(Vector3 world, out int cell)
        {
            cell = DeerXRFences.Rack;
            var point = transform.InverseTransformPoint(world);
            if (point.y < -0.02f || point.y > 0.09f)
                return false;
            if (Mathf.Abs(point.z - RackZ) < 0.045f && point.x >= -0.3f && point.x <= 0.13f)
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
            item.localPosition = cell == DeerXRFences.Rack
                ? RackPosition(fence)
                : CellPosition(cell % DeerBoard.Width, cell / DeerBoard.Width);
            item.localRotation = Quaternion.identity;
        }

        public void CapturePositions()
        {
            for (var i = 0; i < deer.Length; i++)
                previous[i] = AnimalPosition(i);
        }

        public void DrawDeer(float fraction)
        {
            for (var i = 0; i < deer.Length; i++)
            {
                var animal = board.deer[i];
                var item = deer[i];
                item.gameObject.SetActive(animal.spawned && !animal.escaped);
                item.localPosition = Vector3.Lerp(previous[i], AnimalPosition(i), fraction);
                item.localRotation = Quaternion.Euler(0f, animal.dir * 90f, 0f);
            }
        }

        private Vector3 AnimalPosition(int index)
        {
            var animal = board.deer[index];
            var cell = CellPosition(animal.x, animal.y);
            return animal.arrived ? cell + Vector3.right * ((index - 1) * .014f) : cell;
        }

        private static Vector3 CellPosition(int x, int y) => new Vector3(
            (x - (DeerBoard.Width - 1) * 0.5f) * CellSize, SurfaceY,
            BoardDepthOffset + ((DeerBoard.Height - 1) * 0.5f - y) * CellSize);

        private static Vector3 RackPosition(int index) => new Vector3(-0.25f + index * 0.082f, 0.012f, RackZ);

        private GameObject Box(string label, Vector3 position, Vector3 size, Material material, bool collider = false)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(transform, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                var shape = box.GetComponent<Collider>();
                shape.enabled = false;
                Destroy(shape);
            }
            return box;
        }

        private void AddModel(GameObject model, Transform parent, Vector3 fallbackSize, Material fallbackTint)
        {
            if (model != null)
            {
                var visual = Instantiate(model, parent);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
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
            Destroy(grass);
            Destroy(field);
            Destroy(marsh);
            Destroy(trim);
            Destroy(rock);
            Destroy(amber);
        }
    }
}

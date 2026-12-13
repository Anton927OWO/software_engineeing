using UnityEditor;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
using static XunJiYiDa.Levels.Shared.XR.Editor.XRTabletopArt;

namespace XunJiYiDa.Levels.Finale.XR.Editor
{
    internal sealed class FinaleXRDisplayArt
    {
        private static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0f, 0f);
        private static readonly Quaternion AlongX = Quaternion.Euler(0f, 0f, 90f);
        private const string JarDirectory = "Assets/Levels/Finale/XR/Art";

        internal readonly Material WoodFinish;
        internal readonly Material Brass;
        internal readonly Material Linings;

        private readonly Material pedestal;
        private readonly Material gold;
        private readonly Material clay;
        private readonly Material engraving;
        private readonly Material[] agate;

        internal FinaleXRDisplayArt(string folder)
        {
            WoodFinish = Finish(folder, "Wood", "#C2A487", smoothness: .3f, texture: Walnut);
            Linings = Finish(folder, "TableRunner", "#B4BDC3", smoothness: .12f, texture: Bookcloth);
            Brass = Finish(folder, "MatchGold", "#D0AE68", .37f, .41f);
            pedestal = Finish(folder, "Pedestal", "#263936", smoothness: .31f);
            gold = Finish(folder, "CopperGold", "#AB773A", .41f, .43f);
            clay = Finish(folder, "Clay", "#92705B", smoothness: .25f);
            engraving = Finish(folder, "Engraving", "#513E31", smoothness: .21f);
            agate = new[]
            {
                Finish(folder, "Agate", "#8C3B2A", smoothness: .51f),
                Finish(folder, "AgateHoney", "#BB744A", smoothness: .53f),
                Finish(folder, "AgateUmber", "#6F3C34", smoothness: .49f),
            };
        }

        internal GameObject Exhibit(Transform parent, int index)
        {
            var group = XRLevelPrefabBuilder.Group($"文物_{index + 1:00}", parent,
                new Vector3((index - 2.5f) * .124f, .012f, .157f));
            Rounded("展臺", group, new Vector3(0f, .001f, 0f), new Vector3(.111f, .022f, .094f), pedestal);
            Frame("展臺銅框", group, new Vector3(0f, .0125f, 0f), new Vector3(.105f, .0018f, .088f), Brass);
            Rounded("文物承托", group, new Vector3(0f, .013f, .009f), new Vector3(.077f, .006f, .049f), Linings);
            XRLevelPrefabBuilder.Label(group, new Vector3(0f, .014f, -.028f),
                new Vector2(.098f, .022f), FinaleXRController.ArtifactName(index), 16f);

            var center = new Vector3(0f, .052f, .009f);
            switch (index)
            {
                case 0: Fish(group, center); break;
                case 1: Foil(group, center); break;
                case 2: Jar(group); break;
                case 3: Spade(group, center); break;
                case 4: Disc(group, center); break;
                case 5: Beads(group, center); break;
            }
            group.gameObject.SetActive(false);
            return group.gameObject;
        }

        private void Fish(Transform group, Vector3 center)
        {
            Sphere("銅線編魚", group, center, new Vector3(.068f, .036f, .023f), gold);
            for (var index = -3; index <= 3; index++)
            {
                var scale = 1f - Mathf.Abs(index) * .13f;
                var band = Cylinder("編線紋路", group, center + Vector3.right * (index * .009f),
                    .038f * scale, .001f, AlongX, Brass);
                band.transform.localScale = Vector3.Scale(band.transform.localScale, new Vector3(1f, 1f, .65f));
            }
            foreach (var height in new[] { -1f, 1f })
            {
                var tail = Rounded("銅線尾鰭", group, center + new Vector3(.036f, height * .008f, 0f),
                    new Vector3(.024f, .008f, .01f), gold);
                tail.transform.localRotation = Quaternion.Euler(0f, 0f, height * 29f);
            }
            Sphere("魚眼飾珠", group, center + new Vector3(-.024f, .004f, -.009f),
                Vector3.one * .006f, engraving);
        }

        private void Foil(Transform group, Vector3 center)
        {
            Sphere("壓印金箔", group, center, new Vector3(.051f, .063f, .009f), gold);
            foreach (var side in new[] { -1f, 1f })
                Rounded("閉眼壓紋", group, center + new Vector3(side * .011f, .007f, -.0050f),
                    new Vector3(.012f, .0026f, .0017f), Brass);
            Sphere("鼻樑壓紋", group, center + new Vector3(0f, -.003f, -.0051f),
                new Vector3(.006f, .015f, .004f), Brass);
            Rounded("嘴部壓紋", group, center + new Vector3(0f, -.016f, -.0051f),
                new Vector3(.012f, .0024f, .0015f), Brass);
        }

        private void Jar(Transform group)
        {
            var mouth = XRLevelPrefabBuilder.Group("陶罐", group, new Vector3(0f, .016f, .012f));
            mouth.gameObject.AddComponent<MeshFilter>().sharedMesh = JarMesh();
            mouth.gameObject.AddComponent<MeshRenderer>().sharedMaterial = clay;
            for (var row = 0; row < 2; row++)
                for (var index = 0; index < 12; index++)
                {
                    var angle = (index + .5f * row) * Mathf.PI / 6;
                    var stamp = Rounded("陶罐菱形印紋", mouth,
                        new Vector3(Mathf.Cos(angle) * .030f, .026f + row * .007f, Mathf.Sin(angle) * .030f),
                        new Vector3(.0046f, .0046f, .001f), engraving);
                    stamp.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)))
                        * Quaternion.Euler(0f, 0f, 45f);
                }
        }

        private void Spade(Transform group, Vector3 center)
        {
            var spade = XRLevelPrefabBuilder.Group("木鏟", group, center);
            spade.localRotation = Quaternion.Euler(0f, 0f, -14f);
            Rounded("鏟身", spade, new Vector3(0f, -.013f, 0f), new Vector3(.039f, .046f, .012f), WoodFinish);
            Cylinder("鏟柄", spade, new Vector3(0f, .023f, .001f), .012f, .032f, Quaternion.identity, WoodFinish);
            Rounded("刃口", spade, new Vector3(0f, -.034f, 0f), new Vector3(.033f, .004f, .010f), engraving);
        }

        private void Disc(Transform group, Vector3 center)
        {
            Cylinder("圓形雕板", group, center, .064f, .008f, AlongZ, WoodFinish);
            Cylinder("雕紋底", group, center + Vector3.back * .0043f, .052f, .0013f, AlongZ, engraving);
            Cylinder("浮雕面", group, center + Vector3.back * .0051f, .045f, .0011f, AlongZ, WoodFinish);
            for (var index = 0; index < 8; index++)
            {
                var angle = index * Mathf.PI / 4;
                var piece = Rounded("放射雕紋", group, center + new Vector3(Mathf.Cos(angle) * .012f,
                    Mathf.Sin(angle) * .012f, -.006f), new Vector3(.015f, .0025f, .001f), engraving);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            }
        }

        private void Beads(Transform group, Vector3 center)
        {
            for (var index = 0; index < 5; index++)
            {
                var angle = (index - 2) * .55f;
                var position = center + new Vector3(Mathf.Sin(angle) * .030f, -.022f + (1f - Mathf.Cos(angle)) * .017f, 0f);
                Sphere("瑪瑙珠", group, position, new Vector3(.013f, .016f, .013f), agate[index % agate.Length]);
                Sphere("穿孔", group, position + Vector3.back * .0062f, Vector3.one * .0031f, engraving);
            }
        }

        private static void Sphere(string name, Transform parent, Vector3 center, Vector3 size, Material material)
            => CreatePrimitive(PrimitiveType.Sphere, name, parent, center, size, material, keepCollider: false);

        private static Mesh JarMesh()
        {
            const string path = JarDirectory + "/JarProfile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
                return existing;

            // 由底往上繞一圈，過罐口再繞回內底，保留可見的罐口深度。
            var profile = new[]
            {
                new Vector2(.001f, 0f), new Vector2(.019f, 0f), new Vector2(.023f, .004f),
                new Vector2(.029f, .013f), new Vector2(.032f, .024f), new Vector2(.031f, .033f),
                new Vector2(.027f, .042f), new Vector2(.021f, .048f), new Vector2(.020f, .055f),
                new Vector2(.023f, .057f), new Vector2(.022f, .061f), new Vector2(.0175f, .061f),
                new Vector2(.016f, .055f), new Vector2(.019f, .047f), new Vector2(.024f, .040f),
                new Vector2(.027f, .023f), new Vector2(.021f, .009f), new Vector2(.001f, .006f)
            };
            const int sides = 28;
            var vertices = new Vector3[profile.Length * sides];
            var indices = new int[(profile.Length - 1) * sides * 6];
            for (var layer = 0; layer < profile.Length; layer++)
                for (var side = 0; side < sides; side++)
                {
                    var angle = side * (2f * Mathf.PI / sides);
                    var v = layer * sides + side;
                    vertices[v] = new Vector3(Mathf.Cos(angle) * profile[layer].x, profile[layer].y,
                        Mathf.Sin(angle) * profile[layer].x);
                    if (layer == profile.Length - 1)
                        continue;
                    var next = layer * sides + (side + 1) % sides;
                    var t = v * 6;
                    indices[t] = v;
                    indices[t + 1] = v + sides;
                    indices[t + 2] = next;
                    indices[t + 3] = next;
                    indices[t + 4] = v + sides;
                    indices[t + 5] = next + sides;
                }

            var mesh = new Mesh { name = "JarProfile", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EnsureFolder(JarDirectory);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}

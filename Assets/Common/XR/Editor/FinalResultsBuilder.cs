using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace TrackingNIU.XR.Editor
{
    /// <summary>建立 Map_XR 的總結算演出：稱號牌、文物展示座與紙花。</summary>
    static class FinalResultsBuilder
    {
        const string Folder = "Assets/Common/XR/Materials/Results";
        const string SoundFolder = "Assets/Common/audio/kenney_interface-sounds/Audio/";

        // 順序和 ScoreCalculator 的稱號相同，由高到低。
        static readonly (string name, string plate, string text, float metallic, int confetti)[] s_ranks =
        {
            ("Guardian", "#D9A52E", "#4A2A08", .55f, 110),
            ("Explorer", "#A63D2F", "#FFF1D2", .1f, 60),
            ("Seeker", "#2F7A6B", "#F3FBE8", .1f, 30),
            ("Newcomer", "#4C6A8A", "#F4F7FB", .1f, 12),
        };

        // 幾何印紋陶罐沿用考古小隊與終章的陶片模型。
        static readonly (ArtifactId id, string model)[] s_artifacts =
        {
            (ArtifactId.GoldenCarp, "GoldenCarpWeave"), (ArtifactId.GoldFoil, "DigGoldFoil3D"),
            (ArtifactId.PotteryJar, "DigPotteryFragment3D"), (ArtifactId.WoodenDisc, "WoodenDiscCarved"),
            (ArtifactId.AgateBead, "DigAgateBead3D"),
        };

        public static FinalResultsShow Create(Transform parent)
        {
            var root = new GameObject("FinalResults");
            root.transform.SetParent(parent, false);
            var show = root.AddComponent<FinalResultsShow>();
            var font = LoadFont();

            // 稱號牌：立在面板前方，略微後仰。
            var plaque = new GameObject("Plaque").transform;
            plaque.SetParent(root.transform, false);
            plaque.localPosition = new Vector3(0f, .125f, .17f);
            plaque.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var trim = Finish("PlaqueTrim", "#E8C46A", .5f, .5f);
            CreateBox("Trim", plaque, new Vector3(0f, 0f, .004f), new Vector3(.50f, .094f, .010f), trim, keepCollider: false);
            var plates = s_ranks.Select(rank => Finish("Plaque" + rank.name, rank.plate, rank.metallic, .45f)).ToArray();
            var plate = CreateBox("Plate", plaque, Vector3.zero, new Vector3(.484f, .078f, .012f), plates[0], keepCollider: false);
            foreach (var side in new[] { -1f, 1f })
            {
                var stud = CreatePrimitive(PrimitiveType.Sphere, "Stud", plaque, new Vector3(side * .222f, 0f, -.006f), new Vector3(.014f, .014f, .008f), trim, false);
                stud.name = side < 0 ? "Stud_L" : "Stud_R";
            }
            var title = Text("Title", plaque, font, .036f, new Vector3(0f, 0f, -.0075f));

            // 展示座範本。
            var stand = new GameObject("Stand");
            stand.transform.SetParent(root.transform, false);
            stand.transform.localPosition = new Vector3(0f, 0f, -.03f);
            var wood = Finish("StandWood", "#5B3E2B", 0f, .3f);
            CreatePrimitive(PrimitiveType.Cylinder, "Base", stand.transform, new Vector3(0f, .010f, 0f), new Vector3(.17f, .010f, .17f), wood, false);
            CreatePrimitive(PrimitiveType.Cylinder, "Trim", stand.transform, new Vector3(0f, .021f, 0f), new Vector3(.155f, .0015f, .155f), trim, false);
            var mount = new GameObject("Mount").transform;
            mount.SetParent(stand.transform, false);
            mount.localPosition = new Vector3(0f, .088f, .012f);
            mount.localRotation = Quaternion.Euler(-68f, 0f, 0f);
            mount.localScale = Vector3.one * 1.1f;
            // 名牌斜靠在底座前緣，低頭看得到。
            var sign = new GameObject("Sign").transform;
            sign.SetParent(stand.transform, false);
            sign.localPosition = new Vector3(0f, .022f, -.088f);
            sign.localRotation = Quaternion.Euler(40f, 0f, 0f);
            CreateBox("SignPlate", sign, Vector3.zero, new Vector3(.15f, .032f, .004f), Finish("StandSign", "#2E211A", 0f, .25f), keepCollider: false);
            var label = Text("Name", sign, font, .0205f, new Vector3(0f, 0f, -.003f));
            label.color = new Color32(255, 246, 222, 255);

            var sfx = root.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = .5f;

            SetRef(show, "plaque", plaque);
            SetRef(show, "plaqueText", title);
            SetRef(show, "plaquePlate", plate.GetComponent<Renderer>());
            SetRef(show, "standTemplate", stand);
            SetRef(show, "confettiMesh", QuadMesh());
            SetRefs(show, "confettiMaterials", new Object[]
            {
                Paper("ConfettiGold", "#F2C14E"), Paper("ConfettiRed", "#D9513C"), Paper("ConfettiGreen", "#5BA86B"), Paper("ConfettiBlue", "#4C8FD0")
            });
            SetRef(show, "sfx", sfx);
            SetRef(show, "tickClip", Clip("tick_002"));
            SetRef(show, "rowClip", Clip("select_002"));
            SetRef(show, "rankClip", Clip("confirmation_002"));
            SetRef(show, "standClip", Clip("maximize_006"));
            SetRefs(show, "artifactModels", s_artifacts.Select(artifact =>
                (Object)AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedModelUtility.ArtifactFolder + artifact.model + ".prefab")).ToArray());

            var data = new SerializedObject(show);
            var ids = data.FindProperty("artifactIds");
            ids.arraySize = s_artifacts.Length;
            for (var i = 0; i < s_artifacts.Length; i++)
                ids.GetArrayElementAtIndex(i).intValue = (int)s_artifacts[i].id;
            var ranks = data.FindProperty("ranks");
            ranks.arraySize = s_ranks.Length;
            for (var i = 0; i < s_ranks.Length; i++)
            {
                var rank = ranks.GetArrayElementAtIndex(i);
                rank.FindPropertyRelative("plate").objectReferenceValue = plates[i];
                rank.FindPropertyRelative("text").colorValue = Hex(s_ranks[i].text);
                rank.FindPropertyRelative("confetti").intValue = s_ranks[i].confetti;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return show;
        }

        static Material Finish(string name, string hex, float metallic, float smoothness)
        {
            EnsureFolder(Folder);
            var material = GetOrCreateMaterial($"{Folder}/{name}.mat", Hex(hex));
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>紙花兩面都看得到。</summary>
        static Material Paper(string name, string hex)
        {
            var material = Finish(name, hex, 0f, .2f);
            material.SetFloat("_Cull", 0f);
            material.enableInstancing = true;
            return material;
        }

        static Mesh QuadMesh()
        {
            const string path = Folder + "/ConfettiQuad.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;
            mesh = new Mesh
            {
                name = "ConfettiQuad",
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) },
                normals = Enumerable.Repeat(Vector3.back, 4).ToArray(),
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static TextMeshPro Text(string name, Transform parent, TMP_FontAsset font, float size, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * .01f;   // TMP 在公釐尺寸下精度不足，用公分排版再縮小
            var label = go.AddComponent<TextMeshPro>();
            label.font = font;
            label.fontSize = size * 1000f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(46f, 8f);
            label.rectTransform.anchoredPosition3D = position;
            return label;
        }

        static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundFolder + name + ".ogg");
            if (clip == null)
                Debug.LogWarning($"[MR 建置] 找不到音效 {name}");
            return clip;
        }
    }
}

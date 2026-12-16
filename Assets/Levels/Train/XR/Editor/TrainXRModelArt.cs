using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
using static XunJiYiDa.Levels.Shared.XR.Editor.XRTabletopArt;

namespace XunJiYiDa.Levels.Train.XR.Editor
{
    /// <summary>縮尺蒸汽機車與木造客車的顯示模型。互動範圍由場景建置器設定。</summary>
    internal sealed class TrainXRModelArt
    {
        private static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0f, 0f);

        internal readonly Material WalnutFinish;
        internal readonly Material Brass;

        private readonly Material iron;
        private readonly Material glass;
        private readonly Material roof;
        private readonly Material coach;
        private readonly Material plate;
        private readonly string artFolder;
        private readonly Dictionary<string, (Mesh Mesh, Material[] Materials)> models = new();

        internal TrainXRModelArt(string folder)
        {
            artFolder = folder + "/Art";
            WalnutFinish = Finish(folder, "Walnut", "#CCB9A0", smoothness: .32f, texture: Walnut);
            Brass = Finish(folder, "Brass", "#B19664", .36f, .36f);
            iron = Finish(folder, "Track", "#494C4C", .37f, .42f);
            glass = Finish(folder, "WindowGlass", "#193038", .13f, .61f);
            roof = Finish(folder, "Roof", "#242925", .22f, .35f);
            coach = Finish(folder, "Carriage", "#77533E", smoothness: .38f);
            plate = Finish(folder, "Option", "#233B35", smoothness: .32f);
        }

        internal void Rails(Transform root, float trackZ)
        {
            Rounded("路基", root, new Vector3(0f, .010f, trackZ), new Vector3(.96f, .014f, .152f), roof);
            for (var i = -9; i <= 9; i++)
                Rounded("枕木", root, new Vector3(i * .05f, .0175f, trackZ),
                    new Vector3(.023f, .007f, .127f), WalnutFinish);
            foreach (var side in new[] { -.040f, .040f })
            {
                Rounded("鋼軌軌腰", root, new Vector3(0f, .023f, trackZ + side),
                    new Vector3(.947f, .008f, .008f), iron);
                Rounded("鋼軌軌頭", root, new Vector3(0f, .027f, trackZ + side),
                    new Vector3(.949f, .004f, .011f), iron);
            }
        }

        internal static void Locomotive(Transform model)
        {
            // 加寬至既有軌距，車輪底面維持在 .029 公尺高的軌頭。
            model.localScale = new Vector3(1f, 1f, 1.75f);
            PlaceSharedModel("Assets/Art3D/Props/Locomotive.fbx", model,
                new Vector3(0f, -.029f, 0f), new Vector3(.124f, .088f, .076f), Quaternion.Euler(0f, 90f, 0f));
        }

        internal void Carriage(Transform model, Vector3 size, bool answer)
        {
            Rounded("木造車身", model, new Vector3(0f, -.002f, 0f), size, coach);
            Rounded("車底", model, new Vector3(0f, -.019f, 0f),
                new Vector3(size.x * .94f, .009f, size.z * .92f), iron);
            Rounded("拱頂", model, new Vector3(0f, size.y * .33f, 0f),
                new Vector3(size.x * 1.015f, .012f, size.z * 1.035f), roof);

            foreach (var side in new[] { -1f, 1f })
            {
                var z = side * size.z * .505f;
                Rounded("窗框長帶", model, new Vector3(0f, .002f, z),
                    new Vector3(size.x * .83f, .017f, .0015f), Brass);
                for (var index = -1; index <= 1; index++)
                    Rounded("客車玻璃", model, new Vector3(index * size.x * .265f, .002f, z + side * .0010f),
                        new Vector3(size.x * .233f, .013f, .0015f), glass);
                Rounded("腰線", model, new Vector3(0f, -.011f, z), new Vector3(size.x * .91f, .002f, .002f), Brass);
            }
            WheelSets(model, size.x, size.z * .91f, -.018f, answer ? .022f : .019f);
            if (answer)
            {
                Rounded("答案鑲嵌板", model, new Vector3(0f, .0192f, 0f),
                    new Vector3(size.x * .93f, .0022f, size.z * .88f), plate);
                Frame("答案鑲嵌銅框", model, new Vector3(0f, .0205f, 0f),
                    new Vector3(size.x * .93f, .0010f, size.z * .88f), Brass);
            }
            Bake(model, answer ? "AnswerCoach" : "PassengerCoach");
        }

        internal void AnswerRest(Transform root, Vector3 position)
        {
            Rounded("車廂停靠座", root, position, new Vector3(.218f, .010f, .109f), WalnutFinish);
            Frame("車廂停靠座細框", root, position + Vector3.up * .0055f, new Vector3(.214f, .0012f, .105f), Brass);
        }

        internal void Coupling(Transform root, Vector3 target)
        {
            Rounded("掛接臺底座", root, target, new Vector3(.223f, .021f, .100f), iron);
            Rounded("掛接臺內襯", root, target + Vector3.up * .011f, new Vector3(.216f, .003f, .093f), plate);
            Frame("掛接臺黃銅框", root, target + Vector3.up * .0125f, new Vector3(.216f, .002f, .093f), Brass);
        }

        // 每種車型共用模型，在同一個網格中按材質分組，以減少每節車廂的繪製次數。
        private void Bake(Transform model, string name)
        {
            var pieces = model.GetComponentsInChildren<MeshFilter>();
            if (!models.TryGetValue(name, out var baked))
            {
                var groups = pieces.GroupBy(piece => piece.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
                var sections = new CombineInstance[groups.Length];
                for (var index = 0; index < groups.Length; index++)
                {
                    var section = new Mesh();
                    section.CombineMeshes(groups[index].Select(piece => new CombineInstance
                    {
                        mesh = piece.sharedMesh,
                        transform = model.worldToLocalMatrix * piece.transform.localToWorldMatrix
                    }).ToArray());
                    sections[index] = new CombineInstance { mesh = section };
                }

                var mesh = new Mesh { name = name };
                mesh.CombineMeshes(sections, mergeSubMeshes: false, useMatrices: false);
                foreach (var section in sections)
                    Object.DestroyImmediate(section.mesh);
                EnsureFolder(artFolder);
                var path = $"{artFolder}/{name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null)
                    AssetDatabase.CreateAsset(mesh, path);
                else
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(mesh);
                    mesh = existing;
                }
                baked = (mesh, groups.Select(group => group.Key).ToArray());
                models.Add(name, baked);
            }

            foreach (var piece in pieces)
                Object.DestroyImmediate(piece.gameObject);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh = baked.Mesh;
            model.gameObject.AddComponent<MeshRenderer>().sharedMaterials = baked.Materials;
        }

        private void WheelSets(Transform model, float length, float width, float y, float diameter)
        {
            foreach (var axle in new[] { -.31f, .31f })
            {
                var x = axle * length;
                Cylinder("車軸", model, new Vector3(x, y, 0f), .005f, width, AlongZ, iron);
                foreach (var side in new[] { -1f, 1f })
                {
                    var z = width * side * .56f;
                    Cylinder("輪胎", model, new Vector3(x, y, z), diameter, .007f, AlongZ, roof);
                    Cylinder("輪轂", model, new Vector3(x, y, z + side * .0037f),
                        diameter * .62f, .002f, AlongZ, iron);
                }
            }
        }
    }
}

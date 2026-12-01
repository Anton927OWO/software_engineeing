using System.Linq;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Train.XR.Editor
{
    public static class TrainXRSceneBuilder
    {
        private const string Folder = "Assets/Levels/Train/XR";

        [MenuItem("尋跡宜大/MR 原型/關卡/知識列車", priority = 24)]
        public static void Build()
        {
            if (!TryNewScene(out var scene))
                return;

            var root = CreateLevelRoot(new Vector2(1f, 0.6f));
            var controller = XRLevelPrefabBuilder.AddController<TrainXRController>(root, LevelId.Train);
            var locomotive = Material("Engine", "#427A75");
            var roof = Material("Roof", "#223D4B");
            var option = Material("Option", "#3E536E");
            var earned = Material("Carriage", "#BD9255");
            var rail = Material("Track", "#493E35");

            var train = XRLevelPrefabBuilder.Group("列車", root.transform, new Vector3(0f, 0f, 0.092f));
            CreateBox("月臺", root.transform, new Vector3(0f, 0.005f, 0.089f),
                new Vector3(0.96f, 0.01f, 0.235f), roof, false);
            foreach (var offset in new[] { -0.046f, 0.046f })
                CreateBox("鋼軌", root.transform, new Vector3(0f, 0.014f, 0.09f + offset),
                    new Vector3(0.94f, 0.009f, 0.012f), rail, false);

            var engine = XRLevelPrefabBuilder.Group("車頭", train, new Vector3(-0.296f, 0.04f, 0f));
            BuildCarBody(engine, new Vector3(0.10f, 0.04f, 0.085f), locomotive, roof);
            CreateBox("車頂", engine, new Vector3(-0.021f, 0.037f, 0f),
                new Vector3(0.054f, 0.026f, 0.081f), roof, false);
            var carriages = new GameObject[TrainRound.TargetCarriages];
            for (var index = 0; index < carriages.Length; index++)
            {
                var car = XRLevelPrefabBuilder.Group("完成車廂_" + (index + 1), train,
                    new Vector3(-0.173f + index * 0.105f, 0.037f, 0f));
                BuildCarBody(car, new Vector3(0.088f, 0.035f, 0.079f), earned, roof);
                car.gameObject.SetActive(false);
                carriages[index] = car.gameObject;
            }

            var socket = XRLevelPrefabBuilder.Group("掛接槽", root.transform, new Vector3(0.324f, 0.044f, -0.026f));
            CreateBox("掛接臺", root.transform, new Vector3(0.324f, 0.018f, -0.026f),
                new Vector3(0.223f, 0.02f, 0.10f), locomotive, false);
            XRLevelPrefabBuilder.Label(root.transform, new Vector3(0.324f, 0.029f, -0.026f),
                new Vector2(0.18f, 0.04f), "把答案車廂放這裡", 20f);
            var coupling = MakeSocket(socket.gameObject, 0.075f, null, false, false, socket);

            var choices = new XRGrabbable[3];
            var labels = new TextMeshPro[choices.Length];
            for (var index = 0; index < choices.Length; index++)
            {
                var choice = XRLevelPrefabBuilder.Group("答案車廂_" + (index + 1), root.transform,
                    new Vector3((index - 1) * 0.247f, 0.045f, -0.179f));
                var collider = choice.gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(0.217f, 0.051f, 0.105f);
                BuildCarBody(choice, new Vector3(0.212f, 0.04f, 0.1f), option, roof);
                labels[index] = XRLevelPrefabBuilder.Label(choice, new Vector3(0f, 0.021f, 0f),
                    new Vector2(0.197f, 0.092f), "", 24f);
                choices[index] = MakeGrabbable(choice.gameObject, $"option-{index}");
            }

            SetRef(controller, "trainDisplay", train);
            SetRef(controller, "questionBank", AssetDatabase.LoadAssetAtPath<TrainQuestionBank>("Assets/Levels/Train/Data/TrainQuestions.asset"));
            SetRef(controller, "coupling", coupling);
            SetRefs(controller, "choices", choices.Cast<Object>().ToArray());
            SetRefs(controller, "labels", labels.Cast<Object>().ToArray());
            SetRefs(controller, "earnedCarriages", carriages.Cast<Object>().ToArray());
            SaveScene(scene, Folder + "/L_Train_XR.unity", addToBuild: false);
            AssetDatabase.SaveAssets();
        }

        private static void BuildCarBody(Transform parent, Vector3 size, Material body, Material wheels)
        {
            CreateBox("車身", parent, Vector3.zero, size, body, false);
            foreach (var offset in new[] { -0.31f, 0.31f })
                CreateBox("輪架", parent, new Vector3(size.x * offset, -size.y * 0.59f, 0f),
                    new Vector3(0.018f, 0.017f, size.z * 1.05f), wheels, false);
        }

        private static Material Material(string name, string color)
            => GetOrCreateMaterial(Folder + "/Materials/" + name + ".mat", Hex(color));
    }
}

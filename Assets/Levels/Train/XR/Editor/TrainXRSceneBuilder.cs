using System.Linq;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using TrackingNIU.XR.Editor;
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
            var art = new TrainXRModelArt(Folder);
            XRTabletopArt.Table(root.transform, art.WalnutFinish, art.Brass);
            const float trackZ = .092f;
            var train = XRLevelPrefabBuilder.Group("列車", root.transform, new Vector3(0f, 0f, trackZ));
            art.Rails(root.transform, trackZ);

            var engine = XRLevelPrefabBuilder.Group("車頭", train, new Vector3(-.296f, .058f, 0f));
            TrainXRModelArt.Locomotive(engine);
            var carriages = new GameObject[TrainRound.TargetCarriages];
            for (var index = 0; index < carriages.Length; index++)
            {
                var car = XRLevelPrefabBuilder.Group("完成車廂_" + (index + 1), train,
                    new Vector3(-0.173f + index * 0.105f, .057f, 0f));
                art.Carriage(car, new Vector3(.088f, .035f, .072f), answer: false);
                car.gameObject.SetActive(false);
                carriages[index] = car.gameObject;
            }

            var socket = XRLevelPrefabBuilder.Group("掛接槽", root.transform, new Vector3(0.324f, 0.044f, -0.026f));
            art.Coupling(root.transform, new Vector3(.324f, .018f, -.026f));
            XRLevelPrefabBuilder.Label(root.transform, new Vector3(.324f, .032f, -.026f),
                new Vector2(0.18f, 0.04f), "把答案車廂放這裡", 20f);
            var coupling = MakeSocket(socket.gameObject, 0.075f, null, false, false, socket);

            var choices = new XRGrabbable[3];
            var labels = new TextMeshPro[choices.Length];
            for (var index = 0; index < choices.Length; index++)
            {
                var choicePosition = new Vector3((index - 1) * .247f, .045f, -.179f);
                art.AnswerRest(root.transform, new Vector3(choicePosition.x, .0095f, choicePosition.z));
                var choice = XRLevelPrefabBuilder.Group("答案車廂_" + (index + 1), root.transform, choicePosition);
                var collider = choice.gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(0.217f, 0.051f, 0.105f);
                art.Carriage(choice, new Vector3(.208f, .04f, .096f), answer: true);
                labels[index] = XRLevelPrefabBuilder.Label(choice, new Vector3(0f, .022f, 0f),
                    new Vector2(.169f, .069f), "", 24f);
                choices[index] = MakeGrabbable(choice.gameObject, $"option-{index}");
            }

            SetRef(controller, "trainDisplay", train);
            SetRef(controller, "questionBank", AssetDatabase.LoadAssetAtPath<TrainQuestionBank>("Assets/Levels/Train/Data/TrainQuestions.asset"));
            SetRef(controller, "coupling", coupling);
            SetRefs(controller, "choices", choices.Cast<Object>().ToArray());
            SetRefs(controller, "labels", labels.Cast<Object>().ToArray());
            SetRefs(controller, "earnedCarriages", carriages.Cast<Object>().ToArray());
            SetRef(controller, "exhibit", ArtifactExhibitBuilder.Create(root.transform,
                new[] { AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedModelUtility.ArtifactFolder + "DigAgateBead3D.prefab") },
                Folder + "/Materials"));
            AddMusic(root.transform, "Spring Spring - The Rainbow Train.ogg", .15f);
            SaveScene(scene, Folder + "/L_Train_XR.unity", addToBuild: false);
            AssetDatabase.SaveAssets();
        }

    }
}

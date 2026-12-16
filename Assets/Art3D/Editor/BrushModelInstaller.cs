using System.Linq;
using UnityEditor;
using UnityEngine;
using TrackingNIU.XR;

namespace TrackingNIU.Art3D.Editor
{
    internal static class BrushModelInstaller
    {
        // 在合併考古關卡後，由場景擁有者套用。只更新外觀插槽。
        [MenuItem("尋跡宜大/MR 原型/素材/套用寫實刷到選取的考古刷子")]
        private static void Install()
        {
            var chosen = Selection.activeGameObject;
            var brush = chosen == null ? null : chosen.GetComponentInParent<BrushTool>();
            var slot = brush == null ? null : brush.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(c => c != null && c.GetType().FullName == "XunJiYiDa.Levels.Dig.XR.DigModelSlot");
            if (slot == null || !slot.gameObject.scene.IsValid() || EditorApplication.isPlaying)
            {
                Debug.LogWarning("請在編輯模式選取考古場景中的 DigBrush。");
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art3D/Props/Brush.fbx");
            var markers = model.GetComponentsInChildren<Transform>(true);
            Vector3 LocalPoint(string name) =>
                model.transform.InverseTransformPoint(markers.Single(t => t.name == name).position);

            var contact = LocalPoint("BristleContact");
            var handle = LocalPoint("HandleEnd");
            var up = LocalPoint("FaceUp") - contact;
            var length = Vector3.ProjectOnPlane(contact - handle, up).magnitude;
            var rotation = Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(contact - handle, up), up));
            var scale = .195f / length;
            var settings = new SerializedObject(slot);
            settings.FindProperty("modelPrefab").objectReferenceValue = model;
            settings.FindProperty("autoFit").boolValue = false;
            settings.FindProperty("modelScale").vector3Value = Vector3.one * scale;
            settings.FindProperty("modelRotation").vector3Value = rotation.eulerAngles;
            settings.FindProperty("modelOffset").vector3Value =
                slot.transform.InverseTransformPoint(brush.Tip.position) - rotation * (contact * scale);
            settings.ApplyModifiedProperties();
            Debug.Log("已將刷毛對準既有接觸點。儲存場景後進入 Play 驗收。", slot);
        }
    }
}

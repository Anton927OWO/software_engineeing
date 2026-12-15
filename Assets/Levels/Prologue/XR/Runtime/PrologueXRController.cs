using System;
using System.Collections;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Prologue.XR
{
    /// <summary>
    /// 序章 MR 版：桌上的立體校園地圖藏了三本書，順序不限。
    /// 故事 → 玩法說明 → 開始 → 地圖出現 → 碰地點讀知識卡 → 書出現在地點上 → 收進「知識之林」的書箱。
    /// 序章不計時、不計分，同時是「選取＋抓取＋放入」的教學關。
    /// </summary>
    public sealed class PrologueXRController : MonoBehaviour
    {
        [SerializeField] CampusLandmark[] landmarks = Array.Empty<CampusLandmark>();
        [SerializeField] XRSnapSocket bookBox;

        [SerializeField, Tooltip("書放進書箱後停的位置，依收集順序")]
        Transform[] boxSlots = Array.Empty<Transform>();

        [SerializeField, Tooltip("按開始後從桌面升起的地圖模型")]
        Transform mapModel;
        [SerializeField, Min(0.05f)] float mapRiseSeconds = 0.8f;

        [SerializeField, Tooltip("面板底邊在桌面上的位置（桌面座標），要在地圖後方")]
        Vector3 panelPosition = new Vector3(0f, 0.13f, 0.34f);

        [Header("音效（可留空）")]
        [SerializeField] AudioSource sfx;
        [SerializeField] AudioClip clickClip;
        [SerializeField] AudioClip correctClip;
        [SerializeField] AudioClip completeClip;

        BookSearchRule _rule;
        WorldPanel _panel;
        bool _playing;
        bool _cardOpen;

        void Start()
        {
            _rule = new BookSearchRule(Array.ConvertAll(landmarks, l => l.Book.ItemId));
            foreach (var landmark in landmarks)
            {
                landmark.Book.gameObject.SetActive(false);
                landmark.SetSelectable(false);
                landmark.Selected += OpenCard;
            }
            bookBox.Validator = item => _rule.CanCollect(item.ItemId);
            bookBox.Accepted += OnAccepted;

            _panel = WorldPanel.Create(transform, panelPosition);
            ShowStory();
        }

        void OnDestroy()
        {
            foreach (var landmark in landmarks)
            {
                if (landmark != null)
                    landmark.Selected -= OpenCard;
            }
            if (bookBox != null)
                bookBox.Accepted -= OnAccepted;
        }

        // 面板一行約 23 個字。每行寫到標點處就換行，並控制在 21 字內，避免自動斷行留下孤字。
        void ShowStory()
        {
            var context = LevelSession.Current;
            Page(context != null ? context.DisplayName : "序章：知識之林尋書",
                "記錄宜蘭故事的三本書，被風吹散到校園各處。\n把書找回來，一起認識宜大的百年故事！",
                "下一步", ShowInstructions);
        }

        void ShowInstructions()
        {
            Play(clickClip);
            Page("遊戲說明",
                "<align=left><margin-left=60>1. 碰一下跳動的圖釘，閱讀知識卡\n" +
                "2. 用握把鍵抓起書，放進「知識之林」書箱\n3. 收齊三本書就完成，順序不限",
                "開始", BeginPlay);
        }

        void BeginPlay()
        {
            if (_playing)
                return;
            _playing = true;
            Play(clickClip);
            XRLevelRoot.ShowCurrentContent();
            StartCoroutine(RaiseMap());
        }

        IEnumerator RaiseMap()
        {
            Page("校園地圖展開中", "");
            for (var t = 0f; t < 1f; t += Time.deltaTime / mapRiseSeconds)
            {
                mapModel.localScale = new Vector3(1f, Mathf.SmoothStep(0.02f, 1f, t), 1f);
                yield return null;
            }
            mapModel.localScale = Vector3.one;
            ShowProgress();
        }

        void OpenCard(CampusLandmark landmark)
        {
            if (!_playing)
                return;
            SetLandmarksSelectable(false);
            Play(clickClip);
            Page($"{landmark.DisplayName}｜{landmark.CardTitle}", landmark.CardBody, "收下書本", () => CloseCard(landmark));
        }

        void CloseCard(CampusLandmark landmark)
        {
            if (!_rule.TryFind(landmark.Book.ItemId))
                return;
            Play(clickClip);
            landmark.RevealBook();
            ShowProgress();
        }

        void OnAccepted(XRSnapSocket socket, XRGrabbable item)
        {
            if (!_rule.TryCollect(item.ItemId))
                return;

            item.LockAt(boxSlots[_rule.Collected - 1]);
            Array.Find(landmarks, l => l.Book == item).MarkCollected();
            Haptics.Play(item.LastHolder, HapticPreset.Correct);
            Play(correctClip);

            if (_rule.IsComplete)
                Complete();
            else if (!_cardOpen)
                ShowProgress();
        }

        /// <summary>顯示進度與下一步，並開放還沒探索的地點。</summary>
        void ShowProgress()
        {
            SetLandmarksSelectable(true);
            var waiting = Array.FindAll(landmarks, l => _rule.CanCollect(l.Book.ItemId));
            var hint = waiting.Length > 0
                ? $"把{string.Join("、", Array.ConvertAll(waiting, l => l.ColoredBookName))}的書放進「知識之林」書箱。"
                : "碰一下跳動的圖釘，或瞄準後按握把鍵。";
            Page($"收集書本 {_rule.Collected} / {_rule.Total}", hint);
        }

        void SetLandmarksSelectable(bool value)
        {
            _cardOpen = !value;
            foreach (var landmark in landmarks)
                landmark.SetSelectable(value);
        }

        void Complete()
        {
            _playing = false;
            SetLandmarksSelectable(false);
            Play(completeClip);
            Haptics.PlayBoth(HapticPreset.Correct);

            if (LevelSession.IsActive)
                LevelSession.Report(new LevelResult { Cleared = true });

            Page("三本書都找齊了！",
                "你認識了宜大、噶瑪蘭族與校園遺址的故事。\n接下來前往圖資館，找回更多文物！",
                "繼續", Continue);
        }

        void Continue()
        {
            Play(clickClip);
            if (LevelSession.IsActive && LevelSession.HasReported)
                LevelSession.Exit();
        }

        void Page(string title, string body, string button = null, Action onClick = null)
        {
            _panel.SetText(title, body);
            _panel.ClearButtons();
            if (button != null)
                _panel.AddButton(button, onClick);
        }

        void Play(AudioClip clip)
        {
            if (sfx != null && clip != null)
                sfx.PlayOneShot(clip);
        }
    }
}

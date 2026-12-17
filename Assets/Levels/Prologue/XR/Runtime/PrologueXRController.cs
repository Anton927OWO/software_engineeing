using System;
using System.Collections;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Prologue.XR
{
    /// <summary>
    /// 序章 MR 版：桌上的立體校園地圖藏了三本書，順序不限。
    /// 故事 → 玩法說明 → 開始 → 地圖出現 → 碰地點，書跳出來翻開 → 讀完按按鈕，書飛回「知識之林」的書箱。
    /// 序章不計時、不計分。抓取的教學由各關自己的操作說明負責。
    /// </summary>
    public sealed class PrologueXRController : MonoBehaviour
    {
        [SerializeField] CampusLandmark[] landmarks = Array.Empty<CampusLandmark>();
        [SerializeField, Tooltip("「知識之林」的書箱，書飛進去時會輕輕彈一下")]
        Transform bookBox;

        [SerializeField, Tooltip("書飛進書箱後停的位置，依收集順序")]
        Transform[] boxSlots = Array.Empty<Transform>();

        [SerializeField, Tooltip("按開始後從桌面升起的地圖模型")]
        Transform mapModel;
        [SerializeField, Min(0.05f)] float mapRiseSeconds = 0.8f;

        [SerializeField, Tooltip("面板底邊在桌面上的位置（桌面座標），要在地圖後方")]
        Vector3 panelPosition = new Vector3(0f, 0.13f, 0.34f);

        [Header("閱讀故事書（桌面座標）")]
        [SerializeField, Tooltip("翻開後書背中央的位置")]
        Vector3 readingPosition = new Vector3(0f, 0.35f, 0.08f);
        [SerializeField, Tooltip("閱讀時按鈕相對書背中央的位置，緊貼書的下緣，才不會擋到地圖")]
        Vector3 readingButtonOffset = new Vector3(0f, -0.244f, -0.02f);
        [SerializeField, Range(0.4f, 1f)] float readingButtonScale = 0.62f;

        [Header("音效（可留空）")]
        [SerializeField] AudioSource sfx;
        [SerializeField] AudioClip clickClip;
        [SerializeField] AudioClip correctClip;
        [SerializeField] AudioClip completeClip;
        [SerializeField] AudioClip openClip;
        [SerializeField] AudioClip closeClip;

        BookSearchRule _rule;
        WorldPanel _panel;
        Vector3 _panelScale;
        bool _playing;

        void Start()
        {
            _rule = new BookSearchRule(Array.ConvertAll(landmarks, l => l.Book.BookId));
            foreach (var landmark in landmarks)
            {
                landmark.Book.gameObject.SetActive(false);
                landmark.SetSelectable(false);
                landmark.Selected += OpenBook;
            }

            _panel = WorldPanel.Create(transform, panelPosition);
            _panelScale = _panel.transform.localScale;
            ShowStory();
        }

        void OnDestroy()
        {
            foreach (var landmark in landmarks)
            {
                if (landmark != null)
                    landmark.Selected -= OpenBook;
            }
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
                "<align=left><margin-left=60>1. 碰一下跳動的圖釘，翻開故事書\n" +
                "2. 讀完按按鈕，書就飛回「知識之林」\n3. 收齊三本書就完成，順序不限",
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

        void OpenBook(CampusLandmark landmark)
        {
            if (!_playing || !_rule.TryFind(landmark.Book.BookId))
                return;
            SetLandmarksSelectable(false);
            landmark.HidePin();
            StartCoroutine(Read(landmark));
        }

        /// <summary>書跳出來翻開 → 內容浮現 → 玩家按按鈕 → 飛回書箱。</summary>
        IEnumerator Read(CampusLandmark landmark)
        {
            var book = landmark.Book;
            Play(openClip);
            _panel.Hide();
            var reading = ReadingPose();
            var opening = StartCoroutine(book.OpenAt(landmark.BookStart, reading));
            yield return new WaitForSeconds(1.2f);

            // 已經讀過或讀得快的人，可以不等文字一行行出現。
            ReadingButton(reading, "全部顯示", book.RevealAll);
            yield return opening;

            var isDone = false;
            ReadingButton(reading, "收進知識之林", () => isDone = true);
            while (!isDone)
                yield return null;

            Play(closeClip);
            _panel.Hide();
            _rule.TryCollect(book.BookId);
            yield return book.FlyTo(boxSlots[_rule.Collected - 1]);

            landmark.MarkCollected();
            Haptics.PlayBoth(HapticPreset.Correct);
            Play(correctClip);
            yield return BounceBox();

            if (_rule.IsComplete)
                Complete();
            else
                ShowProgress();
        }

        /// <summary>書背立在玩家正前方，頁面正對眼睛。</summary>
        Pose ReadingPose()
        {
            var position = transform.TransformPoint(readingPosition);
            var head = MRCore.Instance != null ? MRCore.Instance.Head : null;
            var direction = head != null ? position - head.position : Vector3.zero;
            // 頭盔還沒有追蹤資料，或玩家站得太偏時，就面向桌子前方。
            if (direction.sqrMagnitude < 0.04f || Vector3.Angle(Vector3.ProjectOnPlane(direction, Vector3.up), transform.forward) > 60f)
                return new Pose(position, transform.rotation * Quaternion.Euler(20f, 0f, 0f));
            return new Pose(position, Quaternion.LookRotation(direction, Vector3.up));
        }

        /// <summary>閱讀時只留一顆按鈕，和書同一個角度。</summary>
        void ReadingButton(Pose reading, string button, Action onClick)
        {
            Page("", "", button, onClick);
            _panel.SetBackgroundVisible(false);
            _panel.transform.SetPositionAndRotation(reading.position + reading.rotation * readingButtonOffset, reading.rotation);
            _panel.transform.localScale = _panelScale * readingButtonScale;
        }

        IEnumerator BounceBox()
        {
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                var squash = Mathf.Sin(t * Mathf.PI * 3f) * 0.09f * (1f - t);
                bookBox.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f);
                yield return null;
            }
            bookBox.localScale = Vector3.one;
        }

        /// <summary>顯示進度與下一步，並開放還沒探索的地點。</summary>
        void ShowProgress()
        {
            SetLandmarksSelectable(true);
            Page($"收集書本 {_rule.Collected} / {_rule.Total}", "碰一下跳動的圖釘，或瞄準後按側鍵。");
        }

        void SetLandmarksSelectable(bool value)
        {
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
            _panel.Hide();
            if (LevelSession.IsActive && LevelSession.HasReported)
                LevelSession.Exit();
        }

        void Page(string title, string body, string button = null, Action onClick = null)
        {
            _panel.transform.localPosition = panelPosition;
            _panel.transform.localRotation = Quaternion.identity;
            _panel.transform.localScale = _panelScale;
            _panel.SetBackgroundVisible(true);
            _panel.SetText(title, body);
            _panel.ClearButtons();
            _panel.Show();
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

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

namespace TrackingNIU.XR
{
    /// <summary>
    /// MR 版的總結算：各關分數逐行出現、總分一段一段往上跳，接著稱號牌彈出、
    /// 本局收集的文物依序升起。分數與稱號沿用 ScoreCalculator，這裡只負責演出。
    /// </summary>
    public sealed class FinalResultsShow : MonoBehaviour
    {
        /// <summary>一種稱號的外觀。依 ScoreCalculator.Titles 由高到低排列。</summary>
        [Serializable]
        public struct Rank
        {
            public Material plate;
            public Color text;
            [Min(0), Tooltip("稱號出現時撒出的紙花數量")] public int confetti;
        }

        [Header("稱號牌")]
        [SerializeField] Transform plaque;
        [SerializeField] TMP_Text plaqueText;
        [SerializeField] Renderer plaquePlate;
        [SerializeField] Rank[] ranks = Array.Empty<Rank>();

        [Header("本局文物（模型 +Y 是正面、+Z 是上方）")]
        [SerializeField] ArtifactId[] artifactIds = Array.Empty<ArtifactId>();
        [SerializeField] GameObject[] artifactModels = Array.Empty<GameObject>();
        [SerializeField, Tooltip("展示座範本，底下有 Mount 與名稱文字，平時關閉")] GameObject standTemplate;
        [SerializeField, Min(.05f)] float standSpacing = .23f;
        [SerializeField, Range(0, 45)] float swingAngle = 20f;

        [Header("紙花")]
        [SerializeField] Mesh confettiMesh;
        [SerializeField] Material[] confettiMaterials = Array.Empty<Material>();

        [Header("時間（秒）")]
        [SerializeField, Min(.05f)] float rowSeconds = .75f;
        [SerializeField, Min(.05f)] float pauseBeforeRank = .45f;
        [SerializeField, Min(.05f)] float standSeconds = .55f;

        [Header("音效（可留空）")]
        [SerializeField] AudioSource sfx;
        [SerializeField] AudioClip tickClip;
        [SerializeField] AudioClip rowClip;
        [SerializeField] AudioClip rankClip;
        [SerializeField] AudioClip standClip;

        sealed class Stand
        {
            public Transform Root, Mount;
            public Vector3 Home;
            public Quaternion Facing;
            public float Shown;
        }

        sealed class Flake
        {
            public Transform Body;
            public Vector3 Velocity, Spin;
        }

        readonly List<Stand> _stands = new List<Stand>();
        readonly List<Flake> _flakes = new List<Flake>();
        WorldPanel _panel;
        (string name, int score)[] _rows;
        string _playTime;
        int _total;
        Vector3 _plaqueSize;
        Action _finished;
        Coroutine _show;

        /// <summary>演出是否已經結束（或被跳過）。</summary>
        public bool IsFinished { get; private set; } = true;

        void Awake()
        {
            _plaqueSize = plaque.localScale;
            plaque.gameObject.SetActive(false);
            standTemplate.SetActive(false);
        }

        /// <summary>開始演出。finished 在全部播完或按「跳過」時呼叫，用來放上最後的按鈕。</summary>
        public void Play(WorldPanel panel, GameRun run, float playTime, Action finished)
        {
            Clear();
            _panel = panel;
            _finished = finished;
            _total = run.TotalScore;
            _playTime = $"遊玩時間 {Mathf.FloorToInt(playTime / 60f)} 分 {Mathf.FloorToInt(playTime % 60f)} 秒";
            var rows = new List<(string, int)>();
            foreach (var record in run.Records)
            {
                if (record.Score.IsScored)
                    rows.Add((ShortName(record.LevelId), record.Score.Total));
            }
            _rows = rows.ToArray();

            var rank = ranks[Mathf.Clamp(ScoreCalculator.GetTitleIndex(_total), 0, ranks.Length - 1)];
            plaquePlate.sharedMaterial = rank.plate;
            plaqueText.text = run.Title;
            plaqueText.color = rank.text;
            BuildStands(run.CollectedArtifacts);

            IsFinished = false;
            _panel.ClearButtons();
            _panel.AddButton("跳過動畫", Skip);
            _show = StartCoroutine(Show(rank));
        }

        /// <summary>直接顯示最後的樣子。</summary>
        public void Skip()
        {
            if (IsFinished)
                return;
            if (_show != null)
                StopCoroutine(_show);
            Draw(_rows.Length, 1f, _total, true);
            plaque.gameObject.SetActive(true);
            plaque.localScale = _plaqueSize;
            foreach (var stand in _stands)
                stand.Shown = 1f;
            Finish();
        }

        public void Clear()
        {
            if (_show != null)
                StopCoroutine(_show);
            _show = null;
            IsFinished = true;
            plaque.gameObject.SetActive(false);
            foreach (var stand in _stands)
                Destroy(stand.Root.gameObject);
            foreach (var flake in _flakes)
                Destroy(flake.Body.gameObject);
            _stands.Clear();
            _flakes.Clear();
        }

        IEnumerator Show(Rank rank)
        {
            Draw(0, 0f, 0, false);
            yield return new WaitForSecondsRealtime(.4f);

            var counted = 0;
            for (var row = 0; row < _rows.Length; row++)
            {
                PlayClip(rowClip);
                var from = counted;
                counted += _rows[row].score;
                var nextTick = 0f;
                for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / rowSeconds)
                {
                    var eased = 1f - Mathf.Pow(1f - t, 3f);
                    Draw(row + 1, Mathf.Clamp01(t * 3f), Mathf.RoundToInt(Mathf.Lerp(from, counted, eased)), false);
                    if (t >= nextTick && counted > from)
                    {
                        nextTick = t + .12f;
                        PlayClip(tickClip, .35f);
                    }
                    yield return null;
                }
            }
            Draw(_rows.Length, 1f, _total, true);
            Haptics.PlayBoth(HapticPreset.Correct);
            yield return new WaitForSecondsRealtime(pauseBeforeRank);

            PlayClip(rankClip);
            Haptics.PlayBoth(HapticPreset.Correct);
            Burst(rank.confetti);
            plaque.gameObject.SetActive(true);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / .4f)
            {
                // 從小彈出，略微超過再回到原尺寸。
                plaque.localScale = _plaqueSize * (t < .65f ? Mathf.SmoothStep(0f, 1.15f, t / .65f) : Mathf.SmoothStep(1.15f, 1f, (t - .65f) / .35f));
                yield return null;
            }
            plaque.localScale = _plaqueSize;

            foreach (var stand in _stands)
            {
                PlayClip(standClip, .7f);
                for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / standSeconds)
                {
                    stand.Shown = t;
                    yield return null;
                }
                stand.Shown = 1f;
            }
            Finish();
        }

        void Finish()
        {
            IsFinished = true;
            _show = null;
            _finished?.Invoke();
        }

        /// <summary>
        /// 每一行從一開始就排好，只把還沒輪到的設成透明，面板的高度才不會跟著跳。
        /// </summary>
        void Draw(int rows, float lastRowAlpha, int total, bool isFinal)
        {
            var text = new StringBuilder("<align=left>");
            for (var i = 0; i < _rows.Length; i++)
            {
                var alpha = i < rows - 1 ? 1f : i == rows - 1 ? lastRowAlpha : 0f;
                text.Append("<alpha=#").Append(Mathf.RoundToInt(alpha * 255f).ToString("X2"))
                    .Append("><indent=14%>").Append(_rows[i].name).Append("<pos=66%>").Append(Format(_rows[i].score)).Append("</indent>\n");
            }
            // 等寬數字：跳分時整行不會左右抖動。
            text.Append("</align><alpha=#FF><size=64><b>").Append(isFinal ? "<color=#A8641C>" : "<color=#3B2A1A>")
                .Append("總分 <mspace=.62em>").Append(Format(total)).Append("</mspace></color></b></size>\n")
                .Append("<size=26>").Append(_playTime).Append("</size>");
            _panel.SetText("旅程完成", text.ToString());
        }

        void BuildStands(IReadOnlyList<ArtifactId> collected)
        {
            for (var i = 0; i < collected.Count; i++)
            {
                var model = Array.IndexOf(artifactIds, collected[i]);
                if (model < 0 || artifactModels[model] == null)
                    continue;
                var root = Instantiate(standTemplate, standTemplate.transform.parent).transform;
                root.gameObject.SetActive(true);
                root.GetComponentInChildren<TMP_Text>(true).text = LevelCatalog.GetArtifactName(collected[i]);
                var mount = root.Find("Mount");
                Instantiate(artifactModels[model], mount);
                _stands.Add(new Stand { Root = root, Mount = mount, Facing = mount.localRotation });
            }
            for (var i = 0; i < _stands.Count; i++)
            {
                var home = standTemplate.transform.localPosition;
                home.x = (i - (_stands.Count - 1) * .5f) * standSpacing;
                _stands[i].Home = home;
            }
            AnimateStands();
        }

        void Update()
        {
            AnimateStands();
            AnimateFlakes();
        }

        void AnimateStands()
        {
            for (var i = 0; i < _stands.Count; i++)
            {
                var stand = _stands[i];
                var shown = Mathf.SmoothStep(0f, 1f, stand.Shown);
                stand.Root.gameObject.SetActive(stand.Shown > 0f);
                stand.Root.localPosition = stand.Home + Vector3.down * ((1f - shown) * .05f);
                stand.Root.localScale = Vector3.one * Mathf.Max(.01f, shown);
                stand.Mount.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 1.2f + i) * swingAngle, 0f) * stand.Facing;
            }
        }

        void Burst(int count)
        {
            if (confettiMesh == null || confettiMaterials.Length == 0)
                return;
            for (var i = 0; i < count; i++)
            {
                var body = new GameObject("紙花").transform;
                body.SetParent(plaque.parent, false);
                body.localPosition = plaque.localPosition + new Vector3(UnityEngine.Random.Range(-.2f, .2f), .03f, -.02f);
                body.localRotation = UnityEngine.Random.rotation;
                body.localScale = new Vector3(.011f, .007f, 1f);
                body.gameObject.AddComponent<MeshFilter>().sharedMesh = confettiMesh;
                var paper = body.gameObject.AddComponent<MeshRenderer>();
                paper.sharedMaterial = confettiMaterials[i % confettiMaterials.Length];
                paper.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _flakes.Add(new Flake
                {
                    Body = body,
                    Velocity = new Vector3(UnityEngine.Random.Range(-.35f, .35f), UnityEngine.Random.Range(.45f, 1f), UnityEngine.Random.Range(-.22f, .05f)),
                    Spin = UnityEngine.Random.insideUnitSphere * 540f,
                });
            }
        }

        void AnimateFlakes()
        {
            var seconds = Time.unscaledDeltaTime;
            for (var i = _flakes.Count - 1; i >= 0; i--)
            {
                var flake = _flakes[i];
                // 空氣阻力大、落下慢，像紙片一樣飄。
                flake.Velocity = Vector3.Lerp(flake.Velocity, new Vector3(0f, -.16f, 0f), 1f - Mathf.Exp(-2.6f * seconds));
                flake.Body.localPosition += flake.Velocity * seconds;
                flake.Body.Rotate(flake.Spin * seconds, Space.Self);
                if (flake.Body.localPosition.y > 0f)
                    continue;
                Destroy(flake.Body.gameObject);
                _flakes.RemoveAt(i);
            }
        }

        static string ShortName(LevelId level) => level == LevelId.Finale ? "文物記憶翻牌" : LevelCatalog.Get(level).DisplayName;

        static string Format(int score) => score.ToString("N0", CultureInfo.InvariantCulture);

        void PlayClip(AudioClip clip, float volume = 1f)
        {
            if (sfx != null && clip != null)
                sfx.PlayOneShot(clip, volume);
        }
    }
}

using System;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR;
using Random = UnityEngine.Random;

namespace XunJiYiDa.Levels.Train.XR
{
    public sealed class TrainXRController : XRLevelController
    {
        private const float ArrivalSeconds = 4f;
        private const float ArrivalRevealSeconds = 0.7f;
        private const float ArrivalDistance = 0.69f;
        private const float DepartureSeconds = 6f;
        private const float DepartureDistance = 0.8f;
        /// <summary>新車廂和車頭進站一樣快；離終點近的也至少開這麼久，才看得到它掛上。</summary>
        private const float MinHookSeconds = 2f;
        /// <summary>軌道兩端離中心的距離。車廂在這裡縮放進出場，不會懸在桌外。</summary>
        private const float TrackEnd = 0.4f;
        private const float TrackEndFade = 0.08f;
        /// <summary>換題後先關著掛接槽，等物理更新確認上一題的車廂已離開，避免它自動回答新題目。</summary>
        private const float OfferDelay = 0.2f;
        private const float RailHeight = 0.029f;

        [SerializeField] private TrainQuestionBank questionBank;
        [SerializeField] private XRGrabbable[] choices;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private XRSnapSocket coupling;
        [SerializeField] private GameObject[] earnedCarriages;
        [SerializeField] private Transform trainDisplay;

        private readonly int[] order = new int[3];
        private TrainRound round;
        private string feedback;
        private bool isExplaining;
        private float offerDelay;
        private Transform[] trainCars;
        private Vector3[] carHomes;
        private Vector3[] carScales;
        private float[] hookElapsed;
        private Vector3 trainHome;
        private Vector3 trainScale;
        private Vector3 arrivalScalePivot;
        private float arrivalElapsed;
        private bool updateControls;

        protected override LevelId Id => LevelId.Train;
        protected override string Instructions => "把寫著正確答案的車廂，掛到列車後面。\n答對五題就發車，看解說時不計時。";
        protected override string Progress => $"車廂 {round.Carriages}／{TrainRound.TargetCarriages}";

        protected override string Message
        {
            get
            {
                if (!HasArrived)
                    return "列車進站中…";
                if (round.Phase != TrainPhase.Asking)
                    return feedback;
                return round.Current == null ? "題庫沒有可用的題目。" :
                    $"{round.Current.StationName}\n<b>{round.Current.prompt}</b>";
            }
        }

        // 每題的解說在答題後已獨立顯示，結算只說明差多少，不再帶入最後一題的內容。
        protected override string Knowledge => round.Carriages >= TrainRound.TargetCarriages ? null :
            $"還差 {TrainRound.TargetCarriages - round.Carriages} 節車廂就能發車。";

        protected override bool IsFinished => round.Carriages >= TrainRound.TargetCarriages;
        protected override string RewardText => "宜蘭農校遺址出土的珠飾，以六角管形最多。\n和玻璃、金屬飾品一起，展現當時的裝飾文化。";

        protected override bool IsClockRunning => IsAsking || round.Current == null;

        protected override string NextLabel => !isExplaining ? null :
            round.Carriages >= TrainRound.TargetCarriages ? "發車" :
            round.AnsweredCount >= round.QuestionCount ? "看結果" : "下一題";

        protected override void OnNext()
        {
            if (!IsPlaying || !isExplaining)
                return;
            isExplaining = false;
            // 2D 版用秒數換題；MR 由玩家按鈕決定，按下後一次走完那段等待。
            AdvanceRound(round.Phase == TrainPhase.Coupling ? TrainRound.CouplingSeconds : TrainRound.RevealSeconds);
        }

        protected override void Prepare()
        {
            round = new TrainRound(Attempt, questionBank.questions, Random.Range(0, int.MaxValue));
            trainHome = trainDisplay.localPosition;
            trainScale = trainDisplay.localScale;
            var engine = trainDisplay.GetComponentInChildren<Renderer>();
            if (engine != null)
            {
                // 從車輪接觸軌道的高度縮放，讓車頭出現時保持貼著軌道。
                var bounds = engine.localBounds;
                var wheelContact = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                var worldContact = engine.transform.TransformPoint(wheelContact);
                arrivalScalePivot = trainDisplay.parent.InverseTransformPoint(worldContact) - trainHome;
            }
            trainCars = new Transform[trainDisplay.childCount];
            carHomes = new Vector3[trainCars.Length];
            carScales = new Vector3[trainCars.Length];
            hookElapsed = new float[trainCars.Length];
            for (var index = 0; index < trainCars.Length; index++)
            {
                trainCars[index] = trainDisplay.GetChild(index);
                carHomes[index] = trainCars[index].localPosition;
                carScales[index] = trainCars[index].localScale;
                hookElapsed[index] = float.MaxValue;
            }
            trainDisplay.gameObject.SetActive(false);
            coupling.Validator = item => IsAsking && AnswerIndex(item) == round.Current.correctIndex;
            coupling.Accepted += (_, item) => Submit(item);
            coupling.Rejected += (_, item) => Submit(item);
            RefreshOffer();
        }

        protected override void SetPlayControls(bool enabled)
        {
            var offer = enabled && IsAsking;
            coupling.Socket.socketActive = offer;
            foreach (var choice in choices)
                choice.SetGrabEnabled(offer);
        }

        protected override void Advance(float seconds)
        {
            if (!HasArrived)
            {
                AdvanceArrival(seconds);
                return;
            }

            var hooking = MoveHookingCars(seconds);
            if (updateControls)
            {
                updateControls = false;
                SetPlayControls(true);
            }

            if (isExplaining)
                return;
            if (offerDelay > 0f)
            {
                offerDelay -= seconds;
                if (offerDelay <= 0f)
                    SetPlayControls(true);
                return;
            }
            if (round.Phase == TrainPhase.Departing)
            {
                if (hooking)
                    return; // 等最後一節掛好再發車
                MoveDepartingTrain(round.PhaseProgress);
                seconds *= TrainRound.DepartureSeconds / DepartureSeconds;
            }
            AdvanceRound(seconds);
        }

        private void AdvanceRound(float seconds)
        {
            var phase = round.Phase;
            round.Advance(seconds);
            if (phase == round.Phase)
                return;

            if (round.Phase == TrainPhase.Asking)
            {
                RefreshOffer();
                offerDelay = OfferDelay;
                SetPlayControls(false);
            }
            else if (round.Phase == TrainPhase.Departing)
            {
                foreach (var choice in choices)
                    choice.gameObject.SetActive(false);
                feedback = "五節車廂已就緒，列車出發！";
            }
        }

        private bool HasArrived => arrivalElapsed >= ArrivalSeconds;
        private bool IsAsking => IsPlaying && HasArrived && offerDelay <= 0f && round.Phase == TrainPhase.Asking && round.Current != null;

        private void AdvanceArrival(float seconds)
        {
            arrivalElapsed = Mathf.Min(arrivalElapsed + seconds, ArrivalSeconds);
            var travel = Mathf.SmoothStep(ArrivalDistance, 0f, arrivalElapsed / ArrivalSeconds);
            var scale = Mathf.SmoothStep(0.05f, 1f, arrivalElapsed / ArrivalRevealSeconds);
            trainDisplay.localPosition = trainHome + Vector3.right * travel + arrivalScalePivot * (1f - scale);
            trainDisplay.localScale = trainScale * scale;
            trainDisplay.gameObject.SetActive(true);

            if (HasArrived)
                SetPlayControls(true);
        }

        private void StartHooking(GameObject car)
        {
            var index = Array.IndexOf(trainCars, car.transform);
            hookElapsed[index] = 0f;
            PlaceCar(index, TrackEnd + TrackEndFade);
            car.SetActive(true);
        }

        /// <summary>新車廂從軌道右端開到列車尾端。傳回是否還有車廂在路上。</summary>
        private bool MoveHookingCars(float seconds)
        {
            var moving = false;
            for (var index = 0; index < trainCars.Length; index++)
            {
                var start = TrackEnd + TrackEndFade;
                var distance = start - carHomes[index].x;
                var duration = Mathf.Max(MinHookSeconds, distance * ArrivalSeconds / ArrivalDistance);
                if (hookElapsed[index] >= duration)
                    continue;
                hookElapsed[index] = Mathf.Min(hookElapsed[index] + seconds, duration);
                PlaceCar(index, Mathf.SmoothStep(start, carHomes[index].x, hookElapsed[index] / duration));
                moving |= hookElapsed[index] < duration;
            }
            return moving;
        }

        /// <summary>緩緩起步並加速駛離。</summary>
        private void MoveDepartingTrain(float progress)
        {
            var travel = DepartureDistance * progress * progress * (2f - progress);
            for (var index = 0; index < trainCars.Length; index++)
                PlaceCar(index, carHomes[index].x - travel);
        }

        /// <summary>把車廂放到軌道上的位置，靠近兩端時貼著鐵軌縮小。</summary>
        private void PlaceCar(int index, float x)
        {
            var scale = Mathf.SmoothStep(0f, 1f, (TrackEnd + TrackEndFade - Mathf.Abs(x)) / TrackEndFade);
            var position = carHomes[index];
            position.x = x;
            position.y = Mathf.Lerp(RailHeight, position.y, scale);
            trainCars[index].localPosition = position;
            trainCars[index].localScale = carScales[index] * scale;
        }

        private int AnswerIndex(XRGrabbable choice)
        {
            var index = Array.IndexOf(choices, choice);
            return index < 0 ? -1 : order[index];
        }

        private void Submit(XRGrabbable choice)
        {
            if (!IsAsking || !round.Submit(AnswerIndex(choice)))
                return;

            var question = round.Current;
            var explanation = XRText.BreakAtComma(question.explanation);
            isExplaining = true;
            if (round.LastWasCorrect)
            {
                StartHooking(earnedCarriages[round.Carriages - 1]);
                feedback = $"{XRText.Correct($"答對了，掛上第 {round.Carriages} 節車廂！")}\n{explanation}";
                Haptics.Play(choice.LastHolder, HapticPreset.Correct);
            }
            else
            {
                feedback = $"{XRText.Wrong($"答錯了，正確答案是：\n{question.options[question.correctIndex]}")}\n{explanation}";
                Haptics.Play(choice.LastHolder, HapticPreset.Wrong);
            }
            updateControls = true;
        }

        private void RefreshOffer()
        {
            var displayed = round.Current;
            if (displayed == null)
                return;

            for (var index = 0; index < order.Length; index++)
                order[index] = index;
            for (var index = order.Length - 1; index > 0; index--)
            {
                var other = Random.Range(0, index + 1);
                (order[index], order[other]) = (order[other], order[index]);
            }
            for (var index = 0; index < choices.Length; index++)
            {
                var choice = choices[index];
                choice.ResetToHome();
                labels[index].text = TrainXRText.Label(displayed.options[order[index]]);
            }
            coupling.ResetSocket();
        }
    }
}

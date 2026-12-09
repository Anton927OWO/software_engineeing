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
        private const float ArrivalSeconds = 1.2f;
        private const float ArrivalRevealSeconds = 0.22f;
        private const float ArrivalDistance = 0.69f;

        [SerializeField] private TrainQuestionBank questionBank;
        [SerializeField] private XRGrabbable[] choices;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private XRSnapSocket coupling;
        [SerializeField] private GameObject[] earnedCarriages;
        [SerializeField] private Transform trainDisplay;

        private readonly int[] order = new int[3];
        private TrainRound round;
        private string feedback;
        private string knowledge;
        private Vector3 trainHome;
        private Vector3 trainScale;
        private Vector3 arrivalScalePivot;
        private float arrivalElapsed;
        private bool updateControls;

        protected override LevelId Id => LevelId.Train;
        protected override string Instructions => "看面板上的題目，把正確答案的車廂掛上列車。\n答對五題，列車就會發車。";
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
                    $"{round.Current.StationName}\n{round.Current.prompt}";
            }
        }

        protected override string Knowledge => knowledge ?? "每一站都有一段宜大校園或在地文化的故事。";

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

            if (updateControls)
            {
                updateControls = false;
                SetPlayControls(true);
            }

            var phase = round.Phase;
            if (phase == TrainPhase.Departing)
                trainDisplay.localPosition = trainHome + Vector3.left * (0.13f * round.PhaseProgress);
            round.Advance(seconds);
            if (phase == round.Phase)
                return;

            if (round.Phase == TrainPhase.Asking)
            {
                RefreshOffer();
                SetPlayControls(true);
            }
            else if (round.Phase == TrainPhase.Departing)
            {
                foreach (var choice in choices)
                    choice.gameObject.SetActive(false);
                feedback = "五節車廂已就緒，列車出發！";
            }
        }

        private bool HasArrived => arrivalElapsed >= ArrivalSeconds;
        private bool IsAsking => IsPlaying && HasArrived && round.Phase == TrainPhase.Asking && round.Current != null;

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
            knowledge = question.explanation;
            if (round.LastWasCorrect)
            {
                earnedCarriages[round.Carriages - 1].SetActive(true);
                feedback = $"答對了，已掛上第 {round.Carriages} 節！\n{knowledge}";
                Haptics.Play(choice.LastHolder, HapticPreset.Correct);
            }
            else
            {
                feedback = $"答案是「{question.options[question.correctIndex]}」。\n{knowledge}";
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
                labels[index].text = displayed.options[order[index]];
            }
            coupling.ResetSocket();
        }
    }
}

using System;
using System.Collections.Generic;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>呈現用提示佇列；警告優先，完成提示不被發現提示延後，不參與遊戲判定。</summary>
    internal sealed class DigXRNotice
    {
        readonly Queue<string> completed = new Queue<string>();
        string discovery = "", damage = "", currentCompleted = "";
        string discoveryArtifact = "";
        double discoveryLeft, damageLeft, completedLeft;
        bool discoveryFresh, damageFresh, completedFresh;
        public bool HasDamage => damageLeft > 0;
        public bool HasCompletion => completedLeft > 0;

        public void Show(string name, DigBrushFeedback flags)
        {
            if ((flags & DigBrushFeedback.FirstSeen) != 0)
            { discoveryArtifact = name; discovery = "發現文物，請小心清理"; discoveryLeft = 2; discoveryFresh = true; }
            if ((flags & DigBrushFeedback.Completed) != 0)
            {
                if (discoveryArtifact == name) { discoveryLeft = 0; discoveryFresh = false; }
                completed.Enqueue(name + "發掘完成！"); NextCompleted();
            }
            if ((flags & DigBrushFeedback.Damage) != 0)
            { damage = name + "文物受損！請放慢刷動"; damageLeft = 2.5; damageFresh = true; }
        }

        void NextCompleted()
        {
            if (completedLeft > 0 || completed.Count == 0) return;
            currentCompleted = completed.Dequeue(); completedLeft = 1.5;
            completedFresh = true;
        }

        public string Message(bool warning, bool deep, string fallback) => damageLeft > 0 ? damage
            : warning ? "刷得太快了，請放慢" : deep ? "刷頭壓得太深，請稍微抬高"
            : completedLeft > 0 ? currentCompleted : discoveryLeft > 0 ? discovery : fallback;

        public void Tick(double delta, bool playing, bool warning, bool deep)
        {
            if (!playing) return;
            delta = Math.Max(0, delta);
            if (damageLeft > 0)
            {
                if (damageFresh) { damageFresh = false; return; }
                damageLeft = Math.Max(0, damageLeft - delta);
            }
            else if (warning || deep) return;
            else if (completedLeft > 0)
            {
                if (completedFresh) { completedFresh = false; return; }
                completedLeft = Math.Max(0, completedLeft - delta); NextCompleted();
            }
            else if (discoveryLeft > 0)
            {
                if (discoveryFresh) { discoveryFresh = false; return; }
                discoveryLeft = Math.Max(0, discoveryLeft - delta);
            }
        }
    }
}

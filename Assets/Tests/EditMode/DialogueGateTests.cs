using Game.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>[13절] 대사 요청 규칙: 최소 간격, 요청 1건, 연속 실패 자동 중지, 우선순위, 말풍선 표시 시간.</summary>
    public class DialogueGateTests
    {
        static DialogueGate NewGate() => new(minInterval: 20f, failuresBeforePause: 3, pauseSeconds: 60f);

        [Test]
        public void FirstRequestAllowed_InFlightBlocks()
        {
            var gate = NewGate();
            Assert.IsTrue(gate.CanRequest(0f));
            gate.OnSent();
            Assert.IsFalse(gate.CanRequest(0.1f), "응답 대기 중에는 새 요청 없음 (규칙 3)");
        }

        [Test]
        public void MinInterval_CountsFromShown()
        {
            var gate = NewGate();
            gate.OnSent();
            gate.OnShown(10f);
            Assert.IsFalse(gate.CanRequest(29.9f), "대사가 뜬 뒤 20초 안은 버림 (규칙 1)");
            Assert.IsTrue(gate.CanRequest(30f));
        }

        [Test]
        public void ThreeFailures_PauseSixtySeconds_ThenRetry()
        {
            var gate = NewGate();
            for (int i = 0; i < 2; i++)
            {
                gate.OnSent();
                gate.OnFailed(i);
                Assert.IsTrue(gate.CanRequest(i), "실패 2회까지는 바로 다시 시도 (간격은 대사가 떴을 때만)");
            }
            gate.OnSent();
            gate.OnFailed(5f);
            Assert.IsFalse(gate.CanRequest(64.9f), "연속 3회 실패 → 60초 중지 (규칙 8)");
            Assert.IsTrue(gate.CanRequest(65f));
        }

        [Test]
        public void SuccessResetsFailStreak()
        {
            var gate = new DialogueGate(0f, 3, 60f);
            gate.OnSent(); gate.OnFailed(0f);
            gate.OnSent(); gate.OnFailed(0f);
            gate.OnSent(); gate.OnShown(0f);
            gate.OnSent(); gate.OnFailed(1f);
            Assert.IsTrue(gate.CanRequest(1f), "성공하면 연속 실패 수가 처음부터");
        }

        [Test]
        public void Discarded_NeitherShownNorFailed()
        {
            var gate = NewGate();
            gate.OnSent();
            gate.OnDiscarded();
            Assert.IsTrue(gate.CanRequest(0f));
        }

        [Test]
        public void Pick_HighestPriority_FirstOnTie()
        {
            Assert.AreEqual(1, DialogueGate.PickIndex(new[] { DialoguePriority.Mid, DialoguePriority.High, DialoguePriority.High }));
            Assert.AreEqual(0, DialogueGate.PickIndex(new[] { DialoguePriority.Low, DialoguePriority.Low }));
            Assert.AreEqual(-1, DialogueGate.PickIndex(new DialoguePriority[0]));
        }

        [Test]
        public void BubbleSeconds_ProportionalAndClamped()
        {
            var settings = ScriptableObject.CreateInstance<DialogueSettings>();
            Assert.AreEqual(2f, settings.BubbleSeconds(3), 1e-4f, "짧으면 최소 2초");
            Assert.AreEqual(1.5f + 0.08f * 20, settings.BubbleSeconds(20), 1e-4f);
            Assert.AreEqual(4f, settings.BubbleSeconds(60), 1e-4f, "길어도 최대 4초");
            Object.DestroyImmediate(settings);
        }
    }
}

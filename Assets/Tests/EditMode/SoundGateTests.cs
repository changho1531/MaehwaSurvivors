using Game.Audio;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>[7-L] 재생 허용 규칙: 최소 간격, 동시 재생 상한, 구슬 연속 피치 상승 · 초기화, 상태별 분류 허용.</summary>
    public class SoundGateTests
    {
        const float Clip = 0.3f;

        [Test]
        public void S1_최소간격_안에서는_생략되고_지나면_다시_난다()
        {
            var gate = new SoundGate();
            var rule = new SoundRule(0.25f, 0);
            Assert.IsTrue(gate.TryPlay(SoundId.Player_Hurt, rule, 0f, Clip, out _));
            Assert.IsFalse(gate.TryPlay(SoundId.Player_Hurt, rule, 0.02f, Clip, out _), "물리 스텝마다 오는 피격은 간격 안에서 생략");
            Assert.IsFalse(gate.TryPlay(SoundId.Player_Hurt, rule, 0.24f, Clip, out _));
            Assert.IsTrue(gate.TryPlay(SoundId.Player_Hurt, rule, 0.25f, Clip, out _));
        }

        [Test]
        public void S2_간격은_소리마다_따로_센다()
        {
            var gate = new SoundGate();
            var rule = new SoundRule(1f, 0);
            Assert.IsTrue(gate.TryPlay(SoundId.Enemy_Hit, rule, 0f, Clip, out _));
            Assert.IsTrue(gate.TryPlay(SoundId.Enemy_Die, rule, 0f, Clip, out _));
        }

        [Test]
        public void S3_동시재생_상한을_넘으면_생략되고_끝나면_자리가_난다()
        {
            var gate = new SoundGate();
            var rule = new SoundRule(0.05f, 4);
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(gate.TryPlay(SoundId.Enemy_Die, rule, i * 0.06f, Clip, out _), $"{i + 1}번째");
            Assert.AreEqual(4, gate.CountPlaying(SoundId.Enemy_Die, 0.24f));
            Assert.IsFalse(gate.TryPlay(SoundId.Enemy_Die, rule, 0.24f, Clip, out _), "5번째는 동시 4 초과");
            // 첫 소리(0~0.3초)가 끝나면 한 자리
            Assert.IsTrue(gate.TryPlay(SoundId.Enemy_Die, rule, 0.31f, Clip, out _));
        }

        [Test]
        public void S4_연속_구슬은_피치가_오르고_1옥타브에서_멈춘다()
        {
            var gate = new SoundGate(risingStepSemitones: 1f, risingMaxSemitones: 12f, risingResetSeconds: 0.5f);
            var rule = new SoundRule(0.04f, 0, risingPitch: true);
            float last = 0f;
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(gate.TryPlay(SoundId.Xp_Pickup, rule, i * 0.05f, Clip, out float pitch));
                Assert.GreaterOrEqual(pitch, last, "연속이면 내려가지 않는다");
                last = pitch;
            }
            Assert.AreEqual(2f, last, 0.0001f, "최대 +1옥타브 = 피치 2배");
        }

        [Test]
        public void S5_구슬을_잠시_쉬면_피치가_원래대로()
        {
            var gate = new SoundGate(1f, 12f, 0.5f);
            var rule = new SoundRule(0.04f, 0, risingPitch: true);
            gate.TryPlay(SoundId.Xp_Pickup, rule, 0f, Clip, out _);
            gate.TryPlay(SoundId.Xp_Pickup, rule, 0.1f, Clip, out float second);
            Assert.Greater(second, 1f);
            gate.TryPlay(SoundId.Xp_Pickup, rule, 0.7f, Clip, out float afterRest);
            Assert.AreEqual(1f, afterRest, 0.0001f, "0.5초 쉬면 처음 피치");
        }

        [Test]
        public void S6_간격에_막힌_구슬도_연속으로_센다()
        {
            var gate = new SoundGate(1f, 12f, 0.5f);
            var rule = new SoundRule(0.04f, 0, risingPitch: true);
            gate.TryPlay(SoundId.Xp_Pickup, rule, 0f, Clip, out _);
            Assert.IsFalse(gate.TryPlay(SoundId.Xp_Pickup, rule, 0.01f, Clip, out _));
            gate.TryPlay(SoundId.Xp_Pickup, rule, 0.05f, Clip, out float pitch);
            Assert.AreEqual(UnityEngine.Mathf.Pow(2f, 2f / 12f), pitch, 0.0001f, "두 번 먹은 뒤라 +2반음");
        }

        [Test]
        public void S7_초기화하면_간격_기록이_사라진다()
        {
            var gate = new SoundGate();
            var rule = new SoundRule(10f, 0);
            gate.TryPlay(SoundId.UI_Click, rule, 0f, Clip, out _);
            gate.Reset();
            Assert.IsTrue(gate.TryPlay(SoundId.UI_Click, rule, 0.1f, Clip, out _));
        }

        [Test]
        public void S8_상태별_허용_분류()
        {
            Assert.IsTrue(SoundPolicy.Allows(SoundCategory.Combat, GameState.Play));
            Assert.IsTrue(SoundPolicy.Allows(SoundCategory.Combat, GameState.LevelUp), "카드 중 레벨업 · Lv3 소리");
            Assert.IsFalse(SoundPolicy.Allows(SoundCategory.Combat, GameState.Pause));
            Assert.IsFalse(SoundPolicy.Allows(SoundCategory.Combat, GameState.GameOver));
            Assert.IsFalse(SoundPolicy.Allows(SoundCategory.Combat, GameState.GameClear));
            Assert.IsTrue(SoundPolicy.Allows(SoundCategory.UI, GameState.Pause));
            Assert.IsTrue(SoundPolicy.Allows(SoundCategory.Result, GameState.GameOver));
            Assert.IsTrue(SoundPolicy.PausesCombat(GameState.Pause));
            Assert.IsFalse(SoundPolicy.PausesCombat(GameState.LevelUp), "카드 중 BGM은 계속");
        }
    }
}

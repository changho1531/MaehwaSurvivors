using Game.Enemies;

namespace Game.Audio
{
    /// <summary>혈영궁수 화살 발사 소리. 화면 안에서 쏜 것만 낸다 (안 보이는 소리는 소음).</summary>
    public class ArcherSounds : EnemyTypeSounds<ArcherBehaviour>
    {
        protected override void Bind(ArcherBehaviour archer) => archer.Fired += OnFired;
        protected override void Unbind(ArcherBehaviour archer) => archer.Fired -= OnFired;

        static void OnFired(Arrow arrow)
        {
            if (ScreenCheck.IsVisible(arrow.transform.position))
                Play(SoundId.Archer_Shoot);
        }
    }
}

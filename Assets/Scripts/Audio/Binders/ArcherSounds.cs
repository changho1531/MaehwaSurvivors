using Game.Enemies;

namespace Game.Audio
{
    /// <summary>혈영궁수 화살 발사. 화면 안에서 쏜 것만 (보이지 않는 곳의 소리는 정보가 아니라 소음).</summary>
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

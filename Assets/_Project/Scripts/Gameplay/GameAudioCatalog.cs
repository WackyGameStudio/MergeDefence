using UnityEngine;

namespace MergeDefence.Gameplay
{
    [CreateAssetMenu(fileName = "GameAudioCatalog", menuName = "MergeDefence/Game Audio Catalog")]
    public sealed class GameAudioCatalog : ScriptableObject
    {
        [Header("BGM")]
        public AudioClip BgmMain;
        public AudioClip BgmBoss;

        [Header("SFX")]
        public AudioClip SfxPop;
        public AudioClip SfxSummon;
        public AudioClip SfxMerge;
        public AudioClip SfxJoker;
        public AudioClip SfxRelocate;
        public AudioClip SfxShuffle;
        public AudioClip SfxBomb;
        public AudioClip SfxIce;
        public AudioClip SfxLightning;
        public AudioClip SfxBossWarn;
        public AudioClip SfxVictory;
        public AudioClip SfxGameOver;
    }
}

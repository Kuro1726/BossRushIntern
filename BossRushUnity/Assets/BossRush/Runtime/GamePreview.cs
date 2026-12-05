using UnityEngine;

namespace BossRush {
    // All preview geometry is authored in the scene; no runtime instantiation.
    public sealed class GamePreview : MonoBehaviour {
        [SerializeField] private GameObject _hero;
        [SerializeField] private Renderer _heroRenderer;
        [SerializeField] private GameObject[] _bosses;
        [SerializeField] private int[] _visualIds;
        public void ShowHero(HeroDefinition hero) {
            _hero.SetActive(true);
            foreach (var boss in _bosses) boss.SetActive(false);
            ColorUtility.TryParseHtmlString("#" + hero.color, out var color);
            var block = new MaterialPropertyBlock(); block.SetColor("_Color", color); _heroRenderer.SetPropertyBlock(block);
        }
        public void ShowBoss(int visualId) {
            _hero.SetActive(false);
            for (int i = 0; i < _bosses.Length; i++) _bosses[i].SetActive(_visualIds[i] == visualId);
        }
    }
}

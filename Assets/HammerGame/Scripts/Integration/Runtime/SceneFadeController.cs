using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HammerGame.Integration
{
    public sealed class SceneFadeController : MonoBehaviour
    {
        [Header("画面フェード")]
        [SerializeField, Tooltip("透明度と入力ブロックを制御するCanvas Groupです。")]
        private CanvasGroup fadeCanvasGroup;
        [SerializeField, Min(0f), Tooltip("フェードイン・フェードアウトにかける時間（秒）です。")]
        private float fadeSeconds = 0.35f;

        private bool transitioning;

        public bool IsTransitioning => transitioning;

        private IEnumerator Start()
        {
            if (fadeCanvasGroup == null)
            {
                yield break;
            }

            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.blocksRaycasts = true;
            yield return FadeTo(0f);
            fadeCanvasGroup.blocksRaycasts = false;
        }

        public void LoadScene(string sceneName)
        {
            if (!transitioning && !string.IsNullOrWhiteSpace(sceneName))
            {
                StartCoroutine(Transition(sceneName));
            }
        }

        private IEnumerator Transition(string sceneName)
        {
            transitioning = true;
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.blocksRaycasts = true;
                yield return FadeTo(1f);
            }

            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        private IEnumerator FadeTo(float target)
        {
            var start = fadeCanvasGroup.alpha;
            if (fadeSeconds <= 0f)
            {
                fadeCanvasGroup.alpha = target;
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCanvasGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeSeconds));
                yield return null;
            }
            fadeCanvasGroup.alpha = target;
        }
    }
}

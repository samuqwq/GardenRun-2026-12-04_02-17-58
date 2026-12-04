using System.Collections;
using UnityEngine;
namespace AntJourney.ES2
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button _startButton, _exitButton;
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _buttonClip;
        private void OnEnable() { _startButton.onClick.AddListener(StartGame); _exitButton.onClick.AddListener(ExitGame); }
        private void OnDisable() { _startButton.onClick.RemoveListener(StartGame); _exitButton.onClick.RemoveListener(ExitGame); }
        private void StartGame() { StartCoroutine(LoadLevel()); }
        private IEnumerator LoadLevel()
        {
            _startButton.interactable = false; _audio.PlayOneShot(_buttonClip); Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(.1f);
            UnityEngine.SceneManagement.SceneManager.LoadScene("GameLevel");
        }
        private void ExitGame()
        {
            _audio.PlayOneShot(_buttonClip);
#if UNITY_EDITOR
            Debug.Log("SALIR: en el ejecutable cierra la aplicación. El editor permanece abierto para seguir probando.");
#else
            Application.Quit();
#endif
        }
    }
}

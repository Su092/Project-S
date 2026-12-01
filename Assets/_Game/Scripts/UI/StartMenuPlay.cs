using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace S.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class StartMenuPlay : MonoBehaviour
    {
        const string Arena = "Arena_Scene_Map01";
        Button play;

        void Awake() => play = GetComponent<Button>();

        void Start() => play.Select();

        void OnEnable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            play.onClick.AddListener(EnterArena);
        }

        void OnDisable() => play.onClick.RemoveListener(EnterArena);

        void EnterArena()
        {
            if (!play.interactable) return;
            play.interactable = false;
            try
            {
                SceneManager.LoadSceneAsync(Arena, LoadSceneMode.Single);
            }
            catch
            {
                play.interactable = true;
                throw;
            }
        }
    }
}

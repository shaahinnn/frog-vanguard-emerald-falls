using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace EmeraldFalls
{
    public sealed class EmeraldHUD : MonoBehaviour
    {
        public EmeraldPlayer player;
        public Image[] hearts;
        public Text coinText, crystalText, statusText;
        public GameObject messagePanel;
        public Text messageTitle, messageBody;
        bool paused;
        void Update()
        {
            if (!player) return;
            var keyboard=Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !player.Finished) TogglePause();
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            { Time.timeScale=1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
            coinText.text=player.Coins.ToString("00");
            crystalText.text=player.Crystals.ToString("00");
            for(int i=0;i<hearts.Length;i++) hearts[i].color=i<player.Health?Color.white:new Color(0.35f,0.4f,0.45f,0.5f);
            statusText.text=player.Finished?"THE GROVE IS OPEN":player.transform.position.x>46?"02  /  TEMPLE CROSSING":"01  /  CANOPY TRAIL";
            messagePanel.SetActive(paused||player.Finished);
            if(player.Finished)
            { messageTitle.text="GROVE REACHED"; messageBody.text="The ancient gate is open.\n"+player.Coins+" coins  /  "+player.Crystals+" crystals\n\nPress R to explore again"; }
            else if(paused)
            { messageTitle.text="TAKE A BREATH"; messageBody.text="Press Esc to continue\nPress R to restart the trail"; }
        }
        public void TogglePause() { if(player && player.Finished)return; paused=!paused; Time.timeScale=paused?0:1; }
        void OnDestroy() { Time.timeScale=1; }
    }
}

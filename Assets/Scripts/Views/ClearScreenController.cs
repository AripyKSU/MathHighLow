using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MathHighLow.Views
{
    public class ClearScreenController : MonoBehaviour
    {
        public const string ClearMessage = "도시의 연산 코어를 지켜냈다";

        [SerializeField] private float autoReturnDelay = 8f;

        private void Start()
        {
            StartCoroutine(AutoReturnRoutine());
        }

        public void ReturnToMainMenu()
        {
            SceneManager.LoadScene("MainMenu");
        }

        private IEnumerator AutoReturnRoutine()
        {
            yield return new WaitForSeconds(autoReturnDelay);
            ReturnToMainMenu();
        }
    }
}

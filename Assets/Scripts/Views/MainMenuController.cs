using UnityEngine;
using UnityEngine.SceneManagement;

namespace MathHighLow.Views
{
    public class MainMenuController : MonoBehaviour
    {
        public const string Instruction = "주어진 시간 내에 모든 숫자를 활용해 타겟과 가까운 수식을 완성하여라!";

        public void PlayGame()
        {
            SceneManager.LoadScene("SampleScene");
        }
    }
}

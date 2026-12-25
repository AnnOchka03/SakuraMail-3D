using UnityEngine;
using UnityEngine.SceneManagement;
namespace SakuraMail
{
    public class Launch : MonoBehaviour
    {
        public static double Started;
        void Start()
        {
            Started=Time.realtimeSinceStartupAsDouble;
            SceneManager.LoadScene("Garden");
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class LoadingMonoBehaviour : MonoBehaviour
    {
        public Text LoadingText;

        int numDots;
        int maxDots = 5;

        IEnumerator stopMe;

        void OnEnable()
        {
            numDots = 0;

            stopMe = Cycle();
            StartCoroutine(stopMe);
        }

        void OnDisable()
        {
            StopCoroutine(stopMe);
        }

        IEnumerator Cycle()
        {
            for (;;)
            {
                yield return new WaitForSeconds(0.5f);
                string dots = "";
                numDots = (numDots + 1) % (maxDots + 1);
                for (int i = 0; i < numDots; ++i)
                {
                    dots += ".";
                }

                LoadingText.text = "Loading" + dots;
            }
        }
    }
}
using UnityEngine;
using UnityEngine.UI;

namespace Items
{
    public class TextBox : MonoBehaviour
    {
        public Text text;
        public bool mainFont = true;

        public bool left = true;

        public void Set(string passName)
        {
            text.text = passName;
            name = passName;
        }

        public void SetFont(int size)
        {
            text.fontSize = size;
        }

        public void SetAlign(bool passLeft)
        {
            left = passLeft;
            if (left)
            {
                text.alignment = TextAnchor.MiddleLeft;
                transform.localRotation = Quaternion.identity;
                //  transform.Rotate(Vector3.forward * -90f);
            }
            else
            {
                text.alignment = TextAnchor.MiddleRight;
                transform.localRotation = Quaternion.identity;
                transform.Rotate(Vector3.forward * 180f);
                // transform.localRotation = Quaternion.AngleAxis(180f, transform.right);
            }

            transform.Rotate(Vector3.right * -90f);
        }

        /*
    void Update() {
        if (Vector3.Dot(cam.transform.up, transform.up) < 0) {
            SetAlign(!left);


        }
    }
    */
    }
}
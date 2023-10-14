using UnityEngine;

namespace UI
{
    public class CrossHair : MonoBehaviour
    {
        public GameObject crossHair;

        void Awake()
        {
            crossHair = new GameObject
            {
                name = "crosshair"
            };
            crossHair.SetActive(false);

            crossHair.SetActive(true);
            crossHair.transform.SetParent(transform, false);
            crossHair.transform.Translate(Vector3.forward * 100f * Settings.globalScale);

            GameObject hair;
            for (int ii = 0; ii < 4; ii++)
            {
                hair = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hair.name = "hair";
                hair.GetComponent<Renderer>().material = Settings.mainMat;
                hair.transform.SetParent(crossHair.transform, false);
                hair.transform.Rotate(Vector3.up * 90 * ii);
                hair.transform.Translate(Vector3.forward * .01f);
                hair.transform.localScale = new Vector3(.001f, .001f, .01f);
            }

            crossHair.transform.Rotate(Vector3.right * 90f);
        }

        void Start()
        {
            Change();
        }

        public void Change()
        {
            if (Settings.Theme == "ZION" || Settings.Theme == "SKETCH")
            {
                foreach (Transform trans in crossHair.transform)
                    trans.GetComponent<Renderer>().material.color = Color.black;
            }
            else
            {
                foreach (Transform trans in crossHair.transform)
                    trans.GetComponent<Renderer>().material.color = Color.white;
            }
        }
    }
}
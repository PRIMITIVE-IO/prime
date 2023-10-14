using System.Collections;
using Function;
using Items;
using Links;
using Parser;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class CodeEditor : MonoBehaviour
    {
        public TextBox codeText;
        public InputField inputField;
        public Polygon codeBack;
        SemanticController currSemCon;
        public GameObject codeLink;
        bool updateCodeLink;
        Waypoint currentWPLink;

        void Awake()
        {
            codeBack = Items.Items.NewPoly(false);
            codeBack.name = "code back";
            codeBack.DrawRect(550f, 300f, 0f);
            codeBack.transform.SetParent(transform, false);
            codeBack.transform.Rotate(Vector3.right * -90f);
            codeBack.rend.material = Settings.transMat;
            codeBack.rend.material.color = new Color(1f, 1f, 1f, .15f);

            codeText = Items.Items.NewText("", false, 20, TextAnchor.UpperLeft, false);
            codeText.GetComponent<RectTransform>().sizeDelta = new Vector2(5500f, 5000f);
            codeText.transform.localScale = new Vector3(.1f, .1f, .1f);
            codeText.text.horizontalOverflow = HorizontalWrapMode.Wrap;
            codeText.name = "code text";
            codeText.transform.SetParent(codeBack.transform, false);
            codeText.transform.localPosition = new Vector3(10f, 5f, -110f);
            //  codeText.transform.localEulerAngles = Vector3.zero;
            codeText.text.supportRichText = false;

            inputField = codeText.gameObject.AddComponent<InputField>();
            inputField.textComponent = codeText.text;
            inputField.caretWidth = 3;
            inputField.lineType = InputField.LineType.MultiLineNewline;

            codeLink = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            codeLink.name = "code link";
            codeLink.transform.SetParent(transform.parent, false);
            codeLink.GetComponent<Renderer>().material = Settings.transMat;
            codeLink.GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f, .15f);
            codeLink.SetActive(false);

            if (Settings.vrMode)
                codeBack.transform.Rotate(Vector3.right * 25f);
            else
                GetComponent<Canvas>().planeDistance = 10f;
            codeBack.transform.localPosition = new Vector3(20f, -200f, 0f);
            gameObject.SetActive(false);
        }

        public void Open(SemanticController f)
        {
            if (f == null)
                return;

            gameObject.SetActive(true);
            currSemCon = f;
            inputField.text = "";
            StartCoroutine(DelayShow(currSemCon.Original));

            inputField.caretPosition = 0;
            inputField.ActivateInputField();

            if (Settings.vrMode)
            {
                updateCodeLink = true;
                codeLink.SetActive(true);
                currentWPLink = f.GetComponent<FunctionDeclGC>().ioFunct.returnWP;
            }
        }

        IEnumerator DelayShow(string passText)
        {
            // delay so text gets de-highlighted;
            yield return null;
            inputField.text = passText;
        }

        public void Compile()
        {
            currSemCon.ReCompile(codeText.text.text);
        }

        public void Close()
        {
            inputField.text = "";
            inputField.DeactivateInputField();
            currSemCon = null;
            gameObject.SetActive(false);

            if (Settings.vrMode)
            {
                currentWPLink = null;
                updateCodeLink = false;
                codeLink.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (updateCodeLink)
            {
                codeLink.transform.position =
                    Vector3.Lerp(currentWPLink.transform.position, codeBack.transform.position, .5f);
                codeLink.transform.localScale = new Vector3(.5f * Settings.globalScale,
                    Vector3.Distance(currentWPLink.transform.position, codeBack.transform.position) * .5f,
                    .5f * Settings.globalScale);
                codeLink.transform.LookAt(codeBack.transform);
                codeLink.transform.Rotate(Vector3.right * 90f);
            }
        }
    }
}
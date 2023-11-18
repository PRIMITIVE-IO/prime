using System;
using System.Collections;
using System.Collections.Generic;
using Items;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI
{
    public class PrimeMenu : MonoBehaviour
    {
        TextBox title;
        TextBox theme;
        TextBox load;
        TextBox IPS;

        // pause / play;
        public GameObject FF;
        public GameObject Pause;

        TextBox currTheme;
        TextBox currFile;
        public TextBox currIPS;
        GameObject selectedTheme;

        readonly List<GameObject> Themes = new();

        // selection vars;
        Ray ray;
        RaycastHit hit;

        // state vars;
        public bool shown = true;
        bool themesShown;
        public int currMenuItem;

        // calibration vars;
        readonly Vector3 menuCenter = new Vector2(-130f, 30f);
        readonly float indent = 105f;

        void Start()
        {
            PrimeEnv primeEnv = GameObject.FindGameObjectWithTag("PRIMEENV").GetComponent<PrimeEnv>();

            var wPad = 20f;
            var hPad = 25f;
            Vector3 upperLeft = new Vector2(-Screen.width * .5f + wPad, Screen.height * .5f - hPad);

            if (Settings.vrMode)
                upperLeft = menuCenter;

            // TITLE;
            title = Items.Items.NewText("P   R   I   M   E", false, 20, TextAnchor.MiddleLeft, false);
            title.text.font = (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC");
            title.tag = "THEMETEXT";
            title.text.color = new Color(.4f, .4f, .4f, .5f);

            title.transform.SetParent(transform, false);
            title.transform.localEulerAngles = Vector3.zero;
            title.transform.localScale = new Vector3(.2f, .2f, .2f);
            title.transform.localPosition = upperLeft;

            // THEME;
            theme = Items.Items.NewText("Theme:", false, 20, TextAnchor.MiddleLeft, false);
            theme.transform.SetParent(transform, false);
            theme.transform.localEulerAngles = Vector3.zero;
            theme.transform.localScale = new Vector3(.1f, .1f, .1f);
            theme.transform.localPosition = new Vector2(upperLeft.x, upperLeft.y - 35f - 10f);

            NewThemeSelector();
            selectedTheme = Themes[0];
            ShowThemes(false);

            // LOAD;
            load = Items.Items.NewText("Load:", false, 20, TextAnchor.MiddleLeft, false);
            load.transform.SetParent(transform, false);
            load.transform.localEulerAngles = Vector3.zero;
            load.transform.localScale = new Vector3(.1f, .1f, .1f);
            load.transform.localPosition = new Vector2(upperLeft.x, upperLeft.y - 35f * 2f - 10f);

            currFile = Items.Items.NewText(primeEnv.program.name, false, 20, TextAnchor.MiddleLeft, false);
            currFile.transform.SetParent(transform, false);
            currFile.transform.localEulerAngles = Vector3.zero;
            currFile.transform.localScale = new Vector3(.1f, .1f, .1f);
            currFile.transform.localPosition =
                new Vector2(load.transform.localPosition.x + indent, load.transform.localPosition.y);

            // IPS;
            IPS = Items.Items.NewText("IPS:", false, 20, TextAnchor.MiddleLeft, false);
            IPS.transform.SetParent(transform, false);
            IPS.transform.localEulerAngles = Vector3.zero;
            IPS.transform.localScale = new Vector3(.1f, .1f, .1f);
            IPS.transform.localPosition = new Vector2(upperLeft.x, upperLeft.y - 35f * 3f - 10f);

            currIPS = Items.Items.NewText("0.0", false, 20, TextAnchor.MiddleLeft, false);
            currIPS.transform.SetParent(transform, false);
            currIPS.transform.localEulerAngles = Vector3.zero;
            currIPS.transform.localScale = new Vector3(.1f, .1f, .1f);
            currIPS.transform.localPosition =
                new Vector2(IPS.transform.localPosition.x + indent, IPS.transform.localPosition.y);

            // pause / ff;
            FF = new GameObject
            {
                name = "Fast Forward"
            };
            FF.transform.Rotate(Vector3.right * 90f);

            Polygon arr1 = Items.Items.NewPoly(false);
            arr1.transform.SetParent(FF.transform, false);
            arr1.Draw3DPoly(
                new Vector3[3]
                {
                    new(-3f * Settings.globalScale, 0f, 2f * Settings.globalScale), Vector3.zero,
                    new(-3f * Settings.globalScale, 0f, -2f * Settings.globalScale)
                }, new int[3] { 0, 1, 2 });
            arr1.rend.material = Settings.transMat;
            arr1.gameObject.SetActive(false);

            arr1 = Items.Items.NewPoly(false);
            arr1.transform.SetParent(FF.transform, false);
            arr1.Draw3DPoly(
                new Vector3[3]
                {
                    new(-3f * Settings.globalScale, 0f, 2f * Settings.globalScale), Vector3.zero,
                    new(-3f * Settings.globalScale, 0f, -2f * Settings.globalScale)
                }, new int[3] { 0, 1, 2 });
            arr1.rend.material = Settings.transMat;
            arr1.transform.Translate(Vector3.right * 3f * Settings.globalScale);
            arr1.gameObject.SetActive(false);

            // pause;
            Pause = new GameObject
            {
                name = "Pause"
            };
            Pause.transform.Rotate(Vector3.right * 90f);

            Polygon rect1 = Items.Items.NewPoly(false);
            rect1.transform.SetParent(Pause.transform, false);
            rect1.DrawRect(1.5f * Settings.globalScale, 4f * Settings.globalScale, 0f);
            rect1.rend.material = Settings.transMat;
            rect1.transform.Translate(Vector3.right * -1f * Settings.globalScale);
            rect1.gameObject.SetActive(false);

            rect1 = Items.Items.NewPoly(false);
            rect1.transform.SetParent(Pause.transform, false);
            rect1.DrawRect(1.5f * Settings.globalScale, 4f * Settings.globalScale, 0f);
            rect1.rend.material = Settings.transMat;
            rect1.transform.Translate(Vector3.right * 1f * Settings.globalScale);
            rect1.gameObject.SetActive(false);
        }

        public void Show(bool passShown)
        {
            shown = passShown;
            StartCoroutine(Bring(shown));
        }

        void Shower(bool show)
        {
            title.gameObject.SetActive(show);
            theme.gameObject.SetActive(show);
            load.gameObject.SetActive(show);
            IPS.gameObject.SetActive(show);

            currFile.gameObject.SetActive(show);
            currIPS.gameObject.SetActive(show);
            selectedTheme.transform.parent.gameObject.SetActive(show);
        }

        IEnumerator Bring(bool forward)
        {
            Shower(true);
            var endZ = .5f;
            if (!forward)
                endZ = .7f;

            // animate;
            Canvas can = GetComponent<Canvas>();
            for (var ii = 0; ii > 1; ii--)
            {
                can.planeDistance = Mathf.Lerp(can.planeDistance, endZ, 1f / ii);
                // yield return new WaitForFixedUpdate();
                yield return null;
            }

            // on complete;
            can.planeDistance = endZ;
            Shower(shown);
        }

        void NewThemeSelector()
        {
            GameObject primeTheme = NewBox("PRIME", (Font)Resources.Load("Fonts/ROBOTO-THIN"), Color.black,
                new Color(100f / 255f, 200f / 255f, 240f / 255f, 1f), new Color(20f / 255f, 70f / 255f, 130f / 255f, 1f));
            Themes.Add(primeTheme);
            primeTheme.transform.parent.SetParent(transform, false);

            GameObject tronTheme = NewBox("TRON", (Font)Resources.Load("Fonts/FLYNN"),
                new Color(0f / 255f, 68f / 255f, 165f / 255f, 1f), new Color(100f / 255f, 200f / 255f, 240f / 255f, 1f),
                new Color(20f / 255f, 70f / 255f, 130f / 255f, 1f));
            Themes.Add(tronTheme);
            tronTheme.transform.parent.SetParent(transform, false);

            GameObject zionTheme = NewBox("ZION", (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC"),
                new Color(235f / 255f, 235f / 255f, 235f / 255f, 1f), Color.black,
                new Color(215f / 255f, 215f / 255f, 215f / 255f, 1f));
            Themes.Add(zionTheme);
            zionTheme.transform.parent.SetParent(transform, false);

            GameObject blueprintTheme = NewBox("BLUEPRINT", (Font)Resources.Load("Fonts/FFF_Tusj"),
                new Color(190f / 255f, 200f / 255f, 255f / 255f, 1f), Color.white,
                new Color(130f / 255f, 130f / 255f, 250f / 255f, 1f));
            Themes.Add(blueprintTheme);
            blueprintTheme.transform.parent.SetParent(transform, false);

            GameObject sketchTheme = NewBox("SKETCH", (Font)Resources.Load("Fonts/DANIEL"),
                new Color(240f / 255f, 230f / 255f, 190f / 255f, 1f), Color.black,
                new Color(250f / 255f, 240f / 255f, 200f / 255f, 1f));
            Themes.Add(sketchTheme);
            sketchTheme.transform.parent.SetParent(transform, false);

            GameObject l33tTheme = NewBox("L33T", (Font)Resources.Load("Fonts/JLSSPACEGOTHICR_NC"),
                new Color(.1f, .1f, .1f, 1f), Color.green, Color.yellow);
            Themes.Add(l33tTheme);
            l33tTheme.transform.parent.SetParent(transform, false);
        }

        void ShowThemes(bool show)
        {
            themesShown = show;
            selectedTheme.transform.parent.localPosition = new Vector3(theme.transform.localPosition.x + indent - 10f,
                theme.transform.localPosition.y, -2f);
            selectedTheme.transform.parent.gameObject.SetActive(true);

            if (!show)
            {
                foreach (GameObject p in Themes)
                    if (p != selectedTheme)
                        p.transform.parent.gameObject.SetActive(false);
            }
            else
            {
                var startInd = Themes.IndexOf(selectedTheme);
                var currInd = startInd + 1;
                Transform prev = selectedTheme.transform;
                if (currInd >= Themes.Count)
                    currInd = 0;
                for (var ii = 1; ii < Themes.Count; ii++)
                {
                    Themes[currInd].transform.parent.gameObject.SetActive(true);
                    Themes[currInd].transform.parent.localPosition = prev.parent.localPosition;
                    while (prev.GetComponent<Renderer>().bounds
                           .Intersects(Themes[currInd].transform.GetComponent<Renderer>().bounds))
                        Themes[currInd].transform.parent.Translate(Vector3.forward * 1f * Settings.globalScale);

                    prev = Themes[currInd].transform;
                    currInd++;
                    if (currInd >= Themes.Count)
                        currInd = 0;
                }
            }
        }

        GameObject NewBox(string passName, Font passFont, Color c1, Color c2, Color c3)
        {
            var H = 25f;
            var W = 180f;

            var verts = new Vector3[4];
            verts[0] = new Vector3(0f, 0f, H * .5f);
            verts[1] = new Vector3(W, 0f, H * .5f);
            verts[2] = new Vector3(W, 0f, -H * .5f);
            verts[3] = new Vector3(0f, 0f, -H * .5f);

            GameObject themeInt = new()
            {
                name = passName
            };
            GameObject brick = GameObject.CreatePrimitive(PrimitiveType.Cube);
            brick.name = "ThemeBox";
            brick.transform.localScale = new Vector3(W, 1f, H);
            brick.GetComponent<Renderer>().material = Settings.backMat;
            brick.GetComponent<Renderer>().material.color = c1;
            brick.transform.SetParent(themeInt.transform);
            brick.transform.Translate(Vector3.right * W * .5f);
            brick.tag = "THEMEBOX";

            var w2 = 8f;
            var slant = 5f;
            verts = new Vector3[4];
            verts[0] = new Vector3(0f, 0f, H * .5f);
            verts[1] = new Vector3(w2, 0f, H * .5f);
            verts[2] = new Vector3(slant + w2, 0f, -H * .5f);
            verts[3] = new Vector3(slant, 0f, -H * .5f);

            Polygon paralGm = Items.Items.NewPoly(false);
            paralGm.Draw3DPoly(verts, new int[6] { 0, 2, 1, 0, 3, 2 });
            paralGm.rend.material = Settings.mainMat;
            paralGm.rend.material.color = c2;
            paralGm.transform.SetParent(themeInt.transform, false);
            paralGm.transform.Translate(Vector3.right * (W - 20f - w2));
            paralGm.transform.Translate(Vector3.down * 3f);

            paralGm = Items.Items.NewPoly(false);
            paralGm.Draw3DPoly(verts, new int[6] { 0, 2, 1, 0, 3, 2 });
            paralGm.rend.material = Settings.mainMat;
            paralGm.rend.material.color = c3;
            paralGm.transform.SetParent(themeInt.transform, false);
            paralGm.transform.Translate(Vector3.right * (W - 20f));
            paralGm.transform.Translate(Vector3.down * 3f);

            themeInt.transform.Rotate(Vector3.right * 90f);

            currTheme = Items.Items.NewText(passName, false, 20, TextAnchor.MiddleLeft, true);
            currTheme.text.font = passFont;
            currTheme.tag = "THEMETEXT";
            currTheme.text.color = c2;
            if (passName == "ZION")
            {
                currTheme.text.color = Color.white;
                currTheme.SetFont(Convert.ToInt16(currTheme.text.fontSize * 1.1f));
                Outline oL = currTheme.gameObject.AddComponent<Outline>();
                oL.effectColor = Color.black;
                oL.effectDistance = new Vector2(3f, 3f);
            }

            currTheme.transform.SetParent(themeInt.transform, false);
            currTheme.transform.localEulerAngles = Vector3.zero;
            currTheme.transform.Rotate(Vector3.right * -90f);
            currTheme.transform.localScale = new Vector3(.1f, .1f, .1f);
            currTheme.transform.Translate(Vector3.forward * -3f);
            currTheme.transform.Translate(Vector3.right * 10f);

            return brick;
        }

        public void ScrollTheme(bool up)
        {
            var currInd = Themes.IndexOf(selectedTheme);

            if (up)
                currInd--;
            else
                currInd++;
            if (currInd >= Themes.Count)
                currInd = 0;
            if (currInd < 0)
                currInd = Themes.Count - 1;

            selectedTheme = Themes[currInd];
            ShowThemes(false);


            Settings.ResetTheme(selectedTheme.transform.parent.GetChild(3).GetComponent<Text>().text);
        }

        public void ScrollMenuItemDown()
        {
            if (currMenuItem == 0)
                foreach (GameObject tm in Themes)
                    tm.transform.parent.localPosition = new Vector3(tm.transform.parent.localPosition.x,
                        tm.transform.parent.localPosition.y, 10f);
            else if (currMenuItem == 1)
                currFile.transform.localPosition = new Vector3(currFile.transform.localPosition.x,
                    currFile.transform.localPosition.y, 0f);
            else if (currMenuItem == 2)
                currIPS.transform.localPosition =
                    new Vector3(currIPS.transform.localPosition.x, currIPS.transform.localPosition.y, 0f);

            currMenuItem++;
            if (currMenuItem > 2)
                currMenuItem = 0;

            if (currMenuItem == 0)
                foreach (GameObject tm in Themes)
                    tm.transform.parent.localPosition = new Vector3(tm.transform.parent.localPosition.x,
                        tm.transform.parent.localPosition.y, 0f);
            else if (currMenuItem == 1)
                currFile.transform.localPosition = new Vector3(currFile.transform.localPosition.x,
                    currFile.transform.localPosition.y, -10f);
            else if (currMenuItem == 2)
                currIPS.transform.localPosition =
                    new Vector3(currIPS.transform.localPosition.x, currIPS.transform.localPosition.y, -10f);
        }

        public void FadeOut(GameObject passGO)
        {
            Polygon tempPoly;
            Color startColor = new(1f, 1f, 1f, .5f);
            Color endColor = new(1f, 1f, 1f, 0f);
            if (Settings.Theme == "ZION" || Settings.Theme == "SKETCH")
            {
                startColor = new Color(0f, 0f, 0f, .5f);
                endColor = new Color(0f, 0f, 0f, 0f);
            }

            foreach (Transform child in passGO.transform)
            {
                tempPoly = child.GetComponent<Polygon>();
                tempPoly.gameObject.SetActive(true);
                tempPoly.colorList[0] = endColor;
                tempPoly.colorList[1] = startColor;
                tempPoly.SetState(1, 0);
                tempPoly.SetState(0, 120);
            }
        }

        public void SetIPS()
        {
            if (Settings.realCountDown == 0)
                currIPS.Set("0.0");
            else
                currIPS.Set((Mathf.Round(1f / (Settings.realCountDown * .002f)) * .1f).ToString());
        }

        void Update()
        {
            // MOUSE..............
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (Physics.Raycast(ray, out hit, Mathf.Infinity))
                    if (hit.transform.tag == "THEMEBOX")
                    {
                        if (hit.transform.gameObject != selectedTheme)
                        {
                            //CHANGE THEME;
                            selectedTheme = hit.transform.gameObject;
                            Settings.ResetTheme(hit.transform.parent.GetChild(3).GetComponent<Text>().text);
                        }

                        ShowThemes(!themesShown);
                    }
            }
        }
    }
}
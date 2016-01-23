using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEngine;
using UnityEngine.UI;
public class CodeEditor : MonoBehaviour {

    public Text codeText;
    public Polygon codeBack;
    SemanticController currSemCon;

    void Start() {
        codeBack = Items.NewPoly(false);
        codeBack.DrawRect(550f, 300f);
        codeBack.transform.SetParent(transform, false);
        codeBack.transform.Rotate(Vector3.right * -90f);
        codeBack.rend.material = Settings.transMat;
        codeBack.rend.material.color = new Color(1f, 1f, 1f, .15f);

        codeText = Items.NewText("", false, 20, TextAnchor.UpperLeft);
        codeText.GetComponent<RectTransform>().sizeDelta = new Vector2(5500f, 5000f);
        codeText.transform.localScale = new Vector3(.1f, .1f, .1f);
        codeText.horizontalOverflow = HorizontalWrapMode.Wrap;
        codeText.name = "code text";
        codeText.transform.SetParent(codeBack.transform, false);
        codeText.transform.localPosition = new Vector3(10f, 5f, -110f);
        //  codeText.transform.localEulerAngles = Vector3.zero;

        if (Settings.vrMode)
            codeBack.transform.Rotate(Vector3.right * 25f);
        codeBack.transform.localPosition = new Vector3(20f, -200f, 0f);
        gameObject.SetActive(false);

    }

    public void Open(SemanticController f) {
        if (f == null)
            return;

        gameObject.SetActive(true);
        currSemCon = f;
        codeText.text = currSemCon.Original;

    }

    public void Compile() {
        currSemCon.ReCompile(codeText.text);
    }

    public void Close() {
        codeText.text = "";
        currSemCon = null;
        gameObject.SetActive(false);

    }

}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEngine;
using UnityEngine.UI;
public class CodeEditor : MonoBehaviour {
    public GameObject CloneInputField;

    List<GameObject> clones = new List<GameObject>();
    List<SemanticController> cloneSCs = new List<SemanticController>();

    void Start() {
        if (Settings.globalScale == 1f)
            transform.GetChild(0).localScale = new Vector3(.5f, .5f, .5f);
        else
            transform.GetChild(0).localScale = new Vector3(Settings.globalScale * 2f, Settings.globalScale * 2f, Settings.globalScale * 2f);
    }

    public void Open(SemanticController f) {
        if (f == null)
            return;
        GameObject g = Instantiate(CloneInputField);
        g.transform.SetParent(transform);
        g.name = f.name;

        clones.Add(g);
        cloneSCs.Add(f);


        GameObject gChild = g.transform.GetChild(0).gameObject;


        InputField inp = gChild.GetComponent<InputField>();
        inp.text = f.Original;

        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(.5f, .5f);
        rt.anchorMax = new Vector2(.5f, .5f);
        //rt.localPosition = Input.mousePosition;
        //rt.anchorMin = Input.mousePosition.normalized;
        //rt.anchorMax = Input.mousePosition.normalized;
        rt.anchoredPosition = Vector2.zero;
        g.SetActive(true);
    }

    public void Compile(GameObject obj) {
        GameObject gc = obj.transform.GetChild(0).gameObject;

        InputField inp = gc.GetComponent<InputField>();

        cloneSCs[clones.IndexOf(obj)].ReCompile(inp.text);

        Close(obj);
    }

    public void Close(GameObject close) {
        cloneSCs.RemoveAt(clones.IndexOf(close));
        clones.Remove(close);
        Destroy(close);
    }

    public void CloseAll() {
        cloneSCs.Clear();
        for (int ii = 0; ii < clones.Count; ii++) {
            Destroy(clones[ii]);
        }

        clones.Clear();
    }

}

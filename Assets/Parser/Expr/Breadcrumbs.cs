using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class Breadcrumbs {

    public enum BType {
        Enter,
        Exit
    }

    public float AnimationTime(int index) {
        return Settings.solveCountDown * Mathf.Exp(-RecursiveDepths[index] * RecursiveDepths[index]);
    }

    //first int is val, second is tag.
    private List<KeyValuePair<KeyValuePair<MonoBehaviour, int[]>, BType>> list = new List<KeyValuePair<KeyValuePair<MonoBehaviour, int[]>, BType>>();
    public List<int> RecursiveDepths = new List<int>();

    public int crumb;
    public int jumpPoint = 0;

    public GameObject Clock;

    Polygon circ;
    Polygon tick;
    public GameObject tickGO;
    public GameObject endTickGO;
    public GameObject jumpTickGO;
    Color mColor;
    TextBox errText;

    List<GameObject> events = new List<GameObject>();

    float prct;
    float errMt = 0f;
    float total = 360f;

    public void NewClock() {
        // solve timeline;
        Clock = new GameObject();
        mColor = new Color(1f, 1f, 1f, .4f);
        if (Settings.Theme == "ZION" || Settings.Theme == "SKETCH")
            mColor = new Color(0f, 0f, 0f, .4f);

        circ = Items.NewPoly(false);
        circ.transform.SetParent(Clock.transform, false);
        circ.rend.material = Settings.transMat;
        circ.rend.material.color = mColor;

        tickGO = new GameObject();
        tickGO.transform.SetParent(Clock.transform, false);

        tick = Items.NewPoly(false);
        tick.transform.SetParent(tickGO.transform, false);
        tick.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, 6f * Settings.globalScale) }, .7f * Settings.globalScale, false, 2);
        tick.rend.material = Settings.transMat;
        tick.rend.material.color = mColor;

        jumpTickGO = new GameObject();
        jumpTickGO.transform.SetParent(Clock.transform, false);

        Polygon jumpTick = Items.NewPoly(false);
        jumpTick.transform.SetParent(jumpTickGO.transform, false);
        jumpTick.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, 10f * Settings.globalScale) }, .5f * Settings.globalScale, false, 2);
        jumpTick.rend.material = Settings.transMat;
        jumpTick.rend.material.color = mColor;
        jumpTick.transform.Translate(Vector3.forward * 10f * Settings.globalScale);
        jumpTickGO.SetActive(false);

        endTickGO = new GameObject();
        endTickGO.transform.SetParent(Clock.transform, false);

        Polygon endTick = Items.NewPoly(false);
        endTick.transform.SetParent(endTickGO.transform, false);
        endTick.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, 6f * Settings.globalScale) }, .7f * Settings.globalScale, false, 2);
        endTick.rend.material = Settings.transMat;
        endTick.rend.material.color = mColor;

        errText = Items.NewText("Error", false, 20, TextAnchor.MiddleLeft, true);
        errText.transform.SetParent(endTick.transform, false);
        errText.transform.Translate(Vector3.up * 8f * Settings.globalScale);
        errText.transform.Rotate(Vector3.forward * 90f);
        errText.text.color = Settings.errorColor;
        errText.gameObject.SetActive(false);

    }

    public void SetClock(float r, bool start) {
        prct = (total * (float)crumb) / (360f * (float)Count);
        if (circ.curPrct - (1f - prct - errMt) > .001f || start) {
            // update clock every 0.1% change;
            circ.curPrct = (1f - prct - errMt);
            circ.DrawRing(r - .1f * Settings.globalScale, r + .1f * Settings.globalScale, 1f - prct - errMt, 0f);
            circ.transform.localEulerAngles = new Vector3(0f, -(1f - prct) * 360f, 0f);
            tickGO.transform.localEulerAngles = new Vector3(0f, (prct) * 360f, 0f);
        }
    }

    public void SetErrorCondition() {
        endTickGO.transform.Rotate(Vector3.up * -10f);
        endTickGO.transform.GetChild(0).GetComponent<Polygon>().rend.material.color = Settings.errorColor;
        errMt = 10f / 360f;
        total = 350f;
        errText.gameObject.SetActive(true);
        if (Object(Count - 1).GetComponent<Function>())
            errText.Set(errText.text.ToString() + Object(Count - 1).GetComponent<Function>().GetIOFunct().parentFunctCont.name.ToString());
        circ.curPrct = 1f - errMt;
    }

    public void SetColor(Color passColor) {
        circ.rend.material.color = passColor;
        tick.rend.material.color = passColor;
    }

    public void LoadEvents(float r) {
        FunctCont tempFC;
        GameObject newTickGO;
        bool skip;
        for (int ii = 0; ii < Count; ++ii)
            if (Object(ii).GetComponent<FunctCont>()) {
                tempFC = Object(ii).GetComponent<FunctCont>();
                skip = false;
                foreach (GameObject go in events)
                    if (go.name == tempFC.name) {
                        if ((float)ii / (float)Count * total - go.transform.localEulerAngles.y > 30f) {
                            newTickGO = NewTick(tempFC.name, r);
                            newTickGO.transform.SetParent(Clock.transform, false);
                            events.Insert(0, newTickGO);
                            newTickGO.transform.localEulerAngles = new Vector3(0f, (float)ii / (float)Count * total, 0f);
                        }
                        skip = true;
                        break;
                    }

                if (!skip) {
                    newTickGO = NewTick(tempFC.name, r);
                    newTickGO.transform.SetParent(Clock.transform, false);
                    events.Insert(0, newTickGO);
                    newTickGO.transform.localEulerAngles = new Vector3(0f, (float)ii / (float)Count * total, 0f);
                }
            }
    }

    GameObject NewTick(string passName, float r) {
        GameObject newTickGO = new GameObject();
        newTickGO.name = passName;

        Polygon mk = Items.NewPoly(false);
        mk.transform.SetParent(newTickGO.transform, false);
        mk.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, 1f * Settings.globalScale) }, .3f * Settings.globalScale, false, 2);
        mk.rend.material = Settings.transMat;
        mk.rend.material.color = mColor;
        mk.transform.Translate(Vector3.forward * (r - .5f * Settings.globalScale));

        TextBox label = Items.NewText(passName, false, 20, TextAnchor.MiddleLeft, true);
        label.transform.SetParent(newTickGO.transform, false);
        label.transform.Translate(Vector3.up * (r + 1f * Settings.globalScale));
        label.transform.Rotate(Vector3.forward * 90f);
        label.gameObject.SetActive(false);

        return newTickGO;
    }

    public int Count
    {
        get
        {
            return list.Count;
        }
    }

    public MonoBehaviour Object(int i) {
        return list[i].Key.Key;
    }

    public int[] Val(int i) {
        return list[i].Key.Value;
    }

    public BType Tag(int i) {
        return list[i].Value;
    }

    public void Add(MonoBehaviour obj, BType tag) {
        if (obj is FunctionDeclSemanticController)
            RecursiveDepths.Add((obj as FunctionDeclSemanticController).RecursiveDepth);
        else if (obj is LinkGroup && (obj as LinkGroup).parentFunctC)
            RecursiveDepths.Add((obj as LinkGroup).parentFunctC.GetComponent<FunctionDeclSemanticController>().RecursiveDepth);
        else
            RecursiveDepths.Add(0);

        list.Add(new KeyValuePair<KeyValuePair<MonoBehaviour, int[]>, BType>(new KeyValuePair<MonoBehaviour, int[]>(obj, null), tag));
    }

    public void Add(MonoBehaviour obj, BType tag, params int[] vals) {
        if (obj is FunctionDeclSemanticController)
            RecursiveDepths.Add((obj as FunctionDeclSemanticController).RecursiveDepth);
        else if (obj is LinkGroup && (obj as LinkGroup).parentFunctC)
            RecursiveDepths.Add((obj as LinkGroup).parentFunctC.GetComponent<FunctionDeclSemanticController>().RecursiveDepth);
        else
            RecursiveDepths.Add(0);

        list.Add(new KeyValuePair<KeyValuePair<MonoBehaviour, int[]>, BType>(new KeyValuePair<MonoBehaviour, int[]>(obj, vals), tag));
    }

    //public Breadcrumbs(SemanticController obj, int val, int tag) {
    //    Object = obj;
    //    Val = val;
    //    Tag = tag;
    //}

}

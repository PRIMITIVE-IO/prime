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
        return Settings.countDown * Mathf.Exp(-RecursiveDepths[index] * RecursiveDepths[index]);
    }

    //first int is val, second is tag.
    private List<KeyValuePair<KeyValuePair<Controller, int[]>, BType>> list = new List<KeyValuePair<KeyValuePair<Controller, int[]>, BType>>();
    public List<int> RecursiveDepths = new List<int>();

    public int crumb;
    public int jumpPoint = 0;

    public GameObject NewClock() {
        // solve timeline;
        GameObject timeLine = new GameObject();

        Polygon line = Items.NewPoly(false);
        line.transform.SetParent(timeLine.transform, false);
        line.rend.material = Settings.transMat;
        line.rend.material.color = new Color(1f, 1f, 1f, .4f);

        GameObject tickGO = new GameObject();
        tickGO.transform.SetParent(timeLine.transform, false);

        Polygon tick = Items.NewPoly(false);
        tick.transform.SetParent(tickGO.transform, false);
        tick.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, 6f * Settings.globalScale) }, 1f * Settings.globalScale, false);
        tick.rend.material = Settings.transMat;
        tick.rend.material.color = new Color(1f, 1f, 1f, .4f);

        GameObject endTickGO = new GameObject();
        endTickGO.transform.SetParent(timeLine.transform, false);

        Polygon endTick = Items.NewPoly(false);
        endTick.transform.SetParent(endTickGO.transform, false);
        endTick.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, 6f * Settings.globalScale) }, 1f * Settings.globalScale, false);
        endTick.rend.material = Settings.transMat;
        endTick.rend.material.color = new Color(1f, 1f, 1f, .4f);

        Text errText = Items.NewText("Error", false, 20, TextAnchor.MiddleLeft);
        errText.transform.SetParent(endTick.transform, false);
        errText.transform.Translate(Vector3.up * 8f * Settings.globalScale);
        errText.transform.Rotate(Vector3.forward * 90f);
        errText.color = Settings.errorColor;
        errText.gameObject.SetActive(false);

        return timeLine;

    }

    public int Count
    {
        get
        {
            return list.Count;
        }
    }

    public Controller Object(int i) {
        return list[i].Key.Key;
    }

    public int[] Val(int i) {
        return list[i].Key.Value;
    }

    public BType Tag(int i) {
        return list[i].Value;
    }

    public void Add(Controller obj, BType tag) {
        if (obj is FunctionDeclSemanticController)
            RecursiveDepths.Add((obj as FunctionDeclSemanticController).RecursiveDepth);
        else if (obj is LinkGroup && (obj as LinkGroup).parentFunctC)
            RecursiveDepths.Add((obj as LinkGroup).parentFunctC.GetComponent<FunctionDeclSemanticController>().RecursiveDepth);
        else
            RecursiveDepths.Add(0);

        list.Add(new KeyValuePair<KeyValuePair<Controller, int[]>, BType>(new KeyValuePair<Controller, int[]>(obj, null), tag));
    }

    public void Add(Controller obj, BType tag, params int[] vals) {
        if (obj is FunctionDeclSemanticController)
            RecursiveDepths.Add((obj as FunctionDeclSemanticController).RecursiveDepth);
        else if (obj is LinkGroup && (obj as LinkGroup).parentFunctC)
            RecursiveDepths.Add((obj as LinkGroup).parentFunctC.GetComponent<FunctionDeclSemanticController>().RecursiveDepth);
        else
            RecursiveDepths.Add(0);

        list.Add(new KeyValuePair<KeyValuePair<Controller, int[]>, BType>(new KeyValuePair<Controller, int[]>(obj, vals), tag));
    }

    //public Breadcrumbs(SemanticController obj, int val, int tag) {
    //    Object = obj;
    //    Val = val;
    //    Tag = tag;
    //}

}

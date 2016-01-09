using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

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

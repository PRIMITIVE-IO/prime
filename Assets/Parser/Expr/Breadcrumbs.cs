using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class Breadcrumbs {

    public enum BType {
        Enter,
        Exit
    }

    //first int is val, second is tag.
    private List<KeyValuePair<KeyValuePair<Controller, int[]>, BType>> list = new List<KeyValuePair<KeyValuePair<Controller, int[]>, BType>>();

    public int Count {
        get {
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
        list.Add(new KeyValuePair<KeyValuePair<Controller, int[]>, BType>(new KeyValuePair<Controller, int[]>(obj, null), tag));
    }

    public void Add(Controller obj, BType tag, params int[] vals) {
        list.Add(new KeyValuePair<KeyValuePair<Controller, int[]>, BType>(new KeyValuePair<Controller, int[]>(obj, vals), tag));
    } 

    //public Breadcrumbs(SemanticController obj, int val, int tag) {
    //    Object = obj;
    //    Val = val;
    //    Tag = tag;
    //}

}

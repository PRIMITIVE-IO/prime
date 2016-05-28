using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class SubSC : ExprListSC {

    public int a1;
    public int a2;

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs) {
        return TypeTwoEval(table, breadcrumbs, "-");
    }


}


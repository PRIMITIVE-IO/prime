using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class ModSemanticController : ExprListSemanticController {

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs) {
        int a1;
        int a2;

        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

        a1 = Children[1].Evaluate(table, breadcrumbs);

        a2 = Children[2].Evaluate(table, breadcrumbs);

        val = a1 % a2;

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a1, a2, val);

        return a1 % a2;
    }


}


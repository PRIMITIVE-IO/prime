using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class ModSemanticController : ExprListSemanticController
{
    public int a1;
    public int a2;

    public override int Evaluate(SortedDictionary<string, int> table, List<SemanticController> breadcrumbs)
    {
        breadcrumbs.Add(this);

        a1 = Children[1].Evaluate(table, breadcrumbs);

        a2 = Children[2].Evaluate(table, breadcrumbs);

        val = a1 % a2;
        return a1 % a2;
    }


}


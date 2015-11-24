using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class AddSemanticController : ExprListSemanticController
{
    public int a1;
    public int a2;
    public override int Evaluate(SortedDictionary<string, int> table, List<SemanticController> breadcrumbs)
    {
        breadcrumbs.Add(this);

        int sum = 0;

        a1 = Children[1].Evaluate(table, breadcrumbs);
        sum += a1;

        a2 = Children[2].Evaluate(table, breadcrumbs);
        sum += a2;

        val = sum;
        return sum;
    }


}


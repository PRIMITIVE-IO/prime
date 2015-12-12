using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class AddSemanticController : ExprListSemanticController
{
    public int a1;
    public int a2;
    public override int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));

        int sum = 0;

        a1 = Children[1].Evaluate(table, breadcrumbs);
        sum += a1;

        a2 = Children[2].Evaluate(table, breadcrumbs);
        sum += a2;

        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 1));

        val = sum;
        return sum;
    }


}


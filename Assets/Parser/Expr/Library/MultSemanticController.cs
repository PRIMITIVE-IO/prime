using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class MultSemanticController : ExprListSemanticController
{
    public int a1;
    public int a2;

    public override int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));

        int prod = 1;

        a1 = Children[1].Evaluate(table, breadcrumbs);
        prod *= a1;

        a2 = Children[2].Evaluate(table, breadcrumbs);
        prod *= a2;


        val = prod;

        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 1));

        return prod;
    }


}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class CompSemanticController : ExprListSemanticController
{
    public int c1;
    public int c2;

    public override int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));

        int indx = 5;

        c1 = Children[1].Evaluate(table, breadcrumbs);
        c2 = Children[2].Evaluate(table, breadcrumbs);
        if (c1 < c2)
        {
            indx = 3;
        }
        else if (c1 == c2)
        {
            indx = 4;
        }

        val = Children[indx].Evaluate(table, breadcrumbs);
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 1));
        return val;

    }


}


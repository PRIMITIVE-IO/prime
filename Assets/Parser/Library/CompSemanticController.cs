using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class CompSemanticController : ExprListSemanticController
{
    public int c1;
    public int c2;

    public override int Evaluate(SortedDictionary<string, int> table, List<SemanticController> breadcrumbs)
    {
        breadcrumbs.Add(this);

        c1 = Children[1].Evaluate(table, breadcrumbs);
        c2 = Children[2].Evaluate(table, breadcrumbs);
        if (c1 < c2)
        {
            val = Children[3].Evaluate(table, breadcrumbs);
            return Children[3].Evaluate(table, breadcrumbs);
        }
        else if (c1 == c2)
        {
            val = Children[4].Evaluate(table, breadcrumbs);
            return Children[4].Evaluate(table, breadcrumbs);
        }
        else
        {
            val = Children[5].Evaluate(table, breadcrumbs);
            return Children[5].Evaluate(table, breadcrumbs);
        }
    }


}


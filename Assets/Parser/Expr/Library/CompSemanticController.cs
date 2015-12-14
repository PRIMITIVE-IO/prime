using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class CompSemanticController : ExprListSemanticController
{
    

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
    {
        int c1;
        int c2;

        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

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
        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, c1, c2, val);
        return val;

    }


}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class MultSemanticController : ExprListSemanticController
{
    

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
    {
        int a1;
        int a2;

        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

        int prod = 1;

        a1 = Children[1].Evaluate(table, breadcrumbs);
        prod *= a1;

        a2 = Children[2].Evaluate(table, breadcrumbs);
        prod *= a2;

        val = prod;

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a1, a2, prod);

        return prod;
    }


}


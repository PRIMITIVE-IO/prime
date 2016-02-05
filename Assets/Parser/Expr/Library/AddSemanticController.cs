using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class AddSemanticController : ExprListSemanticController {

    public int a1;
    public int a2;

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSemanticController psc) {
        //breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

        int sum = 0;

        LinkGroup links1 = psc.LC.Links(this, Children[1]);
        LinkGroup links2 = psc.LC.Links(this, Children[2]);

        breadcrumbs.Add(links1, Breadcrumbs.BType.Enter);
        a1 = Children[1].Evaluate(table, breadcrumbs, psc);
        sum += a1;
        breadcrumbs.Add(links1, Breadcrumbs.BType.Exit, a1);

        breadcrumbs.Add(links2, Breadcrumbs.BType.Enter);
        a2 = Children[2].Evaluate(table, breadcrumbs, psc);
        sum += a2;
        breadcrumbs.Add(links2, Breadcrumbs.BType.Exit, a2);

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a1, a2, sum);

        val = sum;
        return sum;
    }
    
}


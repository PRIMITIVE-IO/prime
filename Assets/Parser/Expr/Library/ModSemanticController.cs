using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class ModSemanticController : ExprListSemanticController {

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSemanticController psc) {
        int a1;
        int a2;

        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);


        LinkGroup links1 = psc.LC.Links(this, Children[1]);
        LinkGroup links2 = psc.LC.Links(this, Children[2]);

        breadcrumbs.Add(links1, Breadcrumbs.BType.Enter);
        a1 = Children[1].Evaluate(table, breadcrumbs, psc);
        breadcrumbs.Add(links1, Breadcrumbs.BType.Exit, a1);

        breadcrumbs.Add(links2, Breadcrumbs.BType.Enter);
        a2 = Children[2].Evaluate(table, breadcrumbs, psc);
        breadcrumbs.Add(links2, Breadcrumbs.BType.Exit, a2);

        val = a1 % a2;

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a1, a2, val);

        return a1 % a2;
    }


}


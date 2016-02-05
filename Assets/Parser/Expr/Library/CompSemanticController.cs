using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class CompSemanticController : ExprListSemanticController {
    public int c1;
    public int c2;

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSemanticController psc) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

        int indx = 5;


        LinkGroup links1 = psc.LC.Links(this, Children[1]);
        LinkGroup links2 = psc.LC.Links(this, Children[2]);

        breadcrumbs.Add(links1, Breadcrumbs.BType.Enter);
        c1 = Children[1].Evaluate(table, breadcrumbs, psc);
        breadcrumbs.Add(links1, Breadcrumbs.BType.Exit, c1);

        breadcrumbs.Add(links2, Breadcrumbs.BType.Enter);
        c2 = Children[2].Evaluate(table, breadcrumbs, psc);
        breadcrumbs.Add(links2, Breadcrumbs.BType.Exit, c2);

        if (c1 < c2) {
            indx = 3;
        }
        else if (c1 == c2) {
            indx = 4;
        }

        LinkGroup links3 = psc.LC.Links(this, Children[indx]);

        breadcrumbs.Add(links3, Breadcrumbs.BType.Enter);
        val = Children[indx].Evaluate(table, breadcrumbs, psc);
        breadcrumbs.Add(links3, Breadcrumbs.BType.Exit, val);

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, c1, c2, val);
        return val;

    }


}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class CallSC : ExprListSC {

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSC psc) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
        int[] args = new int[Children.Count - 1];

        for (int i = 1; i < Children.Count; ++i)
            args[i - 1] = Children[i].Evaluate(table, breadcrumbs, psc);

        var k = ST.GetSC(symb, scope);

        LinkGroup links = psc.LC.Links(this, k);
        breadcrumbs.Add(links, Breadcrumbs.BType.Enter, args);

        int ret = 0;
        if (k is FunctionDeclSC) {
            var cast = (FunctionDeclSC)k;
            ++ParentFunction.RecursiveDepth;
            ret = cast.Evaluate(args.ToList(), breadcrumbs, psc);
            --ParentFunction.RecursiveDepth;
        }
        else
            ret = ((ValDeclSemanticController)k).value;

        breadcrumbs.Add(links, Breadcrumbs.BType.Exit, ret);

        val = ret;

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, ret);

        return ret;
    }
}


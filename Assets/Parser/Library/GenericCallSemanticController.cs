using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class GenericCallSemanticController : ExprListSemanticController
{
    public List<int> Args = new List<int>(); //needs to be more general later.

    public override int Evaluate(SortedDictionary<string, int> table, List<SemanticController> breadcrumbs)
    {
        breadcrumbs.Add(this);
        List<int> args = new List<int>();

        Args = args;
    
        for (int i = 1; i < Children.Count; ++i)
        {
            args.Add(Children[i].Evaluate(table, breadcrumbs));
        }

        var k = ST.GetSC(symb, scope);
        int ret = ((FunctionDeclSemanticController)k).Evaluate(args, breadcrumbs);

        val = ret;
        return ret;
    }
}


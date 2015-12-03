using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class GenericCallSemanticController : ExprListSemanticController
{
    public List<int> Args = new List<int>(); //needs to be more general later.

    public override int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));
        List<int> args = new List<int>();

        Args = args;
    
        for (int i = 1; i < Children.Count; ++i)
        {
            args.Add(Children[i].Evaluate(table, breadcrumbs));
        }

        var k = ST.GetSC(symb, scope);

        Main m = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        LinkGroup links = m.LC.links[new KeyValuePair<SemanticController, SemanticController>(this, ((FunctionDeclSemanticController)k))];
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(links, 0));


        int ret = ((FunctionDeclSemanticController)k).Evaluate(args, breadcrumbs);

        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(links, 1));

        val = ret;

        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 1));

        return ret;
    }
}


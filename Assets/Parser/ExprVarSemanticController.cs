using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprVarSemanticController : ExprSemanticController
{
    public string ID;
    public string Scope;
    //note. It is probably impossible to reference a 0 argument function without using parens. 
    // it should not be like this. fix later.

    public override int Evaluate(SortedDictionary<string, int> table, List<SemanticController> breadcrumbs)
    {
        breadcrumbs.Add(this);

        val = table[ID];
        return table[ID];
    }


    public override List<ExprSemanticController> AllChildren()
    {
        var l = new List<ExprSemanticController>();
        l.Add(this);
        return l;
    }

}


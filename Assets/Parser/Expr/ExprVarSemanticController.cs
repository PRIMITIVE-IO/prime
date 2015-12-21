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

    public SemanticController Source;

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
    {
        LinkGroup l = SetMain.LC.Links(Source, this);
        breadcrumbs.Add(l, Breadcrumbs.BType.Enter, table[ID]);
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
        val = table[ID];
        return table[ID];
    }


}


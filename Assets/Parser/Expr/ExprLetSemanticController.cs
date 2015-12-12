using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class ExprLetSemanticController : ExprSemanticController
{
    //note: I eventually might want to do compile-side checking that there is not a conflict with variable names

    public ExprSemanticController Expr;

    public SortedDictionary<string, ExprSemanticController> Bindings = new SortedDictionary<string, ExprSemanticController>();

    public override int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));

        foreach (var v in Bindings)
        {
            int i = v.Value.Evaluate(table, breadcrumbs);
            table.Add(v.Key, i);
        }

        int ret = Expr.Evaluate(table, breadcrumbs);

        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 1));

        return ret;
    }


}


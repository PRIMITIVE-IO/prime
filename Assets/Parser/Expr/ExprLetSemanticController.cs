using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class ExprLetSemanticController : ExprSemanticController {
    //note: I eventually might want to do compile-side checking that there is not a conflict with variable names

    public ExprSemanticController Expr;

    public SortedDictionary<string, ExprSemanticController> Bindings = new SortedDictionary<string, ExprSemanticController>();

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSemanticController psc) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

        foreach (var v in Bindings) {
            int i = v.Value.Evaluate(table, breadcrumbs, psc);
            LinkGroup links = psc.LC.Links(v.Value, Expr);
            breadcrumbs.Add(links, Breadcrumbs.BType.Enter, i);

            table.Add(v.Key, i);
        }

        int ret = Expr.Evaluate(table, breadcrumbs, psc);

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, ret);

        return ret;
    }


}


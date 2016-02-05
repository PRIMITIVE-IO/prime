using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprVarSemanticController : ExprSemanticController {
    public string ID;
    public string Scope;
    //note. It is probably impossible to reference a 0 argument function without using parens. 
    // it should not be like this. fix later.

    public SemanticController Source;

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSemanticController psc) {
        LinkGroup l = psc.LC.Links(Source, this);
        if (table.ContainsKey(ID)) {
            val = table[ID];
            breadcrumbs.Add(l, Breadcrumbs.BType.Enter, table[ID]);
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
            return table[ID];
        }
        else {
            if (Source is ValDeclSemanticController) {
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = (Source as ValDeclSemanticController).value;
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }
            else if (Source is FunctionDeclSemanticController) {
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = (Source as FunctionDeclSemanticController).Evaluate(new List<int>(), breadcrumbs, psc);
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }
            else { // if (source is exprlistsemanticcontroller)
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = (Source as ExprListSemanticController).Evaluate(table, breadcrumbs, psc);
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }

        }

    }


}


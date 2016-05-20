using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprVarSC : ExprSC {
    public string ID;
    public string Scope;
    public bool scoped = false;
    public bool zeroArg = false;

    //note. It is probably impossible to reference a 0 argument function without using parens. 
    // it should not be like this. fix later.

    public SemanticController Source;

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSC psc) {
        LinkGroup l = psc.LC.Links(Source, this);
        if (table.ContainsKey(ID)) {
            val = table[ID];
            breadcrumbs.Add(l, Breadcrumbs.BType.Enter, table[ID]);
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
            return table[ID];
        }
        else {
            if (Source is ValDeclSC) {
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = (Source as ValDeclSC).value;
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }
            else if (Source is FunctionDeclSC) {
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = (Source as FunctionDeclSC).Evaluate(new List<int>(), breadcrumbs, psc);
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }
            else { // if (source is exprlistsemanticcontroller)
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = (Source as ExprListSC).Evaluate(table, breadcrumbs, psc);
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }

        }

    }


}


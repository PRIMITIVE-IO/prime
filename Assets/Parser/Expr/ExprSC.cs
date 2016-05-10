using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public abstract class ExprSC : SemanticController {
    public abstract int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSC psc); //make this more general later

    public FunctionDeclSC ParentFunction;
    public bool varexpr2 = false;

    public int val;
    
}


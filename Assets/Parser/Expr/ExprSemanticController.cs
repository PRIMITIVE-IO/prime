using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public abstract class ExprSemanticController : SemanticController {
    public abstract int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, ProgramSemanticController psc); //make this more general later

    public FunctionDeclSemanticController ParentFunction;

    public int val;




}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public enum ExprType { list, var, lit };
public abstract class ExprSemanticController : SemanticController
{
    public abstract int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs); //make this more general later

    public int val;

    public abstract List<ExprSemanticController> AllChildren();
}


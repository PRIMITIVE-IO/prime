using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class EmptyList : ExprListSemanticController
{
    public override int Evaluate(SortedDictionary<string, int> table, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        throw new NotImplementedException();
    }
}

